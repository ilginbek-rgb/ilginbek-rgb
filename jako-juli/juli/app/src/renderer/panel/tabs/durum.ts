/**
 * "Durum" tab: identity, age, behaviour, clocks, speed and pause, then every vitals row grouped.
 * The vitals table is built once per row layout and afterwards only its value cells change, so
 * live updates do not move anything on screen.
 */
import type { Snapshot } from '../../../core/types';
import type { PanelContext, TabView } from '../context';
import { h, runCommand, setText, StatusLine, uid } from '../dom';
import { formatAge, formatDateTime, formatHour, formatSpeed, stageLabel } from '../format';
import { formatVitalValue, groupVitals, SPEEDS, vitalsLayoutKey, vitalUnit } from '../logic';

export function createDurumTab(ctx: PanelContext): TabView {
  const status = new StatusLine();

  const fields = {
    name: h('dd', {}),
    age: h('dd', { class: 'num' }),
    stage: h('dd', {}),
    behaviour: h('dd', {}),
    clock: h('dd', { class: 'num' }),
    hour: h('dd', { class: 'num' }),
  };
  const summary = h(
    'dl',
    { class: 'summary' },
    h('div', {}, h('dt', {}, 'İsim'), fields.name),
    h('div', {}, h('dt', {}, 'Yaş'), fields.age),
    h('div', {}, h('dt', {}, 'Yaşam evresi'), fields.stage),
    h('div', {}, h('dt', {}, 'Şu an'), fields.behaviour),
    h('div', {}, h('dt', { title: 'Simülasyonun kendi saati; hız ve duraklatma onu etkiler.' }, 'Simülasyon saati'), fields.clock),
    h('div', {}, h('dt', { title: 'Papağanın gün döngüsündeki saat; hızlı çalıştırmadan sonra duvar saatine yavaşça yeniden ayarlanır.' }, 'Papağanın saati'), fields.hour),
  );

  /* ---- speed and pause ---- */
  const speedName = uid('speed');
  const speedInputs = new Map<number, HTMLInputElement>();
  const speedBox = h('fieldset', { class: 'segmented' }, h('legend', {}, 'Simülasyon hızı'));
  for (const sp of SPEEDS) {
    const id = uid('sp');
    const input = h('input', { type: 'radio', id, name: speedName, value: sp });
    input.addEventListener('change', () => {
      if (input.checked) void runCommand(ctx.send, { type: 'setSpeed', speed: sp }, status, `Hız ${formatSpeed(sp)} oldu.`);
    });
    speedInputs.set(sp, input);
    speedBox.appendChild(h('span', { class: 'seg' }, input, h('label', { for: id }, formatSpeed(sp))));
  }
  const pauseBtn = h('button', { type: 'button', class: 'btn', 'aria-pressed': 'false' }, 'Duraklat');
  let paused = false;
  pauseBtn.addEventListener('click', () => {
    const next = !paused;
    void runCommand(ctx.send, { type: 'setPaused', paused: next }, status, next ? 'Simülasyon duraklatıldı.' : 'Simülasyon devam ediyor.');
  });

  const controls = h(
    'section',
    { class: 'card', 'aria-label': 'Zaman' },
    h('div', { class: 'time-controls' }, speedBox, pauseBtn),
    h('p', { class: 'hint' }, '×1 gerçek zamandır. Hızlandırınca yaşlanma, sindirim ve uyku da aynı oranda hızlanır.'),
    status.el,
  );

  /* ---- vitals ---- */
  const vitalsBox = h('div', { class: 'vitals' });
  const valueCells = new Map<string, HTMLElement>();
  let layoutKey = '';

  const buildVitals = (s: Snapshot): void => {
    valueCells.clear();
    vitalsBox.replaceChildren();
    const groups = groupVitals(s.vitals);
    if (groups.length === 0) {
      vitalsBox.appendChild(h('p', { class: 'muted' }, 'Simülasyondan henüz değer gelmedi.'));
      return;
    }
    for (const g of groups) {
      const tbody = h('tbody', {});
      for (const row of g.rows) {
        // Text values (species, activity class) may be long: they take the unit column too and wrap.
        const text = typeof row.value === 'string' && vitalUnit(row) === '';
        const valueCell = h('td', { class: text ? 'v text' : 'v num', colspan: text ? 2 : undefined });
        valueCells.set(row.key, valueCell);
        tbody.appendChild(
          h(
            'tr',
            { title: row.meaningTr },
            h('th', { scope: 'row' }, h('span', { class: 'v-label' }, row.labelTr), h('span', { class: 'v-meaning' }, row.meaningTr)),
            valueCell,
            text ? null : h('td', { class: 'u' }, vitalUnit(row)),
          ),
        );
      }
      vitalsBox.appendChild(
        h(
          'section',
          { class: 'card vitals-group' },
          h('table', {}, h('caption', {}, g.titleTr), h('colgroup', {}, h('col', {}), h('col', { class: 'c-v' }), h('col', { class: 'c-u' })), h('thead', { class: 'sr-only' }, h('tr', {}, h('th', { scope: 'col' }, 'Değer adı'), h('th', { scope: 'col' }, 'Değer'), h('th', { scope: 'col' }, 'Birim'))), tbody),
        ),
      );
    }
  };

  const el = h(
    'div',
    { class: 'tab-body' },
    h('section', { class: 'card', 'aria-label': 'Özet' }, summary),
    controls,
    h(
      'p',
      { class: 'notice' },
      'Aşağıdaki değerler simülasyon değerleridir: gerçek bir kuştan ölçülmedi, modelin o anki hesabıdır. Bir satırın üzerine gelince ya da altındaki açıklamada ne anlama geldiği yazar.',
    ),
    vitalsBox,
  );

  return {
    id: 'durum',
    el,
    update(s: Snapshot) {
      setText(fields.name, s.named ? s.name : 'Adını henüz öğrenmedi');
      setText(fields.age, formatAge(s.signals.ageDays));
      setText(fields.stage, stageLabel(s.signals.stage));
      setText(fields.behaviour, s.behaviour.labelTr || '—');
      setText(fields.clock, formatDateTime(s.simTimeMs));
      setText(fields.hour, formatHour(s.signals.hourOfDay));

      for (const [sp, input] of speedInputs) {
        const on = sp === s.speed;
        if (input.checked !== on) input.checked = on;
      }
      paused = s.paused;
      pauseBtn.setAttribute('aria-pressed', String(s.paused));
      setText(pauseBtn, s.paused ? 'Devam et' : 'Duraklat');
      pauseBtn.classList.toggle('primary', s.paused);

      const key = vitalsLayoutKey(s.vitals);
      if (key !== layoutKey || valueCells.size === 0) {
        layoutKey = key;
        buildVitals(s);
      }
      for (const row of s.vitals) {
        const cell = valueCells.get(row.key);
        if (cell) setText(cell, formatVitalValue(row));
      }
    },
  };
}
