import { describe, expect, it } from 'vitest';
import { resolveAppUrl } from '../../src/main/logic/appUrl';
import { EYE_CELLS, SIGHT_FRAMES_MAX } from '../../src/core/neuro/retina';
import { allowsMicrophone, allowsSenses, birdSizeFromRequest, cameraFromRequest, cameraNameFromRequest, microphoneFromRequest } from '../../src/main/logic/permissions';
import { isImportantCommand, validateBackupFile, validateBodyReport, validateCommand, validateSettingsPatch, validateTab, validateTick } from '../../src/main/logic/validate';
import path from 'node:path';

const QUIET_BANDS = Array.from({ length: 24 }, () => -80);

describe('shell: IPC argument validation', () => {
  it('accepts every Command variant and strips unknown fields', () => {
    const good: unknown[] = [
      { type: 'setName', name: 'Zeytin' },
      { type: 'addFood', foodId: 'pellet', grams: 10 },
      { type: 'emptyFoodCup' },
      { type: 'refillWater' },
      { type: 'refillWater', ml: 120 },
      { type: 'cleanDropping', id: 3 },
      { type: 'cleanAll' },
      { type: 'setSpeed', speed: 10 },
      { type: 'setPaused', paused: true },
      { type: 'pointer', room: '1', x: 10, y: 20, speedDipS: 300 },
      { type: 'setSenses', camera: false, microphone: false },
      { type: 'setSenses', microphone: true },
      { type: 'see', frames: [{ dtS: 0.1, cells: new Array<number>(EYE_CELLS).fill(0.25) }] },
      { type: 'hear', frames: [{ dtS: 0.04, bands: QUIET_BANDS }, { dtS: 1, bands: QUIET_BANDS }] },
      { type: 'setBirdSize', lengthDip: 160 },
      { type: 'setOfflinePolicy', policy: 'nearReal' },
      { type: 'setLights', onHour: 7, offHour: 20 },
    ];
    for (const g of good) {
      const r = validateCommand(g);
      expect(r.ok, JSON.stringify(g)).toBe(true);
      if (r.ok) expect(r.value).toEqual(g);
    }
    const r = validateCommand({ type: 'cleanAll', evil: 'x', __proto__: { polluted: true } });
    expect(r.ok && Object.keys(r.value)).toEqual(['type']);
  });

  it('rejects unknown types, wrong field types, non-finite numbers and oversized strings', () => {
    const bad: unknown[] = [
      null,
      'cleanAll',
      [],
      { type: 'format-disk' },
      // Removed 11 Dec 2026 (a real bird has no "bring it home" button).
      { type: 'bringHome' },
      { type: 'setName', name: 5 },
      { type: 'setName', name: 'x'.repeat(201) },
      { type: 'addFood', foodId: 'pellet', grams: '10' },
      { type: 'addFood', foodId: 'pellet', grams: Number.NaN },
      { type: 'addFood', foodId: 'pellet', grams: Number.POSITIVE_INFINITY },
      { type: 'refillWater', ml: 'full' },
      { type: 'cleanDropping', id: 1.5 },
      { type: 'setPaused', paused: 'yes' },
      { type: 'pointer', room: '1', x: 1, y: 2 },
      { type: 'setOfflinePolicy', policy: 'forever' },
      { type: 'setLights', onHour: 7 },
      { type: 'setSenses', camera: 'on' },
      { type: 'hear', frames: [] },
      { type: 'hear', dtS: 0.04, bands: QUIET_BANDS },
      { type: 'hear', frames: [{ dtS: 0.04, bands: [-80, -80] }] },
      { type: 'hear', frames: [{ dtS: 5, bands: QUIET_BANDS }] },
      { type: 'hear', frames: Array.from({ length: 65 }, () => ({ dtS: 0.04, bands: QUIET_BANDS })) },
      { type: 'hear', frames: [{ dtS: '0.04', bands: QUIET_BANDS }] },
      { type: 'hear', frames: [{ dtS: 0.04, bands: QUIET_BANDS.map((v, i) => (i === 3 ? Number.NaN : v)) }] },
    ];
    for (const b of bad) expect(validateCommand(b).ok, JSON.stringify(b)).toBe(false);
  });

  it('the eye is switched on and off like the ear (it exists since 10 December 2026)', () => {
    expect(validateCommand({ type: 'setSenses', camera: true })).toEqual({ ok: true, value: { type: 'setSenses', camera: true } });
    expect(validateCommand({ type: 'setSenses', camera: 'yes' }).ok).toBe(false);
  });

  it('a seen stretch keeps only its duration and the light levels of the grid', () => {
    const cells = new Array<number>(EYE_CELLS).fill(0.4);
    const r = validateCommand({ type: 'see', frames: [{ dtS: 0.1, cells, pixels: [1, 2, 3], jpeg: 'x' }], picture: 'x' });
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.value).toEqual({ type: 'see', frames: [{ dtS: 0.1, cells }] });
    // A picture does not fit through: wrong number of squares, levels out of range, too long, too many.
    expect(validateCommand({ type: 'see', frames: [{ dtS: 0.1, cells: new Array<number>(640 * 480).fill(0.4) }] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: [{ dtS: 0.1, cells: cells.slice(1) }] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: [{ dtS: 0.1, cells: cells.map((v, i) => (i === 3 ? 1.5 : v)) }] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: [{ dtS: 0.1, cells: cells.map((v, i) => (i === 3 ? Number.NaN : v)) }] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: [{ dtS: 5, cells }] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: [] }).ok).toBe(false);
    expect(validateCommand({ type: 'see', frames: new Array(SIGHT_FRAMES_MAX + 1).fill({ dtS: 0.1, cells }) }).ok).toBe(false);
  });

  it('picture capture is granted only for our own pages and only while seeing is on; each sense has its own switch', () => {
    const origin = 'app://papagan';
    const page = 'app://papagan/overlay/index.html';
    expect(allowsSenses('media', ['video'], page, origin, { microphone: false, camera: true })).toBe(true);
    expect(allowsSenses('media', ['video'], page, origin, { microphone: true, camera: false })).toBe(false);
    expect(allowsSenses('media', ['audio'], page, origin, { microphone: false, camera: true })).toBe(false);
    expect(allowsSenses('media', ['audio', 'video'], page, origin, { microphone: true, camera: true })).toBe(true);
    expect(allowsSenses('media', ['audio', 'video'], page, origin, { microphone: true, camera: false })).toBe(false);
    expect(allowsSenses('media', ['video'], 'https://example.com/', origin, { microphone: true, camera: true })).toBe(false);
    expect(allowsSenses('media', ['unknown'], page, origin, { microphone: true, camera: true })).toBe(false);
    expect(allowsSenses('geolocation', ['video'], page, origin, { microphone: true, camera: true })).toBe(false);
    expect(allowsSenses('display-capture', ['video'], page, origin, { microphone: true, camera: true })).toBe(false);
    expect(cameraFromRequest('on')).toBe(true);
    expect(cameraFromRequest('off')).toBe(false);
    expect(cameraFromRequest('1')).toBeNull();
    expect(cameraFromRequest(undefined)).toBeNull();
    expect(validateSettingsPatch({ camera: true })).toEqual({ ok: true, value: { camera: true } });
    expect(validateSettingsPatch({ camera: 1 }).ok).toBe(false);
  });

  it('which camera is the eye: a short name, remembered; "any" takes the choice back', () => {
    expect(cameraNameFromRequest('Desk Cam Pro HD 1000')).toBe('Desk Cam Pro HD 1000');
    expect(cameraNameFromRequest('  Side Cam ')).toBe('Side Cam');
    expect(cameraNameFromRequest('any')).toBe('');
    expect(cameraNameFromRequest('ANY')).toBe('');
    expect(cameraNameFromRequest(undefined)).toBeNull();
    expect(cameraNameFromRequest('   ')).toBeNull();
    expect(cameraNameFromRequest('x'.repeat(81))).toBeNull();
    expect(validateSettingsPatch({ cameraName: ' Desk Cam ' })).toEqual({ ok: true, value: { cameraName: 'Desk Cam' } });
    expect(validateSettingsPatch({ cameraName: '' })).toEqual({ ok: true, value: { cameraName: '' } });
    expect(validateSettingsPatch({ cameraName: 3 }).ok).toBe(false);
    expect(validateSettingsPatch({ cameraName: 'x'.repeat(81) }).ok).toBe(false);
  });

  it('a heard stretch keeps only its duration and its band levels', () => {
    const r = validateCommand({ type: 'hear', frames: [{ dtS: 0.04, bands: QUIET_BANDS, samples: [0.1, 0.2] }], recording: 'x' });
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.value).toEqual({ type: 'hear', frames: [{ dtS: 0.04, bands: QUIET_BANDS }] });
  });

  it('the only permission ever granted is sound capture for our own pages while hearing is on', () => {
    const origin = 'app://papagan';
    expect(allowsMicrophone('media', ['audio'], 'app://papagan/overlay/index.html', origin, true)).toBe(true);
    expect(allowsMicrophone('media', ['audio'], origin, origin, true)).toBe(true);
    // Hearing switched off, video, mixed, unknown kind, other permissions, other origins.
    expect(allowsMicrophone('media', ['audio'], 'app://papagan/overlay/index.html', origin, false)).toBe(false);
    expect(allowsMicrophone('media', ['video'], 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', ['audio', 'video'], 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', ['unknown'], 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', [], 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', undefined, 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('geolocation', ['audio'], 'app://papagan/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', ['audio'], 'https://example.com/', origin, true)).toBe(false);
    expect(allowsMicrophone('media', ['audio'], 'app://papagan.evil/x', origin, true)).toBe(false);
    expect(allowsMicrophone('media', ['audio'], undefined, origin, true)).toBe(false);
  });

  it('the start-up request for the ear is "on" or "off" and nothing else', () => {
    expect(microphoneFromRequest('on')).toBe(true);
    expect(microphoneFromRequest('off')).toBe(false);
    for (const raw of [undefined, '', '1', 'true', 'ON']) expect(microphoneFromRequest(raw)).toBeNull();
    expect(birdSizeFromRequest('205')).toBe(205);
    expect(birdSizeFromRequest('187.5')).toBe(187.5);
    for (const raw of [undefined, '', ' ', 'big', '0', '-140', 'NaN', 'Infinity']) expect(birdSizeFromRequest(raw)).toBeNull();
  });

  it('settings: the hearing switch is a boolean like the others', () => {
    expect(validateSettingsPatch({ microphone: false })).toEqual({ ok: true, value: { microphone: false } });
    expect(validateSettingsPatch({ microphone: 'off' }).ok).toBe(false);
  });

  it('backup names: only the store pattern, no traversal or separators', () => {
    expect(validateBackupFile('state-20261209T101530123Z.json').ok).toBe(true);
    expect(validateBackupFile('state-20261209T101530123Z-pre-offline.json').ok).toBe(true);
    for (const b of ['../state.json', '..\\state-20261209T101530123Z.json', '/etc/passwd', 'backups/state-20261209T101530123Z.json', 'state-20261209T101530123Z.json\0', 'C:\\x.json', 42, null]) {
      expect(validateBackupFile(b).ok, String(b)).toBe(false);
    }
  });

  it('tabs, ticks and settings patches', () => {
    expect(validateTab('durum')).toBe('durum');
    expect(validateTab('#durum')).toBeNull();
    expect(validateTab('javascript:alert(1)')).toBeNull();
    expect(validateTick(12)).toBe(12);
    expect(validateTick(-1)).toBeNull();
    expect(validateTick(1.5)).toBeNull();
    expect(validateTick('3')).toBeNull();
    expect(validateSettingsPatch({ muted: true, extra: 1 })).toEqual({ ok: true, value: { muted: true } });
    expect(validateSettingsPatch({ droppingDetail: 'low' })).toEqual({ ok: true, value: { droppingDetail: 'low' } });
    expect(validateSettingsPatch({})).toEqual({ ok: true, value: {} });
    expect(validateSettingsPatch({ muted: 'yes' }).ok).toBe(false);
    expect(validateSettingsPatch({ droppingDetail: 'none' }).ok).toBe(false);
    expect(validateSettingsPatch(null).ok).toBe(false);
  });

  it('care, naming and options are important for autosave; pointer and speed are not', () => {
    expect(isImportantCommand({ type: 'setName', name: 'a' })).toBe(true);
    expect(isImportantCommand({ type: 'refillWater' })).toBe(true);
    expect(isImportantCommand({ type: 'cleanAll' })).toBe(true);
    expect(isImportantCommand({ type: 'setPaused', paused: true })).toBe(true);
    expect(isImportantCommand({ type: 'pointer', room: '1', x: 0, y: 0, speedDipS: 0 })).toBe(false);
    expect(isImportantCommand({ type: 'setSpeed', speed: 2 })).toBe(false);
  });

  it('app:// URLs resolve only inside the renderer root', () => {
    const root = path.resolve('/opt/papagan/dist/renderer');
    expect(resolveAppUrl(root, 'app://papagan/overlay/index.html')).toBe(path.join(root, 'overlay', 'index.html'));
    expect(resolveAppUrl(root, 'app://papagan/panel/index.html#durum')).toBe(path.join(root, 'panel', 'index.html'));
    // The URL parser folds encoded dot segments first; the result can still never leave the root.
    expect(resolveAppUrl(root, 'app://papagan/%2e%2e/%2e%2e/main/main.cjs')).toBe(path.join(root, 'main', 'main.cjs'));
    expect(resolveAppUrl(root, 'app://papagan/..%2f..%2fetc/passwd')).toBeNull();
    expect(resolveAppUrl(root, 'app://other/overlay/index.html')).toBeNull();
    expect(resolveAppUrl(root, 'https://papagan/overlay/index.html')).toBeNull();
    expect(resolveAppUrl(root, 'app://papagan/%E0%A4%A')).toBeNull();
    expect(resolveAppUrl(root, 'app://papagan/')).toBeNull();
  });
});

