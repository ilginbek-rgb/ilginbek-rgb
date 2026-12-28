import { describe, expect, it } from 'vitest';
import { createPanelMockBridge, MOCK_START_MS } from '../fixtures/mockBridge';

describe('panel mock bridge', () => {
  it('is deterministic: same steps give the same snapshot', () => {
    const a = createPanelMockBridge();
    const b = createPanelMockBridge();
    for (let i = 0; i < 25; i++) {
      a.step();
      b.step();
    }
    expect(JSON.stringify(a.snapshot())).toBe(JSON.stringify(b.snapshot()));
    expect(a.snapshot().simTimeMs).toBe(MOCK_START_MS + 12_500);
  });

  it('applies container commands and refuses toxic or overfull additions', async () => {
    const m = createPanelMockBridge();
    const cupG = () => (m.snapshot().props.find((p) => p.kind === 'foodCup')?.food ?? []).reduce((a, f) => a + f.grams, 0);
    const g0 = cupG();
    expect(await m.command({ type: 'addFood', foodId: 'apple', grams: 10 })).toEqual({ ok: true });
    expect(cupG()).toBeCloseTo(g0 + 10, 9);
    const toxic = await m.command({ type: 'addFood', foodId: 'avocado', grams: 1 });
    expect(toxic.ok).toBe(false);
    expect(toxic.messageTr).toMatch(/persin/);
    expect((await m.command({ type: 'addFood', foodId: 'pellet', grams: 500 })).ok).toBe(false);
    await m.command({ type: 'refillWater' });
    expect(m.snapshot().props.find((p) => p.kind === 'waterCup')?.waterMl).toBe(250);
    await m.command({ type: 'cleanAll' });
    expect(m.snapshot().droppings).toHaveLength(0);
    expect(m.snapshot().hygiene).toBe(1);
    await m.command({ type: 'emptyFoodCup' });
    expect(cupG()).toBe(0);
  });

  it('pauses the clock and scales it with speed', async () => {
    const m = createPanelMockBridge();
    await m.command({ type: 'setSpeed', speed: 10 });
    m.step();
    expect(m.state.simS).toBe(5);
    await m.command({ type: 'setPaused', paused: true });
    m.step();
    expect(m.state.simS).toBe(5);
    expect((await m.command({ type: 'setSpeed', speed: 7 })).ok).toBe(false);
  });

  it('names the bird once and publishes vitals in every group', async () => {
    const m = createPanelMockBridge({ unnamed: true });
    expect(m.snapshot().named).toBe(false);
    expect((await m.command({ type: 'setName', name: '' })).ok).toBe(false);
    await m.command({ type: 'setName', name: ' Zeytin ' });
    const s = m.snapshot();
    expect(s.named).toBe(true);
    expect(s.name).toBe('Zeytin');
    expect(new Set(s.vitals.map((v) => v.group))).toEqual(new Set(['kimlik', 'beden', 'sindirim', 'ihtiyac', 'durum', 'bag', 'defter']));
    for (const v of s.vitals) expect(v.meaningTr.length).toBeGreaterThan(0);
  });

  it('serves static data from the real food list and registry', async () => {
    const info = await createPanelMockBridge().getStatic();
    expect(info.role).toBe('panel');
    expect(info.foods.some((f) => !f.offerable)).toBe(true);
    expect(info.params.length).toBeGreaterThan(0);
  });
});
