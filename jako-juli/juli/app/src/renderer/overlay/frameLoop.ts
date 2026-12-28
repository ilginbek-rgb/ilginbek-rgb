/**
 * On-demand frame scheduler. There is no permanent 60 fps loop: frames are requested at the rate
 * the scene currently needs (0 = none until asked), and low rates use a timer instead of
 * spinning requestAnimationFrame.
 */
export class FrameLoop {
  private fps = 0;
  private raf = 0;
  private timer = 0;
  private lastMs = 0;
  private stopped = false;

  constructor(private readonly render: (nowMs: number) => void) {}

  get currentFps(): number {
    return this.fps;
  }

  /** Target frame rate from now on. Raising it takes effect immediately. */
  setFps(fps: number): void {
    const next = Math.max(0, fps);
    if (next === this.fps) return;
    const faster = next > this.fps;
    this.fps = next;
    if (faster && this.timer) {
      clearTimeout(this.timer);
      this.timer = 0;
    }
    this.schedule();
  }

  /** Draw one frame as soon as possible, whatever the current rate. */
  requestOnce(): void {
    if (this.stopped || this.raf) return;
    if (this.timer) {
      clearTimeout(this.timer);
      this.timer = 0;
    }
    this.raf = requestAnimationFrame(this.tick);
  }

  stop(): void {
    this.stopped = true;
    if (this.raf) cancelAnimationFrame(this.raf);
    if (this.timer) clearTimeout(this.timer);
    this.raf = 0;
    this.timer = 0;
  }

  private readonly tick = (nowMs: number): void => {
    this.raf = 0;
    this.lastMs = nowMs;
    this.render(nowMs);
    this.schedule();
  };

  private schedule(): void {
    if (this.stopped || this.raf || this.timer || this.fps <= 0) return;
    if (this.fps >= 30) {
      this.raf = requestAnimationFrame(this.tick);
      return;
    }
    const wait = Math.max(0, 1000 / this.fps - (performance.now() - this.lastMs));
    this.timer = window.setTimeout(() => {
      this.timer = 0;
      if (!this.stopped && !this.raf) this.raf = requestAnimationFrame(this.tick);
    }, wait);
  }
}
