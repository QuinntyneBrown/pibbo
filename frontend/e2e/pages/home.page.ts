import { expect, type Locator, type Page } from '@playwright/test';

export type GroupName = 'Count' | 'Read';

interface Box {
  x: number;
  y: number;
  width: number;
  height: number;
}

/** The heading each game is under on Home, as the mocks draw them (docs/mocks/pages/home). */
const HEADING_OF: Readonly<Record<string, string>> = {
  'Count the toys': 'Counting',
  'Count and write': 'Counting',
  'Skip-count': 'Counting',
  'Counting dance': 'Counting',
  'Which is bigger?': 'Numbers',
  'Rocket countdown': 'Numbers',
  'Add together': 'Numbers',
  'Letter sounds': 'Letters',
  'Big and small letters': 'Letters',
  'Sound it out': 'Sounds into words',
  'Spell by sound': 'Sounds into words',
  'Words and pictures': 'Words and sentences',
  'Spot the word': 'Words and sentences',
  'Rhyme time': 'Words and sentences',
  'Build a sentence': 'Words and sentences',
};

/** The Home screen. Owns every selector for it; specs never hold one. */
export class HomePage {
  readonly root: Locator;
  /** The top bar: the wordmark, the pills and the grown-up entry (ADR 0044). */
  readonly top: Locator;
  readonly wordmark: Locator;
  readonly main: Locator;
  /** The subject tabs' nav, "Subjects" (L2-043 #1). */
  readonly subjects: Locator;
  /** The subject tabs, Counting and Reading; `group('Count')` finds Counting. */
  readonly groups: Locator;
  readonly activities: Locator;
  readonly activityGroupTitle: Locator;
  /** The chosen group's headings: one heading's games show at a time (L2-043 #5). */
  readonly headings: Locator;
  /** The chosen group's lesson card (L2-043 #1 to #4). */
  readonly lessonCard: Locator;
  /** The lesson card's greeting and title: one target that speaks them (L2-043 #2). */
  readonly lessonHear: Locator;
  readonly lessonGreeting: Locator;
  readonly lessonTitle: Locator;
  /** Start or Keep going: opens the lesson where the child left off (L2-043 #3). */
  readonly lesson: Locator;
  /** The step dots, one image named "2 of 5 games done". */
  readonly lessonDots: Locator;
  readonly lessonPibbo: Locator;
  /** The child pill: the name a grown-up set, under the top bar (L2-041 #4). */
  readonly me: Locator;
  readonly childPill: Locator;
  readonly childInitial: Locator;
  /** The star pill: every star earned, under the top bar (L2-042 #4). */
  readonly starPill: Locator;

  constructor(private readonly page: Page) {
    this.root = page.locator('.home');
    this.top = page.locator('.home__top');
    this.wordmark = page.locator('.home__top .wordmark');
    this.main = page.locator('main#main');
    this.subjects = page.locator('nav.home__subjects');
    this.groups = page.locator('.switch--groups .switch__option');
    this.activities = page.locator('.home__games .game-card');
    this.activityGroupTitle = page.locator('.home__games .game-group__title');
    this.headings = page.locator('.switch--headings .switch__option');
    this.lessonCard = page.locator('.lesson-card');
    this.lessonHear = this.lessonCard.locator('.lesson-card__hear');
    this.lessonGreeting = this.lessonCard.locator('.lesson-card__hello');
    this.lessonTitle = this.lessonCard.locator('.lesson-card__title');
    this.lesson = this.lessonCard.locator('.lesson-card__start');
    this.lessonDots = this.lessonCard.locator('.lesson-card__dots');
    this.lessonPibbo = this.lessonCard.locator('.lesson-card__pibbo');
    this.me = page.locator('.home__me');
    this.childPill = this.me.locator('.pill--child');
    this.childInitial = this.childPill.locator('.pill__initial');
    this.starPill = this.me.locator('.pill--stars');
  }

  /** Each step dot's state, in order: done, now or later (L2-043 #3). */
  async dotStates(): Promise<string[]> {
    return this.lessonDots
      .locator('.dot')
      .evaluateAll((dots) =>
        dots.map((d) =>
          d.classList.contains('dot--done')
            ? 'done'
            : d.classList.contains('dot--now')
              ? 'now'
              : 'later',
        ),
      );
  }

  /** The three stars under an activity picture's name (L2-042 #2). */
  stars(name: string): Locator {
    return this.activity(name).locator('.game-card__stars');
  }

  /** The lit stars of an activity picture. */
  litStars(name: string): Locator {
    return this.stars(name).locator('.star--on');
  }

  /** Keeps `value` as the stars before Pibbo opens, on every load of the page. */
  async keepStars(value: unknown): Promise<void> {
    await this.page.addInitScript(
      (kept) => localStorage.setItem('pibbo:stars', kept),
      JSON.stringify(value),
    );
  }

  /** The stars kept on the device, as stored. */
  async storedStars(): Promise<unknown> {
    return this.page.evaluate(() => JSON.parse(localStorage.getItem('pibbo:stars') ?? 'null'));
  }

  async reload(): Promise<void> {
    await this.page.reload();
    await expect(this.root).toBeVisible();
  }

  group(name: GroupName): Locator {
    return this.groups.filter({ hasText: name });
  }

  heading(name: string): Locator {
    return this.headings.filter({ hasText: name });
  }

  /** Touches the heading that holds the game `name`, unless it is pressed (L2-043 #5). */
  async showActivity(name: string): Promise<void> {
    const heading = this.heading(HEADING_OF[name] ?? name);
    if ((await heading.getAttribute('aria-pressed')) !== 'true') await this.touch(heading);
    await expect(heading).toHaveAttribute('aria-pressed', 'true');
    await expect(this.activity(name)).toBeVisible();
  }

