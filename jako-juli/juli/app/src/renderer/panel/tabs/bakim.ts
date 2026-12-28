/**
 * "Bakım" tab: containers, cleaning, bird size, bring home, overlay display options.
 * Every control changes only the environment (cups, droppings, size, place); none touches a
 * physiological value. The core decides; refusals show its Turkish message.
 */
import type { FoodItem, Snapshot } from '../../../core/types';
import type { PanelContext, TabView } from '../context';
import type { DroppingDetailSetting } from '../../../shared/ipc';
import { confirmDialog } from '../dialog';
import { h, meter, runCommand, section, setText, StatusLine, uid } from '../dom';
import { formatFixed, formatGrams, formatMl, formatPercent } from '../format';
import { BIRD_SIZE, cupSummary, findProp, gramPresets, hygieneLabel, offerableByCategory, validateGrams } from '../logic';

export function createBakimTab(ctx: PanelContext): TabView {
  const foods = ctx.info.foods;
  const foodById = new Map<string, FoodItem>(foods.map((f) => [f.id, f]));
  const send = ctx.send;

  /* ---- food cup ---- */
  const foodStatus = new StatusLine();
  const cupLabelId = uid('cup');
  const cupMeter = meter(cupLabelId);
  const cupTotal = h('span', { class: 'num' });
  const cupList = h('ul', { class: 'cup-list' });
  let cupKey = '';
  let freeG = 0;

  const foodSelectId = uid('food');
  const foodSelect = h('select', { id: foodSelectId });
  for (const group of offerableByCategory(foods)) {
    const og = h('optgroup', { label: group.labelTr });
    for (const f of group.items) og.appendChild(h('option', { value: f.id }, f.nameTr));
    foodSelect.appendChild(og);
  }
  const gramsId = uid('grams');
  const gramsInput = h('input', { id: gramsId, type: 'number', inputmode: 'decimal', min: 0.5, step: 0.5, value: 10, class: 'grams' });
  const presetBox = h('div', { class: 'presets', role: 'group', 'aria-label': 'Hazır miktarlar' });
  const renderPresets = (): void => {
    presetBox.replaceChildren();
    for (const g of gramPresets(foodById.get(foodSelect.value))) {
      const b = h('button', { type: 'button', class: 'chip' }, `${g} g`);
      b.addEventListener('click', () => {
        gramsInput.value = String(g);
        gramsInput.focus();
      });
      presetBox.appendChild(b);
    }
  };
  foodSelect.addEventListener('change', () => {
    renderPresets();
    gramsInput.value = String(gramPresets(foodById.get(foodSelect.value))[1] ?? 5);
  });
  renderPresets();
  gramsInput.value = String(gramPresets(foodById.get(foodSelect.value))[1] ?? 5);

  const addBtn = h('button', { type: 'submit', class: 'btn primary' }, 'Kaba ekle');
  const addForm = h(
    'form',
    { class: 'add-food', 'aria-label': 'Yem ekle', novalidate: true },
    h('div', { class: 'field grow' }, h('label', { for: foodSelectId }, 'Besin'), foodSelect),
    h('div', { class: 'field' }, h('label', { for: gramsId }, 'Miktar (g)'), gramsInput),
    presetBox,
    addBtn,
  );
  addForm.addEventListener('submit', (ev) => {
    ev.preventDefault();
    const v = validateGrams(gramsInput.value, freeG);
    if (!v.ok) {
      foodStatus.show(v.messageTr, 'error');
      gramsInput.focus();
      return;
    }
    const name = foodById.get(foodSelect.value)?.nameTr ?? foodSelect.value;
    void runCommand(send, { type: 'addFood', foodId: foodSelect.value, grams: v.grams }, foodStatus, `${formatGrams(v.grams)} ${name} kaba kondu.`);
  });

  const emptyBtn = h('button', { type: 'button', class: 'btn' }, 'Kabı boşalt');
  emptyBtn.addEventListener('click', async () => {
    const yes = await confirmDialog({
      title: 'Yem kabı boşaltılsın mı?',
      body: 'Kaptaki bütün yem atılır. Papağan ancak yeniden yem koyduğunda yiyebilir.',
      confirmLabel: 'Boşalt',
    });
    if (yes) await runCommand(send, { type: 'emptyFoodCup' }, foodStatus, 'Yem kabı boşaltıldı.');
  });

  const foodCard = section(
    'Yem kabı',
    h('div', { class: 'row-between' }, h('span', { id: cupLabelId, class: 'muted' }, 'Doluluk'), cupTotal),
    cupMeter.el,
    cupList,
    addForm,
    h('div', { class: 'actions' }, emptyBtn),
    foodStatus.el,
  );

  /* ---- water ---- */
  const waterStatus = new StatusLine();
  const waterLabelId = uid('water');
  const waterMeter = meter(waterLabelId);
  const waterText = h('span', { class: 'num' });
  const waterWarn = h('p', { class: 'warn', hidden: true }, 'Suya dışkı düştü. Tazelemen iyi olur.');
  const refillBtn = h('button', { type: 'button', class: 'btn primary' }, 'Suyu tazele');
  refillBtn.addEventListener('click', () => void runCommand(send, { type: 'refillWater' }, waterStatus, 'Su kabı temiz suyla dolduruldu.'));
  const waterCard = section(
    'Su kabı',
    h('div', { class: 'row-between' }, h('span', { id: waterLabelId, class: 'muted' }, 'Su düzeyi'), waterText),
    waterMeter.el,
    waterWarn,
    h('div', { class: 'actions' }, refillBtn),
    waterStatus.el,
  );

  /* ---- cleaning ---- */
  const cleanStatus = new StatusLine();
  const hygLabelId = uid('hyg');
  const hygMeter = meter(hygLabelId);
  const hygText = h('span', { class: 'num' });
  const dropCount = h('span', { class: 'num' });
  const cleanBtn = h('button', { type: 'button', class: 'btn primary' }, 'Hepsini temizle');
  cleanBtn.addEventListener('click', () => void runCommand(send, { type: 'cleanAll' }, cleanStatus, 'Bütün dışkılar temizlendi.'));
  const cleanCard = section(
    'Temizlik',
    h('div', { class: 'row-between' }, h('span', { class: 'muted' }, 'Dışkı sayısı'), dropCount),
    h('div', { class: 'row-between' }, h('span', { id: hygLabelId, class: 'muted' }, 'Ortam temizliği'), hygText),
    hygMeter.el,
    h('p', { class: 'hint' }, 'Temizlik yalnızca sanal izleri kaldırır.'),
    h('div', { class: 'actions' }, cleanBtn),
    cleanStatus.el,
  );

  /* ---- bird ---- */
  const birdStatus = new StatusLine();
  const sizeId = uid('size');
  const sizeOut = h('output', { for: sizeId, class: 'num' });
  const sizeInput = h('input', { id: sizeId, type: 'range', min: BIRD_SIZE.min, max: BIRD_SIZE.max, step: BIRD_SIZE.step, value: BIRD_SIZE.default });
  let sizeDragging = false;
  const showSize = (): void => setText(sizeOut, `${sizeInput.value} piksel`);
  sizeInput.addEventListener('input', () => {
    sizeDragging = true;
    showSize();
  });
  sizeInput.addEventListener('change', async () => {
    await runCommand(send, { type: 'setBirdSize', lengthDip: Number(sizeInput.value) }, birdStatus, `Ekrandaki boy ${sizeInput.value} piksel oldu.`);
    sizeDragging = false;
  });
  const birdCard = section(
    'Papağan',
    h('div', { class: 'row-between' }, h('label', { for: sizeId }, 'Ekrandaki boyu (gagadan kuyruğa)'), sizeOut),
    sizeInput,
    h('p', { class: 'hint' }, 'Yalnızca çizim boyutu değişir; kuşun kütlesi ve biyolojisi değişmez.'),
    birdStatus.el,
  );

  /* ---- display options (app settings owned by the shell; the tray changes "Sessiz" too) ---- */
  const detailName = uid('detail');
  const detailBox = h('fieldset', { class: 'radios' }, h('legend', {}, 'Dışkıların görünümü'));
  const detailInputs = new Map<DroppingDetailSetting, HTMLInputElement>();
  for (const [value, label] of [
    ['high', 'Ayrıntılı'],
    ['low', 'Sade'],
    ['hidden', 'Gizli'],
  ] as const) {
    const id = uid('det');
    const input = h('input', { type: 'radio', id, name: detailName, value, checked: value === 'high' });
    input.addEventListener('change', () => {
      if (input.checked) void ctx.bridge.setSettings({ droppingDetail: value });
    });
    detailInputs.set(value, input);
    detailBox.appendChild(h('div', { class: 'radio' }, input, h('label', { for: id }, label)));
  }
  const muteId = uid('mute');
  const muteInput = h('input', { type: 'checkbox', id: muteId, checked: false });
  muteInput.addEventListener('change', () => void ctx.bridge.setSettings({ muted: muteInput.checked }));
  ctx.bridge.onSettings((u) => {
    muteInput.checked = u.muted;
    const input = detailInputs.get(u.droppingDetail);
    if (input) input.checked = true;
  });
  const viewCard = section(
    'Görünüm ve ses',
    detailBox,
    h('p', { class: 'hint' }, 'Gizli seçilse bile dışkılar sayılır ve temizlik değeri değişmez; yalnızca çizilmez.'),
    h('div', { class: 'check' }, muteInput, h('label', { for: muteId }, 'Papağanın seslerini kapat')),
  );

  const el = h(
    'div',
    { class: 'tab-body' },
    h('p', { class: 'lead' }, 'Buradaki düğmeler yalnızca kapları ve ortamı değiştirir. Ne zaman yiyip içeceğine papağan kendisi karar verir; açlığı, suyu ya da sağlığı doğrudan değiştirilemez.'),
    h('div', { class: 'grid' }, foodCard, waterCard, cleanCard, birdCard, viewCard),
  );

  return {
    id: 'bakim',
    el,
    update(s: Snapshot) {
      const sum = cupSummary(findProp(s, 'foodCup'), foods);
      freeG = sum.freeG;
      gramsInput.max = String(Math.max(0.5, Math.floor(sum.freeG * 2) / 2));
      setText(cupTotal, `${formatFixed(sum.totalG, 1)} g / ${formatFixed(sum.capacityG, 0)} g`);
      cupMeter.set(sum.capacityG > 0 ? sum.totalG / sum.capacityG : 0, `${formatFixed(sum.totalG, 1)} gram`);
      const key = sum.lines.map((l) => `${l.foodId}:${l.grams.toFixed(1)}`).join('|');
      if (key !== cupKey) {
        cupKey = key;
        cupList.replaceChildren(
          ...(sum.lines.length === 0
            ? [h('li', { class: 'muted' }, 'Kap boş.')]
            : sum.lines.map((l) => h('li', {}, h('span', {}, l.nameTr), h('span', { class: 'num' }, formatGrams(l.grams))))),
        );
      }
      emptyBtn.disabled = sum.lines.length === 0;

      const water = findProp(s, 'waterCup');
      const ml = water?.waterMl ?? 0;
      const cap = water?.waterCapacityMl ?? 0;
      setText(waterText, `${formatMl(ml)} / ${formatMl(cap)}`);
      waterMeter.set(cap > 0 ? ml / cap : 0, formatMl(ml));
      waterWarn.hidden = !water?.contaminated;

      setText(dropCount, String(s.droppings.length));
      setText(hygText, `${formatPercent(s.hygiene)} · ${hygieneLabel(s.hygiene)}`);
      hygMeter.set(s.hygiene, formatPercent(s.hygiene));
      cleanBtn.disabled = s.droppings.length === 0;

      if (!sizeDragging && document.activeElement !== sizeInput) {
        sizeInput.value = String(Math.round(s.bird.lengthDip));
        showSize();
      }
    },
  };
}
