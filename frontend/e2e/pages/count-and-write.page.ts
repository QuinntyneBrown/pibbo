import { expect, type Locator, type Page } from '@playwright/test';
import { HomePage } from './home.page';

/** Count and write to 20 (docs/mocks/pages/count-and-write). Owns every selector for it. */
export class CountAndWritePage {
  readonly root: Locator;
  readonly title: Locator;
  readonly instruction: Locator;
  readonly instructionPicture: Locator;
  readonly replay: Locator;
  readonly leave: Locator;
  readonly progress: Locator;
  readonly pibbo: Locator;
  readonly track: Locator;
  readonly cells: Locator;
  readonly done: Locator;
  readonly next: Locator;
  readonly later: Locator;
  readonly target: Locator;
  readonly writePad: Locator;
  readonly surface: Locator;
  readonly guide: Locator;
  readonly ink: Locator;
  readonly model: Locator;
  readonly padClear: Locator;
  readonly useKeys: Locator;
  readonly usePad: Locator;
  readonly pad: Locator;
  readonly slots: Locator;
  readonly filledSlots: Locator;
  readonly answerSlots: Locator;
  readonly written: Locator;
  readonly clear: Locator;
  readonly keys: Locator;
  readonly litKey: Locator;
  readonly answerBar: Locator;
  readonly message: Locator;
  readonly action: Locator;

  constructor(private readonly page: Page) {
    this.root = page.locator('.shell--count');
    this.title = page.locator('.shell__game h1');
    this.instruction = page.locator('.bubble__text');
    this.instructionPicture = page.locator('.bubble__picture');
    this.replay = page.locator('.hear');
    this.leave = page.locator('.shell__top .chunky--icon');
    this.progress = page.locator('.progress');
    this.pibbo = page.locator('.shell__ask .pibbo');
    this.track = page.locator('.track');
    this.cells = page.locator('.track__cell');
    this.done = page.locator('.track__cell--done');
    this.next = page.locator('.track__cell--next');
    this.later = page.locator('.track__cell--later');
    this.target = page.locator('.track__cell--target');
    this.writePad = page.locator('.write-pad');
    this.surface = page.locator('.write-pad__surface');
    this.guide = page.locator('.write-pad__guide');
    this.ink = page.locator('.write-pad__ink:not(.write-pad__ink--model)');
    this.model = page.locator('.write-pad__ink--model');
    this.padClear = page.locator('.write-pad__clear');
    this.useKeys = page.locator('.write-pad__keys');
    this.usePad = page.locator('.digit-pad__write');
    this.pad = page.locator('.digit-pad');
    this.slots = page.locator('.digit-pad__slot');
    this.filledSlots = page.locator('.digit-pad__slot--filled');
    this.answerSlots = page.locator('.digit-pad__slot--answer');
    this.written = page.locator('.digit-pad__slots');
    this.clear = page.locator('.digit-pad__clear');
    this.keys = page.locator('.digit-pad__key');
    this.litKey = page.locator('.digit-pad__key--lit');
    this.answerBar = page.locator('.answer-bar');
    this.message = page.locator('.answer-bar__message');
    this.action = page.locator('.answer-bar .chunky');
  }

  /** The track cell of number `n` (1 to 20). */
  cell(n: number): Locator {
    return this.cells.nth(n - 1);
  }

  key(digit: number): Locator {
    return this.keys.filter({ hasText: new RegExp(`^\\s*${digit}\\s*$`) });
  }

  /** Opens Count and write the way a child does: Count, then Count and write on Home. */
  async openFromHome(): Promise<void> {
    const home = new HomePage(this.page);
    await home.open();
    await home.touch(home.group('Count'));
    await home.showActivity('Count and write');
    await home.touch(home.activity('Count and write'));
    await expect(this.root).toBeVisible();
  }

  /** Touches (phone) or clicks (desktop) a target. */
  async touch(target: Locator): Promise<void> {
    const hasTouch = await this.page.evaluate(() => matchMedia('(pointer: coarse)').matches);
    if (hasTouch) await target.tap();
    else await target.click();
  }

  /** Touches the next number until the track reaches the target; returns the target. */
  async countAlong(): Promise<number> {
    for (let n = 1; n <= 20; n++) {
      if ((await this.next.count()) === 0) break;
      await expect(this.cell(n)).toHaveClass(/track__cell--next/);
      await this.touch(this.cell(n));
      await expect(this.cell(n)).toHaveClass(/track__cell--done/);
    }
    await expect(this.writePad).toBeVisible();
    await expect(this.writePad).not.toHaveAttribute('aria-disabled', 'true');
    return (await this.done.count()) + 1;
  }

  /** Opens the number keys in place of the pad. */
  async openKeys(): Promise<void> {
    await this.touch(this.useKeys);
    await expect(this.pad).toBeVisible();
  }

  /** Touches each digit of `digits` in turn. */
  async write(digits: string): Promise<void> {
    for (const d of digits) await this.touch(this.key(Number(d)));
  }

  /** Writes `digits` on the number keys and touches Check. */
  async answer(digits: string): Promise<void> {
    await this.write(digits);
    await this.touch(this.action);
  }

