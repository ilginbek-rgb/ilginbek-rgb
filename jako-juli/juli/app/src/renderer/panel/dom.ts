/**
 * Tiny DOM helpers (no framework). Text is always set through textContent, never innerHTML.
 */
import type { Command, CommandResult } from '../../core/types';

type Attrs = Record<string, string | number | boolean | null | undefined>;
type Child = Node | string | null | undefined | false;

/** Create an element. Attribute `class` sets className; boolean true sets an empty attribute; false/null skip it. */
export function h<K extends keyof HTMLElementTagNameMap>(tag: K, attrs: Attrs = {}, ...children: Child[]): HTMLElementTagNameMap[K] {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) {
    if (v === undefined || v === null || v === false) continue;
    if (k === 'class') el.className = String(v);
    else el.setAttribute(k, v === true ? '' : String(v));
  }
  append(el, ...children);
  return el;
}

export function append(parent: Node, ...children: Child[]): void {
  for (const c of children) {
    if (c === null || c === undefined || c === false) continue;
    parent.appendChild(typeof c === 'string' ? document.createTextNode(c) : c);
  }
}

/** Set text only when it changed (keeps selection and avoids needless layout work). */
export function setText(el: Element, text: string): void {
  if (el.textContent !== text) el.textContent = text;
}

let idCounter = 0;
export function uid(prefix: string): string {
  idCounter += 1;
  return `${prefix}-${idCounter}`;
}

/** A polite live region for command feedback. */
export class StatusLine {
  readonly el: HTMLParagraphElement;
  private timer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    this.el = h('p', { class: 'status-line', role: 'status', 'aria-live': 'polite' });
  }

  show(text: string, kind: 'ok' | 'error' | 'info' = 'info'): void {
    this.el.textContent = text;
    this.el.dataset['kind'] = kind;
    if (this.timer !== null) clearTimeout(this.timer);
    // Errors stay until the next action; confirmations fade after a while.
    this.timer = kind === 'error' ? null : setTimeout(() => this.clear(), 6000);
  }

  clear(): void {
    this.el.textContent = '';
    delete this.el.dataset['kind'];
  }
}

/**
 * Send a command and report the outcome on `status`. A refusal shows the core's Turkish message.
 * Returns whether the core accepted the command.
 */
export async function runCommand(send: (c: Command) => Promise<CommandResult>, cmd: Command, status: StatusLine, okText: string): Promise<boolean> {
  try {
    const r = await send(cmd);
    if (r.ok) status.show(okText, 'ok');
    else status.show(r.messageTr ?? 'İşlem kabul edilmedi.', 'error');
    return r.ok;
  } catch {
    status.show('Simülasyona ulaşılamadı. Lütfen tekrar dene.', 'error');
    return false;
  }
}

/** A labelled section card. */
export function section(title: string, ...children: Child[]): HTMLElement {
  const id = uid('sec');
  return h('section', { class: 'card', 'aria-labelledby': id }, h('h2', { id }, title), ...children);
}

/** Horizontal meter with an accessible value. */
export function meter(labelId: string): { el: HTMLElement; set(frac: number, text: string): void } {
  const fill = h('span', { class: 'meter-fill' });
  const el = h('span', { class: 'meter', role: 'meter', 'aria-labelledby': labelId, 'aria-valuemin': 0, 'aria-valuemax': 100 }, fill);
  return {
    el,
    set(frac, text) {
      const pct = Math.max(0, Math.min(1, Number.isFinite(frac) ? frac : 0)) * 100;
      fill.style.width = `${pct.toFixed(1)}%`;
      el.setAttribute('aria-valuenow', pct.toFixed(0));
      el.setAttribute('aria-valuetext', text);
    },
  };
}
