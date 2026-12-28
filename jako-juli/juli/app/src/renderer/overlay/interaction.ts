/**
 * Pointer handling of the click-through overlay. The window ignores the mouse (the main process
 * forwards mouse moves only).
 *
 * Passive mode (the app): the pointer position is passed on to the core, so the bird can watch a
 * moving pointer, and nothing else happens: no hover label, no click, the window never asks to
 * become interactive. Care (food, water, cleaning) is done from the panel.
 *
 * Interactive mode (dev harness only): the window becomes interactive while the pointer is over
 * the bird, a cup, a dropping or the toy, and falls back to click-through when it stops moving.
 */
import type { Command, CommandResult, Snapshot } from '../../core/types';
import type { HitCircle } from '../rig';
import { hitTest } from './hitTest';
import type { Hit } from './hitTest';
import { propRect } from './layout';

/** Without a mouse move for this long the window goes back to click-through. */
export const INTERACTIVE_TIMEOUT_MS = 1500;
/** While interactive and the pointer keeps moving, `setInteractive(true)` is repeated this often. */
export const INTERACTIVE_HEARTBEAT_MS = 500;
/** Pointer positions go to the core (what the bird sees of it) at most this often. */
export const POINTER_SEND_MS = 150;

export interface InteractionHost {
  setInteractive(on: boolean): void;
  command(cmd: Command): Promise<CommandResult>;
  openPanel(tab?: string): void;
  latest(): Snapshot | null;
  roomKey(): string | null;
  birdCircles(): HitCircle[] | undefined;
  droppingsHidden(): boolean;
  showHover(title: string, sub: string, x: number, y: number): void;
  hideHover(): void;
  setCursor(pointer: boolean): void;
}

function sameHit(a: Hit | null, b: Hit | null): boolean {
  return a === b || (!!a && !!b && a.kind === b.kind && a.id === b.id);
}

export class Interaction {
  private interactive = false;
  private hit: Hit | null = null;
  private timer = 0;
  private x = 0;
  private y = 0;
  private hasPointer = false;
  private lastBeatMs = 0;
  /** Last pointer sample sent to the core (position, time ms), for the speed estimate. */
  private sent: { x: number; y: number; ms: number } | null = null;
  /** The latest position that came too soon after the last sample: it goes out when the interval is over. */
  private pending: { x: number; y: number } | null = null;
  private pendingTimer = 0;

  constructor(
    private readonly host: InteractionHost,
    private readonly passive = false,
  ) {}

  /** Wire DOM events; returns the function that removes them again. */
  attach(target: Window): () => void {
    const move = (e: MouseEvent): void => this.pointerMoved(e.clientX, e.clientY);
    const click = (e: MouseEvent): void => this.clicked(e.clientX, e.clientY);
    const leave = (): void => this.release();
    target.addEventListener('mousemove', move);
    target.addEventListener('click', click);
    target.addEventListener('blur', leave);
    target.document.addEventListener('mouseleave', leave);
    return () => {
      if (this.pendingTimer) clearTimeout(this.pendingTimer);
      this.pendingTimer = 0;
      this.pending = null;
      target.removeEventListener('mousemove', move);
      target.removeEventListener('click', click);
      target.removeEventListener('blur', leave);
      target.document.removeEventListener('mouseleave', leave);
      this.release();
    };
  }

  pointerMoved(x: number, y: number): void {
    this.x = x;
    this.y = y;
    this.hasPointer = true;
    this.sendPointer(x, y);
    if (this.passive) return;
    this.evaluate();
    if (this.timer) clearTimeout(this.timer);
    this.timer = window.setTimeout(() => {
      this.timer = 0;
      this.release();
    }, INTERACTIVE_TIMEOUT_MS);
  }

  /** Re-test after a new frame: the bird may have moved under (or away from) a resting pointer. */
  refresh(): void {
    if (!this.passive && this.hasPointer && this.timer) this.evaluate();
  }

  clicked(x: number, y: number): void {
    if (this.passive) return;
    const hit = this.test(x, y);
    if (!hit) return;
    switch (hit.kind) {
      case 'dropping':
        void this.host.command({ type: 'cleanDropping', id: hit.id });
        break;
      case 'waterCup':
        void this.host.command({ type: 'refillWater' });
        break;
      case 'foodCup':
        this.host.openPanel('bakim');
        break;
      case 'bird':
        this.host.openPanel('durum');
        break;
      case 'toy':
        break;
    }
  }