  activity(name: string): Locator {
    return this.activities.filter({ hasText: name });
  }

  /** The no-network symbol on an activity picture, drawn offline when it cannot open (L2-033). */
  offlineSymbol(name: string): Locator {
    return this.activity(name).locator('.game-card__offline');
  }

  async open(path = '/'): Promise<void> {
    await this.page.goto(path);
    await expect(this.root).toBeVisible();
  }

  /** The colours Home is drawn in: the page, its text and the wordmark's seed. */
  async colours(): Promise<{ paper: string; ink: string; seed: string }> {
    const body = this.page.locator('body');
    const [paper, ink] = await body.evaluate((el) => {
      const style = getComputedStyle(el);
      return [style.backgroundColor, style.color];
    });
    const seed = await this.wordmark
      .locator('.wordmark__seed')
      .evaluate((el) => getComputedStyle(el).backgroundColor);
    return { paper: paper!, ink: ink!, seed };
  }

  /** The colours of the group switch: its tray and each option, in order. */
  async switchSurfaces(): Promise<{ tray: string; options: string[] }> {
    const background = (el: Element) => getComputedStyle(el).backgroundColor;
    return {
      tray: await this.page.locator('.switch--groups').evaluate(background),
      options: await this.groups.evaluateAll((all) =>
        all.map((el) => getComputedStyle(el).backgroundColor),
      ),
    };
  }

  /** Opens Home and returns the response headers of the page itself. */
  async openWithHeaders(): Promise<Record<string, string>> {
    const response = await this.page.goto('/');
    await expect(this.root).toBeVisible();
    return response?.headers() ?? {};
  }

  /** Touches (phone) or clicks (desktop) a target, the way a child or grown-up would. */
  async touch(target: Locator): Promise<void> {
    const hasTouch = await this.page.evaluate(() => matchMedia('(pointer: coarse)').matches);
    if (hasTouch) await target.tap();
    else await target.click();
  }

  /** Moves focus to a target with Tab and activates it with Enter. */
  async activateWithKeyboard(target: Locator): Promise<void> {
    for (let i = 0; i < 20; i++) {
      await this.page.keyboard.press('Tab');
      if (await target.evaluate((el) => el === document.activeElement)) {
        await this.page.keyboard.press('Enter');
        return;
      }
    }
    throw new Error('target not reachable with Tab');
  }

  /**
   * Rests a palm-sized contact on the left edge, then taps `target` with another finger,
   * through Chromium's touch input. The palm lifts only after the tap.
   */
  async tapWithPalmResting(target: Locator): Promise<void> {
    const box = await target.boundingBox();
    if (!box) throw new Error('target not shown');
    const viewport = this.page.viewportSize() ?? { width: 400, height: 800 };
    const palm = { x: 6, y: viewport.height - 60, radiusX: 80, radiusY: 80, id: 1 };
    const finger = {
      x: box.x + box.width / 2,
      y: box.y + box.height / 2,
      radiusX: 4,
      radiusY: 4,
      id: 2,
    };
    await this.dispatchTouches([
      ['touchStart', [palm]],
      ['touchStart', [palm, finger]],
      ['touchEnd', [palm]],
      ['touchEnd', []],
    ]);
  }

  /** Holds one finger on `target` for `ms` on the page's clock, then lifts it. */
  async longPress(target: Locator, ms: number): Promise<void> {
    const box = await target.boundingBox();
    if (!box) throw new Error('target not shown');
    const point = { x: box.x + box.width / 2, y: box.y + box.height / 2, id: 1 };
    const cdp = await this.page.context().newCDPSession(this.page);
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [point] });
    await this.page.clock.runFor(ms);
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await cdp.detach();
  }

  /** Touches an activity picture, and Read straight after it in the same moment. */
  async touchActivityThenReadAtOnce(name: string): Promise<void> {
    const read = this.group('Read');
    const activity = this.activity(name);
    const [a, r] = [await activity.boundingBox(), await read.boundingBox()];
    if (!a || !r) throw new Error('target not shown');
    const at = (b: Box, id: number) => ({ x: b.x + b.width / 2, y: b.y + b.height / 2, id });
    await this.dispatchTouches([
      ['touchStart', [at(a, 1)]],
      ['touchEnd', []],
      ['touchStart', [at(r, 2)]],
      ['touchEnd', []],
    ]);
  }

  /** The bounding boxes of every target on screen. */
  async targetBoxes(): Promise<Box[]> {
    const boxes: Box[] = [];
    for (const t of await this.page
      .locator('.switch__option, .game-card, .lesson-card__hear, .lesson-card__start, .check-card')
      .all()) {
      const b = await t.boundingBox();
      if (b) boxes.push(b);
    }
    return boxes;
  }

  /** Whether the page can scroll in either direction. */
  async scrolls(): Promise<boolean> {
    return this.page.evaluate(() => {
      const el = document.scrollingElement ?? document.documentElement;
      return el.scrollHeight > el.clientHeight || el.scrollWidth > el.clientWidth;
    });
  }

  /** The font family the wordmark renders with, once fonts have loaded. */
  async wordmarkFontLoaded(): Promise<boolean> {
    return this.page.evaluate(async () => {
      await document.fonts.ready;
      return document.fonts.check('700 40px Fredoka');
    });
  }

  private async dispatchTouches(steps: [string, object[]][]): Promise<void> {
    const cdp = await this.page.context().newCDPSession(this.page);
    for (const [type, touchPoints] of steps) {
      await cdp.send('Input.dispatchTouchEvent', { type, touchPoints } as never);
    }
    await cdp.detach();
  }
}
