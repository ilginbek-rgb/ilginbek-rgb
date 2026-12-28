/**
 * "Hakkında" tab: version, temporary-model notice, privacy statement and the searchable parameter
 * registry with its honesty legend.
 */
import type { ParamStatus } from '../../../core/types';
import type { PanelContext, TabView } from '../context';
import { h, section, setText, uid } from '../dom';
import { formatPlain, statusLabel, STATUS_EXPLANATION } from '../format';
import type { StatusFilter } from '../logic';
import { countByStatus, filterParams } from '../logic';

const STATUSES: ParamStatus[] = ['K', 'K-zayif', 'V'];

/** Long sources are folded so the table stays readable; the full text is one click away. */
function sourceText(text: string): HTMLElement {
  if (text.length <= 40) return h('span', {}, text);
  return h('details', {}, h('summary', {}, `${text.slice(0, 32).trimEnd()}…`), h('p', {}, text));
}

function tagClass(s: ParamStatus): string {
  return `tag tag-${s === 'K-zayif' ? 'kz' : s.toLowerCase()}`;
}

export function createHakkindaTab(ctx: PanelContext): TabView {
  const { info } = ctx;
  const params = info.params;

  const aboutCard = section(
    'Papağan',
    h('p', {}, 'Masaüstünde yaşayan sanal bir jako (Afrika gri papağanı). Davranışı ve bedeni bir simülasyon motorundan gelir; ekrandaki çizim yalnızca motorun söylediğini gösterir.'),
    h('dl', { class: 'summary compact' }, h('div', {}, h('dt', {}, 'Sürüm'), h('dd', { class: 'num' }, info.version))),
  );

  const modelCard = info.placeholderModel
    ? h(
        'section',
        { class: 'card notice-card', 'aria-label': 'Geçici model' },
        h('h2', {}, h('span', { class: 'badge' }, 'GEÇİCİ MODEL')),
        h(
          'p',
          {},
          'Ekrandaki 3B papağan kodla oluşturulmuş geçici bir modeldir. Oranları, tüyleri ve hareketleri gerçek bir jakoya yaklaşık olarak benzetilmiştir; ileride hazır, ayrıntılı bir modelle değiştirilecektir.',
        ),
      )
    : null;

  const privacyCard = section(
    'Gizlilik',
    h(
      'ul',
      { class: 'plain' },
      h('li', {}, 'Bu sürümde kamera ve mikrofon özelliği yoktur; hiçbir görüntü ya da ses kaydedilmez.'),
      h('li', {}, 'Hiçbir veri bilgisayarından dışarı gönderilmez. Uygulama internet bağlantısı kullanmaz.'),
      h('li', {}, 'API anahtarı ya da hesap gerekmez.'),
      h('li', {}, 'Kayıt dosyaları yalnızca bu bilgisayarda tutulur; “Kayıt” sekmesinden dışa aktarabilir ya da tamamen silebilirsin.'),
    ),
  );

  /* ---- legend ---- */
  const counts = countByStatus(params);
  const legend = h(
    'dl',
    { class: 'legend' },
    ...STATUSES.map((s) => h('div', {}, h('dt', {}, h('span', { class: tagClass(s) }, statusLabel(s))), h('dd', {}, `${STATUS_EXPLANATION[s]} (${counts[s]} parametre)`))),
  );

  /* ---- parameter table ---- */
  const searchId = uid('q');
  const filterId = uid('st');
  const search = h('input', { id: searchId, type: 'search', placeholder: 'ör. su, uyku, kJ', autocomplete: 'off' });
  const filter = h('select', { id: filterId }, h('option', { value: 'all' }, 'Hepsi'), ...STATUSES.map((s) => h('option', { value: s }, statusLabel(s))));
  const countText = h('p', { class: 'muted param-count', role: 'status', 'aria-live': 'polite' });
  const tbody = h('tbody', {});
  const rows = new Map<string, HTMLTableRowElement>();
  for (const p of params) {
    const tr = h(
      'tr',
      {},
      h('th', { scope: 'row' }, h('code', { class: 'p-key' }, p.key), h('span', { class: 'p-meaning' }, p.meaning)),
      h('td', { class: 'num' }, formatPlain(p.value)),
      h('td', { class: 'p-unit' }, p.unit),
      h('td', {}, h('span', { class: tagClass(p.status), title: STATUS_EXPLANATION[p.status] }, statusLabel(p.status))),
      h('td', { class: 'src-cell' }, sourceText(p.source)),
    );
    rows.set(p.key, tr);
    tbody.appendChild(tr);
  }
  const emptyRow = h('tr', { hidden: true }, h('td', { colspan: 5, class: 'muted' }, 'Aramaya uyan parametre yok.'));
  tbody.appendChild(emptyRow);

  const applyFilter = (): void => {
    const shown = new Set(filterParams(params, search.value, filter.value as StatusFilter).map((p) => p.key));
    for (const [key, tr] of rows) tr.hidden = !shown.has(key);
    emptyRow.hidden = shown.size > 0;
    setText(countText, `${shown.size} / ${params.length} parametre gösteriliyor`);
  };
  search.addEventListener('input', applyFilter);
  filter.addEventListener('change', applyFilter);
  applyFilter();

  const paramsCard = section(
    'Model parametreleri',
    h(
      'p',
      { class: 'hint' },
      'Simülasyondaki her sayı birimi, anlamı ve dürüstlük etiketiyle burada listelenir. Kaynağı olmayan değerler uydurulmaz; “simülasyon varsayımı” olarak işaretlenir.',
    ),
    legend,
    h('div', { class: 'filters' }, h('div', { class: 'field grow' }, h('label', { for: searchId }, 'Ara'), search), h('div', { class: 'field' }, h('label', { for: filterId }, 'Durum etiketi'), filter)),
    countText,
    h(
      'div',
      { class: 'table-scroll', tabindex: 0, role: 'region', 'aria-label': 'Parametre tablosu' },
      h(
        'table',
        { class: 'data params' },
        h(
          'thead',
          {},
          h(
            'tr',
            {},
            h('th', { scope: 'col' }, 'Anahtar ve anlamı'),
            h('th', { scope: 'col', class: 'num' }, 'Değer'),
            h('th', { scope: 'col' }, 'Birim'),
            h('th', { scope: 'col' }, 'Durum'),
            h('th', { scope: 'col' }, 'Kaynak'),
          ),
        ),
        tbody,
      ),
    ),
  );

  const el = h('div', { class: 'tab-body' }, modelCard, h('div', { class: 'grid' }, aboutCard, privacyCard), paramsCard);
  return { id: 'hakkinda', el, update: () => undefined };
}
