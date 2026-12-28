/**
 * "Kayıt" tab: export, backups and restore, offline policy, lights schedule, delete all data and
 * the last offline report.
 */
import type { Snapshot } from '../../../core/types';
import type { BackupInfo } from '../../../shared/ipc';
import type { PanelContext, TabView } from '../context';
import { readStorage, STORAGE_LIGHTS, STORAGE_OFFLINE_POLICY, writeStorage } from '../context';
import { confirmDialog } from '../dialog';
import { h, runCommand, section, StatusLine, uid } from '../dom';
import { formatBytes, formatDateTime, formatDuration, formatWholeHour } from '../format';
import type { OfflinePolicy } from '../logic';
import { DEFAULT_LIGHTS, OPTION_VITAL_KEYS, policyLabel, readHour, readPolicy, validateLights, vitalValue } from '../logic';

export function createKayitTab(ctx: PanelContext): TabView {
  const { bridge } = ctx;

  /* ---- export ---- */
  const exportStatus = new StatusLine();
  const exportBtn = h('button', { type: 'button', class: 'btn primary' }, 'Kaydı dışa aktar');
  exportBtn.addEventListener('click', async () => {
    exportBtn.disabled = true;
    try {
      const r = await bridge.exportSave();
      if (r.ok) exportStatus.show(r.path ? `Kayıt dışa aktarıldı: ${r.path}` : 'Kayıt dışa aktarıldı.', 'ok');
      else exportStatus.show(r.messageTr ?? 'Dışa aktarma yapılamadı.', 'error');
    } catch {
      exportStatus.show('Dışa aktarma yapılamadı.', 'error');
    } finally {
      exportBtn.disabled = false;
    }
  });
  const exportCard = section(
    'Dışa aktar',
    h('p', { class: 'hint' }, 'Papağanın bütün kaydı okunabilir bir JSON dosyası olarak seçtiğin yere kopyalanır. Dosya bilgisayarından dışarı gönderilmez.'),
    h('div', { class: 'actions' }, exportBtn),
    exportStatus.el,
  );

  /* ---- backups ---- */
  const backupStatus = new StatusLine();
  const backupBody = h('tbody', {});
  const backupTable = h(
    'table',
    { class: 'data' },
    h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Tarih'), h('th', { scope: 'col' }, 'Boyut'), h('th', { scope: 'col' }, h('span', { class: 'sr-only' }, 'İşlem')))),
    backupBody,
  );
  const renderBackups = (list: BackupInfo[]): void => {
    backupBody.replaceChildren();
    if (list.length === 0) {
      backupBody.appendChild(h('tr', {}, h('td', { colspan: 3, class: 'muted' }, 'Henüz yedek yok.')));
      return;
    }
    for (const b of list.slice().sort((a, c) => c.savedAtRealMs - a.savedAtRealMs)) {
      const when = formatDateTime(b.savedAtRealMs, false);
      const btn = h('button', { type: 'button', class: 'btn small', 'aria-label': `${when} yedeğini geri yükle` }, 'Geri yükle');
      btn.addEventListener('click', async () => {
        const yes = await confirmDialog({
          title: 'Yedek geri yüklensin mi?',
          body: `${when} tarihli yedek yüklenir. O andan sonra olan her şey (yaş, kaplar, dışkılar) yedekteki haline döner.`,
          confirmLabel: 'Geri yükle',
        });
        if (!yes) return;
        try {
          const r = await bridge.restoreBackup(b.file);
          backupStatus.show(r.ok ? (r.messageTr ?? 'Yedek geri yüklendi.') : (r.messageTr ?? 'Yedek geri yüklenemedi.'), r.ok ? 'ok' : 'error');
        } catch {
          backupStatus.show('Yedek geri yüklenemedi.', 'error');
        }
      });
      backupBody.appendChild(h('tr', {}, h('td', { class: 'tnum' }, when), h('td', { class: 'tnum' }, formatBytes(b.sizeBytes)), h('td', { class: 'right' }, btn)));
    }
  };
  const refreshBackups = async (): Promise<void> => {
    try {
      renderBackups(await bridge.listBackups());
    } catch {
      backupBody.replaceChildren(h('tr', {}, h('td', { colspan: 3, class: 'muted' }, 'Yedek listesi alınamadı.')));
    }
  };
  const backupCard = section('Yedekler', h('div', { class: 'table-scroll' }, backupTable), backupStatus.el);

  /* ---- offline policy ---- */
  const policyStatus = new StatusLine();
  const policyName = uid('policy');
  const policyInputs = new Map<OfflinePolicy, HTMLInputElement>();
  const policyBox = h('fieldset', { class: 'radios' }, h('legend', {}, 'Uygulama kapalıyken'));
  const policyText: Record<OfflinePolicy, string> = {
    maintenance:
      'Önerilen. Yaş takvimle ilerler; kütle, sağlık ve kap seviyeleri korunur. Bilgisayar günlerce kapalı kalsa da papağan aç ya da susuz kalmaz.',
    nearReal:
      'Kapalı geçen süre gerçeğe yakın biçimde simüle edilir: yer, içer, kapları tüketir, dışkılar. Kaplar boşalırsa açlık ve susuzluk gerçekten oluşur.',
  };
  for (const p of ['maintenance', 'nearReal'] as const) {
    const id = uid('pol');
    const descId = uid('pold');
    const input = h('input', { type: 'radio', id, name: policyName, value: p, 'aria-describedby': descId });
    input.addEventListener('change', async () => {
      if (!input.checked) return;
      const ok = await runCommand(ctx.send, { type: 'setOfflinePolicy', policy: p }, policyStatus, `Kapalıyken politika: ${policyLabel(p)}.`);
      if (ok) writeStorage(STORAGE_OFFLINE_POLICY, p);
    });
    policyInputs.set(p, input);
    policyBox.appendChild(h('div', { class: 'radio described' }, input, h('label', { for: id }, policyLabel(p)), h('p', { id: descId, class: 'hint' }, policyText[p])));
  }
  const policyCard = section('Kapalıyken ne olsun?', policyBox, policyStatus.el);

  /* ---- lights ---- */
  const lightsStatus = new StatusLine();
  const hourSelect = (labelText: string): { field: HTMLElement; select: HTMLSelectElement } => {
    const id = uid('hour');
    const select = h('select', { id });
    for (let hr = 0; hr < 24; hr++) select.appendChild(h('option', { value: hr }, formatWholeHour(hr)));
    return { field: h('div', { class: 'field' }, h('label', { for: id }, labelText), select), select };
  };
  const on = hourSelect('Işıklar açılır');
  const off = hourSelect('Işıklar kapanır');
  let lightsTouched = false;
  on.select.addEventListener('change', () => (lightsTouched = true));
  off.select.addEventListener('change', () => (lightsTouched = true));
  const lightsBtn = h('button', { type: 'submit', class: 'btn primary' }, 'Uygula');
  const lightsForm = h('form', { class: 'inline-form', novalidate: true }, on.field, off.field, lightsBtn);
  lightsForm.addEventListener('submit', async (ev) => {
    ev.preventDefault();
    const onHour = Number(on.select.value);
    const offHour = Number(off.select.value);
    const v = validateLights(onHour, offHour);
    if (!v.ok) {
      lightsStatus.show(v.messageTr, 'error');
      return;
    }
    const ok = await runCommand(ctx.send, { type: 'setLights', onHour, offHour }, lightsStatus, `Işıklar ${formatWholeHour(onHour)}–${formatWholeHour(offHour)} arasında açık.`);
    if (ok) {
      writeStorage(STORAGE_LIGHTS, `${onHour}-${offHour}`);
      lightsTouched = false;
    }
  });
  const lightsCard = section(
    'Gündüz ve gece',
    h('p', { class: 'hint' }, 'Papağanın odasındaki ışık düzeni. Jakolar geceleri 10–12 saat uyur; uyku saatlerini bu aralık belirler.'),
    lightsForm,
    lightsStatus.el,
  );

  /* ---- offline report ---- */
  const reportBox = h('div', {});
  const refreshReport = async (): Promise<void> => {
    let r = null;
    try {
      r = await bridge.getOfflineReport();
    } catch {
      reportBox.replaceChildren(h('p', { class: 'muted' }, 'Rapor alınamadı.'));
      return;
    }
    if (!r) {
      reportBox.replaceChildren(h('p', { class: 'muted' }, 'Henüz bir kapalı dönem yok.'));
      return;
    }
    reportBox.replaceChildren(
      h(
        'dl',
        { class: 'summary compact' },
        h('div', {}, h('dt', {}, 'Politika'), h('dd', {}, policyLabel(r.policy))),
        h('div', {}, h('dt', {}, 'Kapalı kalan süre'), h('dd', { class: 'num' }, formatDuration(r.elapsedRealS))),
        h('div', {}, h('dt', {}, 'Simüle edilen süre'), h('dd', { class: 'num' }, formatDuration(r.advancedSimS))),
      ),
      r.linesTr.length > 0 ? h('ul', { class: 'report' }, ...r.linesTr.map((l) => h('li', {}, l))) : h('p', { class: 'muted' }, 'Kayda değer bir olay yok.'),
    );
  };
  const reportCard = section('Yokluğunda simüle edilenler', reportBox);

  /* ---- delete ---- */
  const deleteStatus = new StatusLine();
  const deleteBtn = h('button', { type: 'button', class: 'btn danger' }, 'Bütün verileri sil');
  deleteBtn.addEventListener('click', async () => {
    const first = await confirmDialog({
      title: 'Bütün veriler silinsin mi?',
      body: 'Papağanın kaydı, bütün yedekleri ve ayarları bu bilgisayardan kalıcı olarak silinir. Önce “Kaydı dışa aktar” ile bir kopya almak isteyebilirsin.',
      confirmLabel: 'Devam et',
      danger: true,
    });
    if (!first) return;
    const second = await confirmDialog({
      title: 'Son onay',
      body: 'Bu işlem geri alınamaz.',
      confirmLabel: 'Kalıcı olarak sil',
      danger: true,
      typeToConfirm: 'SİL',
    });
    if (!second) return;
    try {
      const r = await bridge.deleteAllData();
      deleteStatus.show(r.ok ? (r.messageTr ?? 'Bütün veriler silindi.') : (r.messageTr ?? 'Silinemedi.'), r.ok ? 'ok' : 'error');
    } catch {
      deleteStatus.show('Silinemedi.', 'error');
    }
  });
  const deleteCard = section(
    'Verileri sil',
    h('p', { class: 'hint' }, 'Bütün kayıtlar yalnızca bu bilgisayarda tutulur. Silmek için iki kez onay istenir.'),
    h('div', { class: 'actions' }, deleteBtn),
    deleteStatus.el,
  );

  const el = h('div', { class: 'tab-body' }, h('div', { class: 'grid' }, exportCard, backupCard, policyCard, lightsCard, reportCard, deleteCard));

  const syncOptions = (s: Snapshot | null): void => {
    const policy = readPolicy(vitalValue(s, OPTION_VITAL_KEYS.offlinePolicy)) ?? readPolicy(readStorage(STORAGE_OFFLINE_POLICY)) ?? 'maintenance';
    for (const [p, input] of policyInputs) if (document.activeElement !== input) input.checked = p === policy;
    if (lightsTouched) return;
    const stored = (readStorage(STORAGE_LIGHTS) ?? '').split('-');
    const onH = readHour(vitalValue(s, OPTION_VITAL_KEYS.lightsOn)) ?? readHour(stored[0]) ?? DEFAULT_LIGHTS.onHour;
    const offH = readHour(vitalValue(s, OPTION_VITAL_KEYS.lightsOff)) ?? readHour(stored[1]) ?? DEFAULT_LIGHTS.offHour;
    if (document.activeElement !== on.select) on.select.value = String(onH);
    if (document.activeElement !== off.select) off.select.value = String(offH);
  };

  return {
    id: 'kayit',
    el,
    update: syncOptions,
    activated() {
      syncOptions(ctx.latest());
      void refreshBackups();
      void refreshReport();
    },
  };
}
