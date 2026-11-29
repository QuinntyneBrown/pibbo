import { expect, type Locator, type Page } from '@playwright/test';
import { HomePage } from './home.page';

/** The check game (docs/mocks/pages/progress-check). Owns every selector for it. */
export class CheckGamePage {
  readonly root: Locator;
  readonly instruction: Locator;
  readonly replay: Locator;
  readonly leave: Locator;
  readonly progress: Locator;
  readonly show: Locator;
  readonly shownPictures: Locator;
  readonly choices: Locator;
  readonly rightChoice: Locator;
  readonly message: Locator;
  readonly action: Locator;
  readonly mascot: Locator;
  readonly results: Locator;
  readonly resultsTitle: Locator;
  readonly earnedLists: Locator;
  readonly earned: Locator;
  readonly home: Locator;
  readonly next: Locator;
  readonly nextGame: Locator;
  readonly tryIt: Locator;

  constructor(private readonly page: Page) {
    this.root = page.locator('.shell');
    this.instruction = page.locator('.bubble__text');
    this.replay = page.locator('.hear');
    this.leave = page.locator('.shell__top .chunky--icon');
    this.progress = page.getByRole('progressbar');
    this.show = page.locator('.stage--question .show');
    this.shownPictures = page.locator('.stage--question .show .picture');
    this.choices = page.locator('.stage--question .pick__option');
    this.rightChoice = page.locator('.pick__option--right');
    this.message = page.locator('.answer-bar__message');
    this.action = page.locator('.answer-bar .chunky');
    this.mascot = page.locator('.shell__ask .pibbo');
    this.results = page.locator('.results');
    this.resultsTitle = page.locator('.results__title');
    this.earnedLists = page.locator('.results__lists section');
    this.earned = page.locator('.skills__picture');
    this.home = page.locator('.results__actions .results__home');
    this.next = page.locator('.results__next');
    this.nextGame = page.locator('.results__game');
    this.tryIt = page.locator('.results__actions .results__try');
  }

  /** The check game's picture on Home. */
  card(): Locator {
    return this.page.locator('.home .check-card');
  }

  /** The choice with this accessible name. */
  choice(name: string): Locator {
    return this.page.locator('.stage--question .pick').getByRole('button', { name, exact: true });
  }

  /**
   * Puts `value` in on-device storage, as an earlier visit would have, with Home shown. The
   * game reads it each time it opens, so a game already open is left, not reloaded: a reload
   * cancels fetches still on their way, which the network guard reports.
   */
  async openWithStored(key: string, value: string): Promise<void> {
    const home = new HomePage(this.page);
    if (this.page.url() === 'about:blank') await home.open();
    else if (await this.root.isVisible()) await this.touch(this.leave);
    await expect(this.card()).toBeVisible();
    await this.page.evaluate(([k, v]) => localStorage.setItem(`pibbo:${k}`, v), [
      key,
      value,
    ] as const);
  }

  /** Home, with `activities` practised on an earlier visit, then the check game. */
  async openPractised(activities: readonly string[]): Promise<void> {
    await this.openWithStored('practised', JSON.stringify({ version: 1, activities }));
    await this.touch(this.card());
    await expect(this.root).toBeVisible();
  }

  /** What on-device storage holds under Pibbo's `key`, parsed. */
  async stored(key: string): Promise<unknown> {
    return this.page.evaluate((k) => JSON.parse(localStorage.getItem(`pibbo:${k}`) ?? 'null'), key);
  }

  /** The names of everything kept on the device. */
  async storedKeys(): Promise<string[]> {
    return this.page.evaluate(() => Object.keys(localStorage).sort());
  }

  /** From the next load, every read and write of on-device storage throws. */
  async refuseStorage(): Promise<void> {
    await this.page.addInitScript(() => {
      const refuse = () => {
        throw new DOMException('off', 'SecurityError');
      };
      Storage.prototype.getItem = refuse;
      Storage.prototype.setItem = refuse;
    });
  }

  /** Opens the check game the way a child does: its picture on Home. */
  async openFromHome(): Promise<void> {
    const home = new HomePage(this.page);
    await home.open();
    await home.touch(this.card());
    await expect(this.root).toBeVisible();
  }

  /** Touches (phone) or clicks (desktop) a target. */
  async touch(target: Locator): Promise<void> {
    await new HomePage(this.page).touch(target);
  }

  async choiceNames(): Promise<string[]> {
    const names: string[] = [];
    for (const c of await this.choices.all()) {
      names.push((await c.getAttribute('aria-label')) ?? '');
    }
    return names;
  }

  /** The large text shown with the question, if any. */
  async shownText(): Promise<string> {
    const text = this.page.locator('.stage--question .show__text');
    return (await text.count()) ? (await text.textContent())!.trim() : '';
  }