  /** The dotted outline the pad shows, as strokes of [x, y] in the pad's own units. */
  async outline(): Promise<[number, number][][]> {
    const d = (await this.guide.getAttribute('d')) ?? '';
    return d
      .split('M')
      .filter((part) => part.trim())
      .map((part) =>
        part.split('L').map(
          (pair) =>
            pair
              .trim()
              .split(/[\s,]+/)
              .map(Number) as [number, number],
        ),
      );
  }

  /**
   * Draws each stroke with the mouse, a point every few units, in the pad's own units
   * (200 x 120). A mouse draws as a finger does.
   */
  async draw(strokes: readonly (readonly (readonly [number, number])[])[]): Promise<void> {
    const box = (await this.surface.boundingBox())!;
    const at = ([x, y]: readonly [number, number]) => ({
      x: box.x + (x / 200) * box.width,
      y: box.y + (y / 120) * box.height,
    });
    for (const stroke of strokes) {
      const first = at(stroke[0]!);
      await this.page.mouse.move(first.x, first.y);
      await this.page.mouse.down();
      for (let i = 1; i < stroke.length; i++) {
        const from = at(stroke[i - 1]!);
        const to = at(stroke[i]!);
        const steps = Math.max(1, Math.round(Math.hypot(to.x - from.x, to.y - from.y) / 6));
        await this.page.mouse.move(to.x, to.y, { steps });
      }
      await this.page.mouse.up();
    }
  }

  /** Traces the dotted numeral, a little off the dots, and waits for its strokes to show. */
  async trace(offset: readonly [number, number] = [3, -2]): Promise<void> {
    const strokes = (await this.outline()).map((stroke) =>
      stroke.map(([x, y]) => [x + offset[0], y + offset[1]] as const),
    );
    const before = await this.ink.count();
    await this.draw(strokes);
    await expect(this.ink).toHaveCount(before + strokes.length);
  }

  /** Draws a scribble that is not the numeral: a zigzag across the whole pad. */
  async scribble(): Promise<void> {
    const zigzag: [number, number][] = [];
    for (let i = 0; i <= 10; i++) zigzag.push([10 + i * 18, i % 2 ? 110 : 10]);
    const before = await this.ink.count();
    await this.draw([zigzag]);
    await expect(this.ink).toHaveCount(before + 1);
  }

  /**
   * Touches the pad through the browser's touch input (Chromium's DevTools protocol), so a
   * contact's size and a second finger are real: `fingers` are drawn together, each moving
   * from its first point to its last.
   */
  async touchDraw(
    fingers: readonly { from: [number, number]; to: [number, number]; radius?: number }[],
  ): Promise<void> {
    const box = (await this.surface.boundingBox())!;
    const at = ([x, y]: [number, number]) => ({
      x: box.x + (x / 200) * box.width,
      y: box.y + (y / 120) * box.height,
    });
    const cdp = await this.page.context().newCDPSession(this.page);
    const points = (t: number) =>
      fingers.map((f, id) => {
        const from = at(f.from);
        const to = at(f.to);
        const r = f.radius ?? 4;
        return {
          x: from.x + (to.x - from.x) * t,
          y: from.y + (to.y - from.y) * t,
          radiusX: r,
          radiusY: r,
          id,
        };
      });
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: points(0) });
    for (let step = 1; step <= 8; step++) {
      await cdp.send('Input.dispatchTouchEvent', {
        type: 'touchMove',
        touchPoints: points(step / 8),
      });
    }
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await cdp.detach();
  }

  /** Starts noting each digit key Pibbo lights, in order, however briefly it is lit. */
  async watchLitKeys(): Promise<void> {
    await this.page.evaluate(() => {
      const seen: string[] = [];
      (window as unknown as { __lit: string[] }).__lit = seen;
      new MutationObserver((changes) => {
        for (const c of changes) {
          const el = c.target as HTMLElement;
          if (el.classList?.contains('digit-pad__key--lit')) seen.push(el.textContent!.trim());
        }
      }).observe(document.body, { subtree: true, attributes: true, attributeFilter: ['class'] });
    });
  }

  /** The digit keys Pibbo has lit since `watchLitKeys`. */
  async litKeys(): Promise<string[]> {
    return this.page.evaluate(() => [...(window as unknown as { __lit: string[] }).__lit]);
  }

  async boxes(target: Locator): Promise<{ x: number; y: number; width: number; height: number }[]> {
    const boxes = [];
    for (const t of await target.all()) {
      const b = await t.boundingBox();
      if (b) boxes.push(b);
    }
    return boxes;
  }

  async scrolls(): Promise<boolean> {
    return this.page.evaluate(() => {
      const el = document.scrollingElement ?? document.documentElement;
      return el.scrollHeight > el.clientHeight || el.scrollWidth > el.clientWidth;
    });
  }

  /** Whether the whole of `target` lies inside the viewport. */
  async inView(target: Locator): Promise<boolean> {
    const b = await target.boundingBox();
    const v = this.page.viewportSize();
    if (!b || !v) return false;
    return b.x >= 0 && b.y >= 0 && b.x + b.width <= v.width && b.y + b.height <= v.height;
  }
}
