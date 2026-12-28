/**
 * DOM labels drawn over the canvas: the hover label, the "GEÇİCİ MODEL" tag and the camera /
 * microphone indicators. Positions are room DIP = CSS pixels. Nothing here catches the pointer
 * (see overlay.css), so labels never block clicks.
 */

const SVG_NS = 'http://www.w3.org/2000/svg';

function icon(paths: string[], title: string): HTMLElement {
  const wrap = document.createElement('span');
  wrap.className = 'sense-icon';
  wrap.title = title;
  wrap.setAttribute('role', 'img');
  wrap.setAttribute('aria-label', title);
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('viewBox', '0 0 16 16');
  svg.setAttribute('width', '12');
  svg.setAttribute('height', '12');
  for (const d of paths) {
    const p = document.createElementNS(SVG_NS, 'path');
    p.setAttribute('d', d);
    p.setAttribute('fill', 'currentColor');
    svg.appendChild(p);
  }
  wrap.appendChild(svg);
  return wrap;
}

const CAMERA_PATHS = ['M2 4.5h8a1 1 0 0 1 1 1v1.2l3-1.9v6.4l-3-1.9v1.2a1 1 0 0 1-1 1H2a1 1 0 0 1-1-1v-5a1 1 0 0 1 1-1z'];
const MIC_PATHS = [
  'M8 1.5a2 2 0 0 1 2 2v4a2 2 0 0 1-4 0v-4a2 2 0 0 1 2-2z',
  'M4 7.2h1.1a2.9 2.9 0 0 0 5.8 0H12a4 4 0 0 1-3.4 3.9V13H11v1.2H5V13h2.4v-1.9A4 4 0 0 1 4 7.2z',
];

export class OverlayLabels {
  private readonly root: HTMLElement;
  private readonly hover: HTMLElement;
  private readonly hoverTitle: HTMLElement;
  private readonly hoverSub: HTMLElement;
  private readonly badge: HTMLElement;
  private readonly tag: HTMLElement;
  private readonly camera: HTMLElement;
  private readonly microphone: HTMLElement;

  constructor(parent: HTMLElement) {
    this.root = document.createElement('div');
    this.root.className = 'labels';

    this.hover = document.createElement('div');
    this.hover.className = 'hover-label';
    this.hover.hidden = true;
    this.hoverTitle = document.createElement('strong');
    this.hoverSub = document.createElement('span');
    this.hover.append(this.hoverTitle, this.hoverSub);

    this.badge = document.createElement('div');
    this.badge.className = 'stand-badge';
    this.tag = document.createElement('span');
    this.tag.className = 'placeholder-tag';
    this.tag.textContent = 'GEÇİCİ MODEL';
    this.tag.title = 'Bu kuş kodla üretilmiş geçici bir modeldir.';
    this.tag.hidden = true;
    this.camera = icon(CAMERA_PATHS, 'Kamera açık');
    this.microphone = icon(MIC_PATHS, 'Mikrofon açık');
    this.camera.hidden = true;
    this.microphone.hidden = true;
    this.badge.append(this.camera, this.microphone, this.tag);

    this.root.append(this.badge, this.hover);
    parent.appendChild(this.root);
  }

  /** Small label above a point (room DIP). `sub` is the second, quieter line. */
  showHover(title: string, sub: string, x: number, y: number): void {
    this.hoverTitle.textContent = title;
    this.hoverSub.textContent = sub;
    this.hoverSub.hidden = sub.length === 0;
    this.hover.hidden = false;
    this.hover.style.transform = `translate(${Math.round(x)}px, ${Math.round(y)}px) translate(-50%, -100%)`;
  }

  hideHover(): void {
    this.hover.hidden = true;
  }

  /**
   * Tag and sense indicators beside the foot of the stand. The indicators are hidden when the
   * sense is off, so nothing is shown when both are off.
   */
  setBadge(placeholder: boolean, senses: { camera: boolean; microphone: boolean }, x: number, y: number): void {
    this.tag.hidden = !placeholder;
    this.camera.hidden = !senses.camera;
    this.microphone.hidden = !senses.microphone;
    this.badge.hidden = !placeholder && !senses.camera && !senses.microphone;
    this.badge.style.transform = `translate(${Math.round(x)}px, ${Math.round(y)}px) translate(-50%, -100%)`;
  }

  dispose(): void {
    this.root.remove();
  }
}
