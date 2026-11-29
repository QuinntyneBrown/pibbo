import { expect, type Locator, type Page } from '@playwright/test';
import { HomePage } from './home.page';

/** Count the toys (docs/mocks/pages/count-the-toys). Owns every selector for it. */
export class CountTheToysPage {
  readonly root: Locator;
  readonly instruction: Locator;
  readonly instructionPicture: Locator;
  readonly replay: Locator;
  readonly leave: Locator;
  readonly progress: Locator;
  readonly pibbo: Locator;
  /** Pibbo's puzzled "oh" mouth, drawn after a wrong answer. */
  readonly puzzled: Locator;
  readonly rug: Locator;
  readonly toys: Locator;
  readonly counted: Locator;
  readonly tally: Locator;
  readonly numerals: Locator;
  readonly answerBar: Locator;
  readonly message: Locator;
  readonly action: Locator;

  constructor(private readonly page: Page) {
    this.root = page.locator('.shell--count');
    this.instruction = page.locator('.bubble__text');
    this.instructionPicture = page.locator('.bubble__picture');
    this.replay = page.locator('.hear');
    this.leave = page.locator('.shell__top .chunky--icon');
    this.progress = page.locator('.progress');
    this.pibbo = page.locator('.shell__ask .pibbo');
    this.puzzled = this.pibbo.locator('.pibbo__beak-deep');
    this.rug = page.locator('.rug');
    this.toys = page.locator('.rug__toy');
    this.counted = page.locator('.rug__toy--counted');
    this.tally = page.locator('.tally__number');
    this.numerals = page.locator('.numeral');
    this.answerBar = page.locator('.answer-bar');
    this.message = page.locator('.answer-bar__message');
    this.action = page.locator('.answer-bar .chunky');
  }

  /** The prompt as drawn: how wide Pibbo is and how many lines the instruction takes. */
  async promptSize(): Promise<{ pibbo: number; lines: number }> {
    const pibbo = await this.pibbo.boundingBox();
    const lines = await this.instruction.evaluate((el) =>
      Math.round(el.getBoundingClientRect().height / parseFloat(getComputedStyle(el).lineHeight)),
    );
    return { pibbo: Math.round(pibbo!.width), lines };
  }

  /** The colours of the rug, of what lies behind a toy on it, and of the number counted. */
  async rugColours(): Promise<{ rug: string; behindToy: string; counted: string }> {
    return {
      rug: await this.rug.evaluate((el) => getComputedStyle(el).backgroundColor),
      behindToy: await this.toy(0).evaluate((el) => getComputedStyle(el).backgroundColor),
      counted: await this.tally.evaluate((el) => getComputedStyle(el).color),
    };
  }

  /** Where a toy's badge sits: its share of the toy's width, and whether it is at the lower right. */
  async badgePlace(index: number): Promise<{ small: boolean; lowerRight: boolean }> {
    const toy = (await this.toy(index).boundingBox())!;
    const badge = (await this.badge(index).boundingBox())!;
    return {
      small: badge.width / toy.width < 0.5,
      lowerRight:
        toy.x + toy.width - (badge.x + badge.width) < 10 &&
        toy.y + toy.height - (badge.y + badge.height) < 10,
    };
  }

  /** The answer bar as drawn: the message's colour, and whether the way on stands beside it. */
  async answerLook(): Promise<{ colour: string; oneRow: boolean }> {
    const message = (await this.message.boundingBox())!;
    const action = (await this.action.boundingBox())!;
    return {
      colour: await this.message.evaluate((el) => getComputedStyle(el).color),
      oneRow: message.y + message.height > action.y && action.y + action.height > message.y,
    };
  }

  toy(index: number): Locator {
    return this.toys.nth(index);
  }

  badge(index: number): Locator {
    return this.toys.nth(index).locator('.rug__badge');
  }

  /** The badges stamped by the latest touch, drawn popping in (`rug__badge--new`). */
  newBadges(): Locator {
    return this.rug.locator('.rug__badge--new');
  }

  /** The animation a toy's badge runs, or 'none'. */
  async badgeAnimation(index: number): Promise<string> {
    return this.badge(index).evaluate((el) => getComputedStyle(el).animationName);
  }

  numeral(n: number): Locator {
    return this.numerals.filter({ hasText: new RegExp(`^\\s*${n}\\s*$`) });
  }