  /**
   * Throttled pointer samples for the core, where the pointer is a thing the bird sees round
   * itself (what it does about it is up to its brain). Speed is the mean over the interval since
   * the last sample, DIP/s. A position that comes too soon is not dropped: the latest one goes
   * out when the interval is over, so the core also learns where the pointer stopped.
   */
  private sendPointer(x: number, y: number): void {
    const room = this.host.roomKey();
    if (room === null) return;
    const now = performance.now();
    const prev = this.sent;
    if (prev && now - prev.ms < POINTER_SEND_MS) {
      this.pending = { x, y };
      if (!this.pendingTimer) {
        this.pendingTimer = window.setTimeout(() => {
          this.pendingTimer = 0;
          const p = this.pending;
          this.pending = null;
          if (p) this.sendPointer(p.x, p.y);
        }, POINTER_SEND_MS - (now - prev.ms) + 1);
      }
      return;
    }
    this.pending = null;
    const dtS = prev ? (now - prev.ms) / 1000 : 0;
    // A long pause means the pointer just arrived: no speed estimate from a stale sample.
    const speedDipS = prev && dtS > 0 && dtS < 1 ? Math.hypot(x - prev.x, y - prev.y) / dtS : 0;
    this.sent = { x, y, ms: now };
    void this.host.command({ type: 'pointer', room, x, y, speedDipS });
  }

  /** Fail-safe: back to click-through, nothing hovered. */
  release(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = 0;
    this.hasPointer = false;
    this.apply(null);
  }

  private test(x: number, y: number): Hit | null {
    const s = this.host.latest();
    const room = this.host.roomKey();
    if (!s || room === null) return null;
    return hitTest(s, room, x, y, { birdCircles: this.host.birdCircles(), droppingsHidden: this.host.droppingsHidden() });
  }

  private evaluate(): void {
    this.apply(this.test(this.x, this.y));
  }

  private apply(hit: Hit | null): void {
    const on = hit !== null;
    const now = performance.now();
    // Tell the main process when the state changes, plus a slow heartbeat while the pointer moves
    // over something: the main process drops interactivity by itself after 1.5 s without one.
    if (on !== this.interactive) {
      this.interactive = on;
      this.lastBeatMs = now;
      this.host.setInteractive(on);
      this.host.setCursor(on);
    } else if (on && this.hasPointer && this.timer !== 0 && now - this.lastBeatMs >= INTERACTIVE_HEARTBEAT_MS) {
      this.lastBeatMs = now;
      this.host.setInteractive(true);
    }
    if (hit && hit.kind === 'bird') {
      // The label follows the bird, so it is refreshed even while the hit stays the same.
      this.showLabel(hit);
    } else if (!sameHit(hit, this.hit)) {
      if (hit) this.showLabel(hit);
      else this.host.hideHover();
    }
    this.hit = hit;
  }

  private showLabel(hit: Hit): void {
    const s = this.host.latest();
    if (!s) return;
    if (hit.kind === 'bird') {
      const circles = this.host.birdCircles();
      let top = s.bird.y - s.bird.lengthDip * 0.6;
      let x = s.bird.x;
      if (circles && circles.length > 0) {
        top = Math.min(...circles.map((c) => c.y - c.r));
        x = (Math.min(...circles.map((c) => c.x - c.r)) + Math.max(...circles.map((c) => c.x + c.r))) / 2;
      }
      this.host.showHover(s.named && s.name ? s.name : 'Papağan', s.behaviour.labelTr, x, Math.max(34, top - 6));
      return;
    }
    if (hit.kind === 'dropping') {
      const d = s.droppings.find((it) => it.id === hit.id);
      if (d) this.host.showHover('Dışkı', 'temizlemek için tıkla', d.x, d.y - 16);
      return;
    }
    const prop = s.props.find((p) => p.id === hit.id);
    if (!prop) return;
    const r = propRect(prop);
    if (hit.kind === 'waterCup') this.host.showHover('Su kabı', prop.contaminated ? 'kirlenmiş — tazelemek için tıkla' : 'tazelemek için tıkla', prop.x, r.y0 - 8);
    else if (hit.kind === 'foodCup') this.host.showHover('Yem kabı', 'bakım panelini aç', prop.x, r.y0 - 8);
    else this.host.showHover('Oyuncak', '', prop.x, r.y0 - 8);
  }
}