describe('what an overlay reports of the drawn bird', () => {
  it('takes named parts with finite coordinates and refuses anything else', () => {
    const good = { room: 'r1', parts: [{ part: 'body', x: 10, y: 20, width: 5, height: 6 }, { part: 'wing', x: 12, y: 8, width: 30, height: 3 }] };
    expect(validateBodyReport(good)).toEqual(good);
    // How near and far the drawn body reaches: taken with or without a vent; far may not be nearer than near.
    const { vent: _vent, ...plain } = { vent: undefined, ...(good as object) } as Record<string, unknown>;
    for (const r of [good, plain]) expect(validateBodyReport({ ...(r as object), depth: { near: 20, far: -31.5, more: 1 } })).toEqual({ ...(r as object), depth: { near: 20, far: -31.5 } });
    for (const depth of [null, 5, {}, { near: 1 }, { near: 1, far: 2 }, { near: Infinity, far: 0 }, { near: 0, far: Number.NaN }]) expect(validateBodyReport({ ...(good as object), depth })).toBeNull();
    // What the drawn bird stands on: a surface's id, or null in the air.
    for (const place of ['out:nest-floor', null]) expect(validateBodyReport({ ...good, place })).toEqual({ ...good, place });
    for (const place of ['', 5, {}, 'x'.repeat(201)]) expect(validateBodyReport({ ...good, place })).toBeNull();
    // Extra fields are not carried on.
    expect(validateBodyReport({ room: 'r1', parts: [{ part: 'tail', x: 1, y: 2, width: 3, height: 4, evil: 'x' }] })).toEqual({ room: 'r1', parts: [{ part: 'tail', x: 1, y: 2, width: 3, height: 4 }] });
    const box = { x: 1, y: 2, width: 3, height: 4 };
    for (const bad of [
      null,
      'x',
      { room: '', parts: good.parts },
      { room: 'r1', parts: [] },
      { room: 'r1', parts: [{ part: 'claw', ...box }] },
      { room: 'r1', parts: [{ part: 'body', ...box, x: Number.NaN }] },
      { room: 'r1', parts: [{ part: 'body', ...box, width: 0 }] },
      { room: 'r1', parts: [{ part: 'body', ...box, height: -2 }] },
      { room: 'r1', parts: [{ part: 'body', ...box, x: 1e9 }] },
      { room: 'r1', parts: Array.from({ length: 17 }, () => ({ part: 'body', ...box })) },
    ]) expect(validateBodyReport(bad)).toBeNull();
  });
});