  /** Opens Count the toys the way a child does: Count, then Count the toys on Home. */
  async openFromHome(): Promise<void> {
    const home = new HomePage(this.page);
    await home.open();
    await home.touch(home.group('Count'));
    await home.showActivity('Count the toys');
    await home.touch(home.activity('Count the toys'));
    await expect(this.root).toBeVisible();
  }

  /** Touches (phone) or clicks (desktop) a target. */
  async touch(target: Locator): Promise<void> {
    const hasTouch = await this.page.evaluate(() => matchMedia('(pointer: coarse)').matches);
    if (hasTouch) await target.tap();
    else await target.click();
  }

  /** How many toys this round shows. */
  async howMany(): Promise<number> {
    return this.toys.count();
  }

  /** Touches every toy once, in order. */
  async countAll(): Promise<number> {
    const n = await this.howMany();
    for (let i = 0; i < n; i++) await this.touch(this.toy(i));
    return n;
  }

  /** Chooses a numeral and touches Check. */
  async answer(n: number): Promise<void> {
    await this.touch(this.numeral(n));
    await this.touch(this.action);
  }

  /**
   * Taps `target` with a real fingertip's contact, as a tablet or a Surface reports it:
   * about 64 CSS px across, through Chromium's touch input.
   */
  async fingertipTap(target: Locator): Promise<void> {
    const box = await target.boundingBox();
    if (!box) throw new Error('target not shown');
    const point = {
      x: box.x + box.width / 2,
      y: box.y + box.height / 2,
      radiusX: 32,
      radiusY: 32,
      id: 1,
    };
    const cdp = await this.page.context().newCDPSession(this.page);
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [point] });
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await cdp.detach();
  }

  /** Two fingers land on two toys in the same moment, through Chromium's touch input. */
  async touchTwoAtOnce(a: Locator, b: Locator): Promise<void> {
    const [ba, bb] = [await a.boundingBox(), await b.boundingBox()];
    if (!ba || !bb) throw new Error('toy not shown');
    const at = (x: { x: number; y: number; width: number; height: number }, id: number) => ({
      x: x.x + x.width / 2,
      y: x.y + x.height / 2,
      radiusX: 4,
      radiusY: 4,
      id,
    });
    const cdp = await this.page.context().newCDPSession(this.page);
    const send = (type: string, touchPoints: object[]) =>
      cdp.send('Input.dispatchTouchEvent', { type, touchPoints } as never);
    await send('touchStart', [at(ba, 1), at(bb, 2)]);
    await send('touchEnd', []);
    await cdp.detach();
  }

  /** The bounding boxes of every toy. */
  async toyBoxes(): Promise<{ x: number; y: number; width: number; height: number }[]> {
    const boxes = [];
    for (const t of await this.toys.all()) {
      const b = await t.boundingBox();
      if (b) boxes.push(b);
    }
    return boxes;
  }

  /** Where each toy's centre lies, as a percentage of the rug's width and height. */
  async toyCentres(): Promise<{ x: number; y: number }[]> {
    return this.rug.evaluate((rug) => {
      const area = rug.getBoundingClientRect();
      return [...rug.querySelectorAll('.rug__toy')].map((toy) => {
        const box = toy.getBoundingClientRect();
        return {
          x: ((box.left + box.width / 2 - area.left) / area.width) * 100,
          y: ((box.top + box.height / 2 - area.top) / area.height) * 100,
        };
      });
    });
  }

  async scrolls(): Promise<boolean> {
    return this.page.evaluate(() => {
      const el = document.scrollingElement ?? document.documentElement;
      return el.scrollHeight > el.clientHeight || el.scrollWidth > el.clientWidth;
    });
  }

  /** Shows the tab again. */
  async showTab(): Promise<void> {
    await this.page.evaluate(() => {
      Object.defineProperty(document, 'visibilityState', { value: 'visible', configurable: true });
      Object.defineProperty(document, 'hidden', { value: false, configurable: true });
      document.dispatchEvent(new Event('visibilitychange'));
    });
  }

  /** Hides the tab, as when the screen locks or the child switches app. */
  async hideTab(): Promise<void> {
    await this.page.evaluate(() => {
      Object.defineProperty(document, 'visibilityState', { value: 'hidden', configurable: true });
      Object.defineProperty(document, 'hidden', { value: true, configurable: true });
      document.dispatchEvent(new Event('visibilitychange'));
    });
  }
}
