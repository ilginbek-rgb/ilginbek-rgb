/**
 * Entry point of the care / status panel window. Talks only through `window.papagan`; when that is
 * absent (browser dev harness) it uses the deterministic in-memory mock bridge.
 *
 * Routing: the location hash selects a tab (#bakim, #izle, #durum, #besinler, #kayit, #hakkinda), so the
 * shell's openPanel(tab) can load or switch the window with a hash.
 */
import type { Snapshot } from '../../core/types';
import type { PapaganBridge } from '../../shared/ipc';
import { createPanelMockBridge } from '../../../tests/fixtures/mockBridge';
import type { PanelMockBridge } from '../../../tests/fixtures/mockBridge';
import type { PanelContext, TabView } from './context';
import { h, setText } from './dom';
import type { TabId } from './logic';
import { tabFromHash, TABS } from './logic';
import { createBakimTab } from './tabs/bakim';
import { createBesinlerTab } from './tabs/besinler';
import { createDurumTab } from './tabs/durum';
import { createHakkindaTab } from './tabs/hakkinda';
import { createIzleTab } from './tabs/izle';
import { createKayitTab } from './tabs/kayit';

/** Snapshots may arrive at 20 Hz; the panel redraws at most this often. */
const UPDATE_INTERVAL_MS = 250;

declare global {
  interface Window {
    /** Dev harness only: the mock bridge, so screenshots can inspect its state. */
    __papaganPanelMock?: PanelMockBridge;
  }
}

