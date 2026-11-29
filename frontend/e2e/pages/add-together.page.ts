import { expect, type Locator, type Page } from '@playwright/test';
import { HomePage } from './home.page';

export type Player = 'Star' | 'Moon';

/** Add together (docs/mocks/pages/add-together). Owns every selector for it. */
export class AddTogetherPage {
  readonly root: Locator;
  readonly instruction: Locator;
  readonly progress: Locator;
  readonly players: Locator;
  readonly sum: Locator;
  readonly answer: Locator;
  readonly choices: Locator;
  readonly message: Locator;
  readonly action: Locator;

  constructor(private readonly page: Page) {
    this.root = page.locator('.shell--count');
    this.instruction = page.locator('.bubble__text');
    this.progress = page.locator('.progress');
    this.players = page.locator('.players .player');
    this.sum = page.locator('.sum');
    this.answer = page.locator('.sum__answer');
    this.choices = page.locator('.sum-row .choices .numeral');
    this.message = page.locator('.answer-bar__message');
    this.action = page.locator('.answer-bar .chunky');
  }

  player(who: Player): Locator {
    return this.page.locator(`.players .player--${who.toLowerCase()}`);
  }

  symbol(who: Player): Locator {
    return this.player(who).locator('.turn');
  }

  ducks(who: Player): Locator {
    return this.player(who).locator('.player__ducks .picture');
  }

  /** A player's own + and −, on their side of the sum (ADR 0042). */
  controls(who: Player): Locator {
    return this.page.locator(`.sum-row .turn-controls--${who.toLowerCase()}`);
  }

  /** Every + and − of both players. */
  get allControls(): Locator {
    return this.page.locator('.sum-row .turn-controls .round-btn');
  }

  /** + for a player, named by their symbol or, for the star, by the child's name (L2-041). */
  add(who: Player | string): Locator {
    return this.page.getByRole('button', { name: `${who} adds one` });
  }

  takeAway(who: Player | string): Locator {
    return this.page.getByRole('button', { name: `${who} takes one away` });
  }

  /** The line on a player's panel: its symbol, the child's name if any, and "adds n". */
  line(who: Player): Locator {
    return this.player(who).locator('.player__name');
  }

  /** The child's name on the star's panel (L2-041 #4). */
  name(who: Player): Locator {
    return this.player(who).locator('.player__who');
  }

  choice(n: number): Locator {
    return this.choices.filter({ hasText: new RegExp(`^\\s*${n}\\s*$`) });
  }

  /** Opens Add together the way a child does: Count, then Add together on Home. */
  async openFromHome(): Promise<void> {
    const home = new HomePage(this.page);
    await home.open();
    await home.touch(home.group('Count'));
    await home.showActivity('Add together');
    await home.touch(home.activity('Add together'));
    await expect(this.root).toBeVisible();
  }

  /** Touches (phone) or clicks (desktop) a target. */
  async touch(target: Locator): Promise<void> {
    const hasTouch = await this.page.evaluate(() => matchMedia('(pointer: coarse)').matches);
    if (hasTouch) await target.tap();
    else await target.click();
  }

  /** The player adds `n` more ducks with their own +, one touch each (ADR 0042). */
  async addDucks(who: Player, n: number, named: string = who): Promise<void> {
    const before = await this.ducks(who).count();
    for (let i = 1; i <= n; i++) {
      await this.touch(this.add(named));
      await expect(this.ducks(who)).toHaveCount(before + i);
    }
  }

  /** Both players add their ducks, then Done asks for the total. */
  async addBoth(star: number, moon: number, starName = 'Star'): Promise<void> {
    await this.addDucks('Star', star, starName);
    await this.addDucks('Moon', moon);
    await this.touch(this.action);
  }

  async scrolls(): Promise<boolean> {
    return this.page.evaluate(() => {
      const el = document.scrollingElement ?? document.documentElement;
      return el.scrollHeight > el.clientHeight || el.scrollWidth > el.clientWidth;
    });
  }
}
