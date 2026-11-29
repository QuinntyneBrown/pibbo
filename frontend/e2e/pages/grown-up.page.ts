import { expect, type Locator, type Page } from '@playwright/test';
import { HomePage } from './home.page';

/** The grown-up entry, gate and area (docs/mocks/dialogs/grown-up-gate, pages/grown-up). */
export class GrownUpPage {
  readonly entry: Locator;
  readonly gate: Locator;
  readonly gateTask: Locator;
  readonly gateKeys: Locator;
  readonly gateDots: Locator;
  readonly gateClose: Locator;
  readonly area: Locator;
  readonly back: Locator;
  readonly volume: Locator;
  readonly clear: Locator;
  readonly status: Locator;
  readonly confirm: Locator;
  readonly keep: Locator;
  readonly confirmClear: Locator;
  /** The child's name section (L2-041): its field, rule, Save name, Clear name and status. */
  readonly nameInput: Locator;
  readonly nameRule: Locator;
  readonly saveName: Locator;
  readonly clearName: Locator;
  readonly nameStatus: Locator;

  constructor(private readonly page: Page) {
    this.entry = page.locator('.home__top .grown-up-entry');
    this.gate = page.locator('.grown-up--gate .gate');
    this.gateTask = page.locator('.gate__task');
    this.gateKeys = page.locator('.gate__keys .gate__key');
    this.gateDots = page.locator('.gate__dots .gate__dot--done');
    this.gateClose = page.locator('.gate .gate__close');
    this.area = page.locator('.grown-up:not(.grown-up--gate)');
    this.back = page.locator('.grown-up__top .chunky');
    this.volume = page.locator('.switch--volume .switch__option');
    const progress = page.locator('.grown-up__section[aria-labelledby="progress-title"]');
    this.clear = progress.locator('.chunky--ink');
    this.status = progress.locator('.grown-up__status');
    this.confirm = page.locator('.confirm');
    this.keep = page.locator('.confirm__actions .chunky--white');
    this.confirmClear = page.locator('.confirm__actions .chunky--ink');
    const name = page.locator('.grown-up__section[aria-labelledby="name-title"]');
    this.nameInput = name.locator('.name-field__input');
    this.nameRule = name.locator('.name-field__rule');
    this.saveName = name.locator('.name-field__save');
    this.clearName = name.locator('.name-field__clear');
    this.nameStatus = name.locator('.grown-up__status');
  }

  /** Touches (phone) or clicks (desktop) a target. */
  async touch(target: Locator): Promise<void> {
    const hasTouch = await this.page.evaluate(() => matchMedia('(pointer: coarse)').matches);
    if (hasTouch) await target.tap();
    else await target.click();
  }

  key(n: number): Locator {
    return this.gateKeys.filter({ hasText: new RegExp(`^\\s*${n}\\s*$`) });
  }

  /** The numbers the gate asks for, read from its words. */
  async asked(): Promise<number[]> {
    const words = ['one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine'];
    const text = (await this.gateTask.textContent()) ?? '';
    return [...text.matchAll(/[a-z]+/g)].map((m) => words.indexOf(m[0]) + 1).filter((n) => n > 0);
  }

  async openGate(): Promise<void> {
    const home = new HomePage(this.page);
    await home.open();
    await this.touch(this.entry);
    await expect(this.gate).toBeVisible();
  }

  /** Passes the gate the way a reading grown-up does. */
  async openArea(): Promise<void> {
    await this.openGate();
    for (const n of await this.asked()) await this.touch(this.key(n));
    await expect(this.area).toBeVisible();
  }

  /** Types a name the way a grown-up does, over what the field holds. */
  async typeName(name: string): Promise<void> {
    await this.nameInput.fill('');
    await this.nameInput.pressSequentially(name);
  }

  /** What is kept on the device as the child's name, as stored. */
  async keptName(): Promise<string | null> {
    return this.page.evaluate(() => localStorage.getItem('pibbo:name'));
  }
}
