/**
 * "Besinler" tab: the food list from getStatic() with composition, energy, suitability hint, honesty
 * tag and source, plus the "never give" list. Static: built once.
 */
import type { FoodItem } from '../../../core/types';
import type { PanelContext, TabView } from '../context';
import { h, section } from '../dom';
import { formatFixed, statusLabel, STATUS_EXPLANATION } from '../format';
import { categoryLabel, foodEnergyKJPerG, sortFoods, suitabilityHint, suitabilityTitle } from '../logic';

function statusTag(f: FoodItem): HTMLElement {
  return h('span', { class: `tag tag-${f.status === 'K-zayif' ? 'kz' : f.status.toLowerCase()}`, title: STATUS_EXPLANATION[f.status] }, statusLabel(f.status));
}

function sourceCell(text: string): HTMLElement {
  // Sources can be long; show the start and let the user open the rest.
  if (text.length <= 40) return h('span', { class: 'src' }, text);
  return h('details', { class: 'src' }, h('summary', {}, `${text.slice(0, 32).trimEnd()}…`), h('p', {}, text));
}

export function createBesinlerTab(ctx: PanelContext): TabView {
  const foods = sortFoods(ctx.info.foods);
  const edible = foods.filter((f) => f.offerable);
  const toxic = foods.filter((f) => !f.offerable);

  const tbody = h('tbody', {});
  let lastCategory = '';
  for (const f of edible) {
    if (f.category !== lastCategory) {
      lastCategory = f.category;
      tbody.appendChild(h('tr', { class: 'group-row' }, h('th', { scope: 'colgroup', colspan: 7 }, categoryLabel(f.category))));
    }
    const kj = foodEnergyKJPerG(f, ctx.info.params);
    tbody.appendChild(
      h(
        'tr',
        {},
        h('th', { scope: 'row' }, h('span', { class: 'food-name' }, f.nameTr), sourceCell(f.source)),
        h('td', { class: 'num' }, kj === null ? '—' : formatFixed(kj, 1)),
        h('td', { class: 'num' }, formatFixed(f.water, 0)),
        h('td', { class: 'num' }, formatFixed(f.protein, 1)),
        h('td', { class: 'num' }, formatFixed(f.fat, 1)),
        h('td', { title: suitabilityTitle(f.maxShare) }, suitabilityHint(f.maxShare)),
        h('td', {}, statusTag(f)),
      ),
    );
  }

  const table = h(
    'div',
    { class: 'table-scroll', tabindex: 0, role: 'region', 'aria-label': 'Besin tablosu' },
    h(
      'table',
      { class: 'data foods' },
      h(
        'thead',
        {},
        h(
          'tr',
          {},
          h('th', { scope: 'col' }, 'Besin ve kaynak'),
          h('th', { scope: 'col', class: 'num', title: 'Metabolize edilebilir enerji, verildiği haliyle gram başına' }, 'Enerji kJ/g'),
          h('th', { scope: 'col', class: 'num', title: 'g / 100 g' }, 'Su %'),
          h('th', { scope: 'col', class: 'num', title: 'g / 100 g' }, 'Protein %'),
          h('th', { scope: 'col', class: 'num', title: 'g / 100 g' }, 'Yağ %'),
          h('th', { scope: 'col', title: 'Besin değeri açısından önerilen en yüksek pay; tat tercihinden ayrıdır' }, 'Uygunluk'),
          h('th', { scope: 'col' }, 'Durum'),
        ),
      ),
      tbody,
    ),
  );

  const toxicList = h('ul', { class: 'toxic-list' });
  for (const f of toxic) {
    toxicList.appendChild(
      h(
        'li',
        {},
        h('div', { class: 'row-between' }, h('strong', {}, f.nameTr), statusTag(f)),
        h('p', {}, f.toxicReasonTr ?? 'Verilmez.'),
        sourceCell(f.source),
      ),
    );
  }

  const el = h(
    'div',
    { class: 'tab-body' },
    section(
      'Verilebilecek besinler',
      h(
        'p',
        { class: 'hint' },
        'Bileşim değerleri verildiği haliyle 100 gramdaki gram miktarıdır. Enerji, parametre tablosundaki katsayılarla (protein, yağ, karbonhidrat) hesaplanır. “Uygunluk” besin değerine göredir; papağanın neyi sevdiği ayrı bir konudur.',
      ),
      table,
    ),
    section(
      'Asla verilmeyecekler',
      h('p', { class: 'hint' }, 'Bunlar yem kabına hiçbir şekilde konamaz. Nedenleri aşağıda; bazıları yalnızca önlem amaçlıdır ve öyle yazılmıştır.'),
      toxicList,
    ),
  );

  return { id: 'besinler', el, update: () => undefined };
}
