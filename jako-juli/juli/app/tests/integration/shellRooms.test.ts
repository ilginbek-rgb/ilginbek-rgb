import { describe, expect, it } from 'vitest';
import { buildRoomLayouts, fallbackLayout, homeDisplayFromRequest, homeDisplayId, layoutsDiffer, nextRoomKey, overlayLayouts, roomsOf } from '../../src/main/logic/rooms';
import type { DisplayLike } from '../../src/main/logic/rooms';
import { sanitizeRooms } from '../../src/core/world/layout';

const d = (id: number, x: number, y: number, width: number, height: number, scaleFactor = 1): DisplayLike => ({ id, workArea: { x, y, width, height }, scaleFactor });

describe('shell: rooms from displays', () => {
  it('one room per display, sized to the work area in DIP, primary first', () => {
    const layouts = buildRoomLayouts([d(2, 1920, 0, 1280, 984, 1.5), d(1, 0, 0, 1920, 1040, 1)], 1);
    expect(layouts.map((l) => l.room)).toEqual([
      { key: '1', widthDip: 1920, heightDip: 1040, primary: true },
      { key: '2', widthDip: 1280, heightDip: 984, primary: false },
    ]);
    expect(layouts[1]?.scaleFactor).toBe(1.5);
    expect(layouts[1]?.bounds).toEqual({ x: 1920, y: 0, width: 1280, height: 984 });
  });

  it('mixed scale factors and negative origins keep the room frame local and the bounds global', () => {
    const layouts = buildRoomLayouts([d(10, -2560, -360, 2560, 1400, 1.25), d(11, 0, 0, 1536, 824, 1.25), d(12, 1536, 200, 1097.6, 617.4, 1.75)], 11);
    const left = layouts.find((l) => l.room.key === '10');
    expect(left?.bounds).toEqual({ x: -2560, y: -360, width: 2560, height: 1400 });
    expect(left?.room).toEqual({ key: '10', widthDip: 2560, heightDip: 1400, primary: false });
    const odd = layouts.find((l) => l.room.key === '12');
    expect(odd?.bounds).toEqual({ x: 1536, y: 200, width: 1098, height: 617 });
    expect(layouts.filter((l) => l.room.primary).map((l) => l.room.key)).toEqual(['11']);
    // The core accepts the rooms unchanged.
    expect(sanitizeRooms(roomsOf(layouts))).toEqual(roomsOf(layouts));
  });

  it('drops invalid, tiny and duplicate displays; falls back to the first as primary', () => {
    const bad = { id: 5, workArea: { x: 0, y: 0, width: Number.NaN, height: 600 } } as DisplayLike;
    const layouts = buildRoomLayouts([bad, d(6, 0, 0, 150, 900), d(7, 0, 0, 1280, 720), d(7, 50, 50, 800, 600)], 999);
    expect(layouts.map((l) => l.room.key)).toEqual(['7']);
    expect(layouts[0]?.room.primary).toBe(true);
    expect(layouts[0]?.bounds.x).toBe(0);
    expect(buildRoomLayouts([], null)).toEqual([]);
    expect(fallbackLayout().room.primary).toBe(true);
  });

  it('equal display sets give equal layouts regardless of order', () => {
    const a = buildRoomLayouts([d(1, 0, 0, 1920, 1040), d(3, 1920, 0, 1280, 984, 1.5), d(2, -1280, 0, 1280, 984)], 1);
    const b = buildRoomLayouts([d(2, -1280, 0, 1280, 984), d(3, 1920, 0, 1280, 984, 1.5), d(1, 0, 0, 1920, 1040)], 1);
    expect(a).toEqual(b);
    expect(layoutsDiffer(a, b)).toBe(false);
  });

  it('detects changes that need new overlay windows', () => {
    const base = buildRoomLayouts([d(1, 0, 0, 1920, 1040, 1)], 1);
    expect(layoutsDiffer(base, buildRoomLayouts([d(1, 0, 0, 1920, 1040, 1.25)], 1))).toBe(true);
    expect(layoutsDiffer(base, buildRoomLayouts([d(1, 0, 0, 1920, 1000, 1)], 1))).toBe(true);
    expect(layoutsDiffer(base, buildRoomLayouts([d(1, 0, 40, 1920, 1040, 1)], 1))).toBe(true);
    expect(layoutsDiffer(base, buildRoomLayouts([d(1, 0, 0, 1920, 1040, 1), d(2, 1920, 0, 800, 600)], 1))).toBe(true);
    expect(layoutsDiffer(base, buildRoomLayouts([d(1, 0, 0, 1920, 1040, 1)], 1))).toBe(false);
  });

  it('this version opens an overlay only on the primary room', () => {
    const layouts = buildRoomLayouts([d(1, 0, 0, 1920, 1040), d(2, 1920, 0, 1280, 984)], 2);
    expect(overlayLayouts(layouts).map((l) => l.room.key)).toEqual(['2']);
  });

  it('the stand can live on a display the user chose, and falls back when it is unplugged', () => {
    const both = [d(1, 0, 0, 1920, 1040), d(2, 1920, 0, 1920, 1040)];
    expect(homeDisplayId(both, 1, null)).toBe(1);
    expect(homeDisplayId(both, 1, '2')).toBe('2');
    expect(buildRoomLayouts(both, homeDisplayId(both, 1, '2')).find((l) => l.room.primary)?.room.key).toBe('2');
    // The chosen display is gone: back to the system primary, the setting itself is kept.
    expect(homeDisplayId([d(1, 0, 0, 1920, 1040)], 1, '2')).toBe(1);
  });

  it('a start-up request names the primary, the other display or an id', () => {
    const both = [d(1, 0, 0, 1920, 1040), d(2, 1920, 0, 1920, 1040)];
    expect(homeDisplayFromRequest('primary', both, 1)).toBeNull();
    expect(homeDisplayFromRequest('secondary', both, 1)).toBe('2');
    expect(homeDisplayFromRequest('secondary', both, 2)).toBe('1');
    expect(homeDisplayFromRequest(' 2 ', both, 1)).toBe('2');
    expect(homeDisplayFromRequest('7', both, 1)).toBeUndefined();
    expect(homeDisplayFromRequest('secondary', [d(1, 0, 0, 1920, 1040)], 1)).toBeUndefined();
    expect(homeDisplayFromRequest('', both, 1)).toBeUndefined();
  });

  it('moving to the next display cycles through the rooms', () => {
    const three = buildRoomLayouts([d(1, 0, 0, 1920, 1040), d(2, 1920, 0, 1920, 1040), d(3, 3840, 0, 1920, 1040)], 1);
    expect(nextRoomKey(three, '1')).toBe('2');
    expect(nextRoomKey(three, '2')).toBe('3');
    expect(nextRoomKey(three, '3')).toBe('1');
    expect(nextRoomKey(buildRoomLayouts([d(1, 0, 0, 1920, 1040)], 1), '1')).toBeNull();
  });
});