  /**
   * The names of the right choice and of a wrong one, worked out from what is shown, as a
   * child would. A question is answered once (ADR 0039), so a test that earns it must know the
   * answer: this covers every question but Letter sounds and Build a sentence.
   */
  async solve(): Promise<{ right: string; wrong: string }> {
    await expect(this.choices).toHaveCount(3);
    const asked = (await this.instruction.textContent())!.trim();
    const names = await this.choiceNames();
    const shown = await this.shownText();
    const numbers = shown.split(', ').map(Number);
    let right: string | undefined;
    if (asked.startsWith('How many')) right = String(await this.shownPictures.count());
    else if (asked.startsWith('Which number is bigger'))
      right = String(Math.max(...names.map(Number)));
    else if (/^Which word (goes with the picture|says this)/.test(asked))
      right = (await this.show.getAttribute('aria-label'))!;
    else if (asked.startsWith('Which picture goes with this word')) right = shown;
    else if (asked.startsWith('Which small letter')) right = shown.toLowerCase();
    else if (asked.startsWith('Find the word')) right = /“(\w+)”/.exec(asked)![1]!;
    else if (asked.startsWith('Which one rhymes')) {
      const target = /“(\w+)”/.exec(asked)![1]!;
      right = names.find((name) => name.endsWith(target.slice(-2)))!;
    } else if (numbers.length === 3 && numbers.every(Number.isInteger)) {
      // Numbers in order, counted on, counted down or skipped: the next goes on the same way.
      right = String(numbers[2]! + (numbers[2]! - numbers[1]!));
    }
    expect(names, asked).toContain(right);
    return { right: right!, wrong: names.find((name) => name !== right)! };
  }

  /** Chooses the choice with this name and touches Check. */
  async answer(name: string): Promise<void> {
    await this.touch(this.choice(name));
    await this.touch(this.action);
  }

  /**
   * Plays every question to the end. `earn` answers right; `miss` answers wrong, which moves
   * on (ADR 0039). `how` says which, from the question's instruction. Returns each instruction
   * asked.
   */
  async play(how: (asked: string) => 'earn' | 'miss' = () => 'earn'): Promise<string[]> {
    const asked: string[] = [];
    const rounds = Number(await this.progress.getAttribute('aria-valuemax'));
    for (let round = 0; round < rounds; round++) {
      await expect(this.progress).toHaveAttribute('aria-valuenow', String(round));
      await expect(this.action).toHaveText('Check');
      const instruction = (await this.instruction.textContent())!.trim();
      asked.push(instruction);
      const { right, wrong } = await this.solve();
      await this.answer(how(instruction) === 'miss' ? wrong : right);
      await expect(this.action).toHaveText('Next');
      await this.touch(this.action);
    }
    await expect(this.results).toBeVisible();
    return asked;
  }

  /** Answers the question shown right, then touches Next. */
  async answerRightAndGoOn(): Promise<void> {
    await expect(this.action).toHaveText('Check');
    await this.answer((await this.solve()).right);
    await expect(this.action).toHaveText('Next');
    await this.touch(this.action);
  }

  /** The names on the earned pictures, in the order they are shown. */
  /** The three stars under an earned picture (L2-042 #5). */
  earnedStars(name: string): Locator {
    return this.earned.filter({ hasText: name }).locator('.skills__stars');
  }

  async earnedNames(): Promise<string[]> {
    return this.page.locator('.skills__title').allInnerTexts();
  }

  /** The subjects the earned pictures are grouped under, as shown. */
  async subjects(): Promise<string[]> {
    return this.page.locator('.results__subject').allInnerTexts();
  }

  /** Everything the results show, as text. */
  async resultsText(): Promise<string> {
    return (await this.results.innerText()).replace(/\s+/g, ' ');
  }

  async scrolls(): Promise<boolean> {
    return new HomePage(this.page).scrolls();
  }

  /** Whether what is shown stays between the instruction and the choices, never over either. */
  async shownFits(): Promise<boolean> {
    if ((await this.show.count()) === 0) return true;
    const ask = (await this.page.locator('.shell__ask').boundingBox())!;
    const pick = (await this.page.locator('.stage--question .pick').boundingBox())!;
    const parts = await this.page.locator('.show .picture, .show__text').all();
    for (const part of parts) {
      const box = (await part.boundingBox())!;
      const belowAsk = box.y >= ask.y + ask.height - 0.5;
      const above = box.y + box.height <= pick.y + 0.5;
      const beside = box.x + box.width <= pick.x + 0.5;
      if (!belowAsk || !(above || beside)) return false;
    }
    return true;
  }

  /** Whether any choice reaches under the answer bar, where it could not be touched. */
  async hiddenUnderAnswerBar(): Promise<boolean> {
    const bar = (await this.page.locator('.answer-bar').boundingBox())!;
    for (const choice of await this.choices.all()) {
      const box = (await choice.boundingBox())!;
      if (box.y + box.height > bar.y + 0.5) return true;
    }
    return false;
  }
}