async function start(): Promise<void> {
  const root = document.getElementById('app');
  if (!root) throw new Error('panel root missing');
  const query = new URLSearchParams(window.location.search);
  const real: PapaganBridge | undefined = window.papagan;
  const mock = real ? null : createPanelMockBridge({ unnamed: query.get('named') === '0', auto: query.get('mock') !== 'manual' });
  if (mock) window.__papaganPanelMock = mock;
  const bridge: PapaganBridge = real ?? (mock as PapaganBridge);

  const info = await bridge.getStatic();
  let latest: Snapshot | null = null;
  const ctx: PanelContext = {
    bridge,
    info,
    mock: mock !== null,
    latest: () => latest,
    send: (cmd) => bridge.command(cmd),
  };

  /* ---- chrome ---- */
  const title = h('h1', { class: 'app-title' }, 'Papağan');
  const subtitle = h('span', { class: 'app-sub' });
  const badges = h('div', { class: 'badges' });
  if (info.placeholderModel) badges.appendChild(h('span', { class: 'badge', title: 'Ekrandaki 3B papağan kodla oluşturulmuş geçici bir modeldir.' }, 'GEÇİCİ MODEL'));
  if (ctx.mock) badges.appendChild(h('span', { class: 'badge dev', title: 'Simülasyon bağlı değil; örnek verilerle çalışan geliştirme sahnesi.' }, 'Örnek veri'));
  const pausedBadge = h('span', { class: 'badge paused', hidden: true }, 'Duraklatıldı');
  badges.appendChild(pausedBadge);

  const tablist = h('div', { class: 'tabs', role: 'tablist', 'aria-label': 'Panel bölümleri' });
  const header = h('header', { class: 'app-header' }, h('div', { class: 'title-row' }, h('div', {}, title, subtitle), badges), tablist);
  const main = h('main', { class: 'app-main' });
  const connecting = h('p', { class: 'muted center' }, 'Simülasyona bağlanılıyor…');
  main.appendChild(connecting);
  // Notices from the shell, e.g. what was recovered after a damaged save file. They stay until closed.
  const notices = (info.noticesTr ?? []).filter((t) => typeof t === 'string' && t.length > 0);
  const noticeBox = h('div', { class: 'notice-card shell-notices', role: 'status', hidden: notices.length === 0 });
  if (notices.length > 0) {
    const close = h('button', { type: 'button', class: 'btn' }, 'Anladım');
    close.addEventListener('click', () => (noticeBox.hidden = true));
    noticeBox.append(h('h2', {}, 'Bildirimler'), h('ul', {}, ...notices.map((t) => h('li', {}, t))), close);
  }
  root.replaceChildren(header, noticeBox, main);

  /* ---- views ---- */
  const views: TabView[] = [createBakimTab(ctx), createIzleTab(ctx), createDurumTab(ctx), createBesinlerTab(ctx), createKayitTab(ctx), createHakkindaTab(ctx)];
  const tabButtons = new Map<TabId, HTMLButtonElement>();
  const panels = new Map<TabId, HTMLElement>();
  for (const t of TABS) {
    const view = views.find((v) => v.id === t.id);
    if (!view) continue;
    const btn = h('button', { type: 'button', role: 'tab', id: `tab-${t.id}`, 'aria-controls': `panel-${t.id}`, 'aria-selected': 'false', tabindex: -1 }, t.title);
    btn.addEventListener('click', () => select(t.id, true));
    tabButtons.set(t.id, btn);
    tablist.appendChild(btn);
    const panel = h('section', { role: 'tabpanel', id: `panel-${t.id}`, 'aria-labelledby': `tab-${t.id}`, tabindex: 0, hidden: true }, view.el);
    panels.set(t.id, panel);
  }

  // Arrow keys move between tabs (WAI-ARIA tabs pattern, automatic activation).
  tablist.addEventListener('keydown', (ev) => {
    const ids = TABS.map((t) => t.id);
    const i = ids.indexOf(current);
    let next: number | null = null;
    if (ev.key === 'ArrowRight') next = (i + 1) % ids.length;
    else if (ev.key === 'ArrowLeft') next = (i - 1 + ids.length) % ids.length;
    else if (ev.key === 'Home') next = 0;
    else if (ev.key === 'End') next = ids.length - 1;
    if (next === null) return;
    ev.preventDefault();
    const id = ids[next];
    if (id) {
      select(id, true);
      tabButtons.get(id)?.focus();
    }
  });

  let current: TabId = tabFromHash(window.location.hash) ?? 'bakim';
  let laidOut = false;

  // The bird is not given a name by typing one: it is called whatever its people call it, and it
  // learns that sound itself. A name stored by an older version is still shown.
  const render = (): void => {
    if (!latest) return;
    const s = latest;
    setText(title, s.named && s.name ? s.name : 'Papağan');
    setText(subtitle, s.behaviour.labelTr || '');
    pausedBadge.hidden = !s.paused;
    views.find((v) => v.id === current)?.update(s);
  };

  function select(id: TabId, pushHash: boolean): void {
    current = id;
    for (const [tid, btn] of tabButtons) {
      const on = tid === id;
      btn.setAttribute('aria-selected', String(on));
      btn.tabIndex = on ? 0 : -1;
      const panel = panels.get(tid);
      if (panel) panel.hidden = !on;
    }
    if (pushHash && window.location.hash !== `#${id}`) history.replaceState(null, '', `#${id}`);
    views.find((v) => v.id === id)?.activated?.();
    render();
  }

  const layout = (): void => {
    if (laidOut) return;
    laidOut = true;
    main.replaceChildren(...panels.values());
    select(current, false);
  };

  window.addEventListener('hashchange', () => {
    const id = tabFromHash(window.location.hash);
    if (id && id !== current) select(id, false);
  });

  /* ---- data ---- */
  let lastRender = 0;
  let pending: ReturnType<typeof setTimeout> | null = null;
  bridge.onSnapshot((s) => {
    const first = latest === null;
    latest = s;
    if (first) {
      layout();
      lastRender = performance.now();
      render();
      return;
    }
    const wait = UPDATE_INTERVAL_MS - (performance.now() - lastRender);
    if (wait <= 0) {
      lastRender = performance.now();
      render();
    } else if (pending === null) {
      pending = setTimeout(() => {
        pending = null;
        lastRender = performance.now();
        render();
      }, wait);
    }
  });
}

void start().catch((err: unknown) => {
  const root = document.getElementById('app');
  if (root) root.textContent = 'Panel açılamadı. Lütfen uygulamayı yeniden başlat.';
  console.error(err);
});
