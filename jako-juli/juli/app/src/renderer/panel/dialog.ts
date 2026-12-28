/**
 * Accessible confirmation dialog built on the native <dialog> element (focus trap and Esc for free).
 */
import { h, uid } from './dom';

export interface ConfirmOptions {
  title: string;
  body: string;
  confirmLabel: string;
  cancelLabel?: string;
  /** Destructive actions get a red confirm button. */
  danger?: boolean;
  /** When set, the user must type exactly this text before the confirm button enables. */
  typeToConfirm?: string;
}

export function confirmDialog(o: ConfirmOptions): Promise<boolean> {
  return new Promise((resolve) => {
    const titleId = uid('dlg-title');
    const bodyId = uid('dlg-body');
    const ok = h('button', { type: 'button', class: o.danger ? 'btn danger' : 'btn primary' }, o.confirmLabel);
    const cancel = h('button', { type: 'button', class: 'btn' }, o.cancelLabel ?? 'Vazgeç');
    let input: HTMLInputElement | null = null;
    let inputBlock: HTMLElement | null = null;
    if (o.typeToConfirm !== undefined) {
      const inputId = uid('dlg-input');
      const expected = o.typeToConfirm;
      input = h('input', { id: inputId, type: 'text', autocomplete: 'off', spellcheck: 'false' });
      inputBlock = h('div', { class: 'field' }, h('label', { for: inputId }, `Onaylamak için “${expected}” yaz`), input);
      ok.disabled = true;
      input.addEventListener('input', () => {
        ok.disabled = input?.value.trim().toLocaleUpperCase('tr') !== expected.toLocaleUpperCase('tr');
      });
    }
    const dlg = h(
      'dialog',
      { class: 'dialog', 'aria-labelledby': titleId, 'aria-describedby': bodyId },
      h('h2', { id: titleId }, o.title),
      h('p', { id: bodyId }, o.body),
      inputBlock,
      h('div', { class: 'dialog-actions' }, cancel, ok),
    );
    let answered = false;
    const finish = (v: boolean): void => {
      if (answered) return;
      answered = true;
      dlg.close();
      dlg.remove();
      resolve(v);
    };
    ok.addEventListener('click', () => finish(true));
    cancel.addEventListener('click', () => finish(false));
    dlg.addEventListener('close', () => finish(false));
    document.body.appendChild(dlg);
    dlg.showModal();
    (input ?? cancel).focus();
  });
}
