import { inflateSync } from 'node:zlib';
import { describe, expect, it } from 'vitest';
import { evalAssert, getPath, parseScenario } from '../../src/main/logic/e2eScenario';
import { crc32, drawParrotIcon, encodePng, parrotIconPng } from '../../src/main/logic/icon';
import { chooseSettings, defaultSettings, parseSettings, serializeSettings } from '../../src/main/logic/settings';

describe('shell: code-drawn icon', () => {
  it('is a valid RGBA PNG with correct CRCs and a visible, partly transparent parrot', () => {
    const png = parrotIconPng(32);
    expect([...png.subarray(0, 8)]).toEqual([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
    let off = 8;
    const types: string[] = [];
    let idat = Buffer.alloc(0);
    while (off < png.length) {
      const len = png.readUInt32BE(off);
      const type = png.subarray(off + 4, off + 8).toString('ascii');
      const data = png.subarray(off + 8, off + 8 + len);
      expect(png.readUInt32BE(off + 8 + len)).toBe(crc32(png.subarray(off + 4, off + 8 + len)));
      if (type === 'IHDR') {
        expect(data.readUInt32BE(0)).toBe(32);
        expect(data[9]).toBe(6);
      }
      if (type === 'IDAT') idat = Buffer.concat([idat, data]);
      types.push(type);
      off += 12 + len;
    }
    expect(types).toEqual(['IHDR', 'IDAT', 'IEND']);
    expect(inflateSync(idat).length).toBe((32 * 4 + 1) * 32);
    const px = drawParrotIcon(32);
    let opaque = 0;
    let clear = 0;
    let red = 0;
    for (let i = 0; i < px.length; i += 4) {
      if (px[i + 3] === 255) opaque++;
      else clear++;
      if ((px[i] ?? 0) > 180 && (px[i + 1] ?? 0) < 80) red++;
    }
    expect(opaque).toBeGreaterThan(300);
    expect(clear).toBeGreaterThan(100);
    expect(red).toBeGreaterThan(5);
    expect(() => encodePng(2, 2, new Uint8Array(3))).toThrow();
  });
});

describe('shell: settings file', () => {
  it('falls back to defaults on missing or malformed input and clamps the panel size', () => {
    expect(parseSettings(null)).toEqual(defaultSettings());
    expect(parseSettings('{bozuk')).toEqual(defaultSettings());
    expect(parseSettings('[]')).toEqual(defaultSettings());
    const s = parseSettings(JSON.stringify({ ui: { muted: true, droppingDetail: 'hidden' }, panel: { width: 10, height: 99999 } }));
    // The ear and the eye stay closed unless they were switched on.
    expect(s.ui).toEqual({ muted: true, droppingDetail: 'hidden', microphone: false, camera: false, cameraName: '' });
    expect(s.panel.width).toBe(380);
    expect(s.panel.height).toBe(4000);
    expect(parseSettings(serializeSettings(s))).toEqual(s);
    expect(parseSettings(JSON.stringify({ ui: { muted: 'yes', droppingDetail: 'x', microphone: true } })).ui).toEqual({ muted: false, droppingDetail: 'high', microphone: true, camera: false, cameraName: '' });
    expect(parseSettings(JSON.stringify({ ui: { camera: true } })).ui).toEqual({ muted: false, droppingDetail: 'high', microphone: false, camera: true, cameraName: '' });
    // Which camera is the eye is remembered by name; anything that is not a short text is no choice.
    expect(parseSettings(JSON.stringify({ ui: { camera: true, cameraName: '  Desk Cam Pro HD 1000 ' } })).ui.cameraName).toBe('Desk Cam Pro HD 1000');
    expect(parseSettings(JSON.stringify({ ui: { cameraName: 7 } })).ui.cameraName).toBe('');
    expect(parseSettings(JSON.stringify({ ui: { cameraName: 'x'.repeat(81) } })).ui.cameraName).toBe('');
    expect(parseSettings(JSON.stringify({ ui: { camera: 'on' } })).ui.camera).toBe(false);
  });

  it('reads the copy when the file was lost, and says so; a camera switched off stays off', () => {
    const on = serializeSettings({ ...defaultSettings(), ui: { ...defaultSettings().ui, microphone: true, camera: true, cameraName: 'Kamera' } });
    const off = serializeSettings(defaultSettings());
    // What a crash can leave behind: no file, an empty one, one full of zeros, half of one.
    for (const broken of [null, '', '\0'.repeat(211), on.slice(0, 60), '[]', 'null']) {
      const r = chooseSettings(broken, on);
      expect([r.from, r.lost, r.settings.ui.microphone, r.settings.ui.camera, r.settings.ui.cameraName]).toEqual(['copy', true, true, true, 'Kamera']);
    }
    expect(chooseSettings(off, on)).toEqual({ settings: defaultSettings(), from: 'file', lost: false });
    expect(chooseSettings(null, off).settings.ui.camera).toBe(false);
    // Nothing was ever written: defaults, and nothing was lost. Something unreadable: defaults, and it is said.
    expect(chooseSettings(null, null)).toEqual({ settings: defaultSettings(), from: 'defaults', lost: false });
    expect(chooseSettings('\0\0', null)).toEqual({ settings: defaultSettings(), from: 'defaults', lost: true });
    expect(chooseSettings('\0\0', '{')).toEqual({ settings: defaultSettings(), from: 'defaults', lost: true });
  });
});

describe('shell: E2E scenario format', () => {
  it('parses valid steps and rejects invalid commands and unknown steps', () => {
    const sc = parseScenario(JSON.stringify({ name: 't', steps: [{ command: { type: 'cleanAll' } }, { waitEvent: 'bite', timeoutSimS: 600 }, { assert: { path: 'a.b', op: '>=', value: 1 } }, { quit: true }] }));
    expect(sc.steps).toHaveLength(4);
    expect(() => parseScenario(JSON.stringify({ steps: [{ command: { type: 'rm -rf' } }] }))).toThrow();
    expect(() => parseScenario(JSON.stringify({ steps: [{ teleport: true }] }))).toThrow();
    expect(() => parseScenario(JSON.stringify({ steps: [{ waitEvent: 'bite', timeoutSimS: 1e9 }] }))).toThrow();
    expect(() => parseScenario(JSON.stringify({ steps: [{ screenshot: '../x' }] }))).toThrow();
  });

  it('evaluates assertions over nested paths', () => {
    const probe = { a: { list: [{ v: 3 }], s: 'Kayıt geri getirildi', n: null }, labels: ['Kamera: kapalı'] };
    expect(getPath(probe, 'a.list.0.v')).toBe(3);
    expect(getPath(probe, 'a.list.length')).toBe(1);
    expect(getPath(probe, 'a.missing.x')).toBeUndefined();
    expect(evalAssert(probe, { path: 'a.list.0.v', op: '>=', value: 3 }).ok).toBe(true);
    expect(evalAssert(probe, { path: 'a.list.0.v', op: '<', value: 3 }).ok).toBe(false);
    expect(evalAssert(probe, { path: 'a.s', op: 'turkish' }).ok).toBe(true);
    expect(evalAssert(probe, { path: 'a.n', op: 'exists' }).ok).toBe(false);
    expect(evalAssert(probe, { path: 'labels', op: 'includes', value: 'Kamera: kapalı' }).ok).toBe(true);
    expect(evalAssert(probe, { path: 'labels', op: 'nonEmpty' }).ok).toBe(true);
    expect(evalAssert(probe, { path: 'a.list.0', op: '==', value: { v: 3 } }).ok).toBe(true);
  });
});
