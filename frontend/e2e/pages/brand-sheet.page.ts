import { expect, type Locator, type Page } from '@playwright/test';
import { GrownUpPage } from './grown-up.page';

/** The brand sheet behind the gate (docs/mocks/pages/brand, L2-044). */
export class BrandSheetPage {
  readonly grownUp: GrownUpPage;
  /** See the brand sheet, in the grown-up area's About Pibbo. */
  readonly open: Locator;
  readonly sheet: Locator;
  readonly back: Locator;
  readonly kicker: Locator;
  readonly heroPibbo: Locator;
  readonly heroWordmark: Locator;
  readonly tagline: Locator;
  readonly lockupCaptions: Locator;
  readonly iconCaptions: Locator;
  readonly moods: Locator;
  readonly moodNames: Locator;
  readonly moodUses: Locator;
  readonly swatchNames: Locator;
  readonly swatchHexes: Locator;
  readonly typeNotes: Locator;
  /** Edit tagline and the field it opens (L2-044 #5). */
  readonly edit: Locator;
  readonly taglineInput: Locator;
  readonly taglineRule: Locator;
  readonly saveTagline: Locator;
  readonly cancel: Locator;
  readonly status: Locator;

  constructor(private readonly page: Page) {
    this.grownUp = new GrownUpPage(page);
    this.open = page.locator('.grown-up__brand');
    this.sheet = page.locator('main.brand');
    this.back = page.locator('.brand__top .chunky');
    this.kicker = page.locator('.brand__kicker');
    this.heroPibbo = page.locator('.brand__lockup .pibbo');
    this.heroWordmark = page.locator('.brand__lockup h1 .wordmark');
    this.tagline = page.locator('.brand__tagline');
    this.lockupCaptions = page.locator('.brand__grid .brand__caption');
    this.iconCaptions = page.locator('.brand__icons .brand__caption');
    this.moods = page.locator('.moods .moods__card');
    this.moodNames = page.locator('.moods .moods__name');
    this.moodUses = page.locator('.moods .moods__use');
    this.swatchNames = page.locator('.swatches__name');
    this.swatchHexes = page.locator('.swatches__hex');
    this.typeNotes = page.locator('.type-card__note');
    this.edit = page.locator('.brand__edit');
    this.taglineInput = page.locator('.tagline-field__input');
    this.taglineRule = page.locator('.tagline-field__rule');
    this.saveTagline = page.locator('.tagline-field__save');
    this.cancel = page.locator('.tagline-field__cancel');
    this.status = page.locator('.brand__status');
  }

  mood(name: string): Locator {
    return this.moods.filter({ has: this.page.locator('.moods__name', { hasText: name }) });
  }

  /** Passes the gate and opens the sheet from the area, as a grown-up does. */
  async openFromArea(): Promise<void> {
    await this.grownUp.openArea();
    await this.grownUp.touch(this.open);
    await expect(this.sheet).toBeVisible();
  }

  /** Passes the gate in front of whatever grown-up screen is shown. */
  async passGate(): Promise<void> {
    await expect(this.grownUp.gate).toBeVisible();
    for (const n of await this.grownUp.asked()) await this.grownUp.touch(this.grownUp.key(n));
  }

  async typeTagline(text: string): Promise<void> {
    await this.taglineInput.fill('');
    await this.taglineInput.pressSequentially(text);
  }

  /** What is kept on the device as the tagline, as stored. */
  async keptTagline(): Promise<string | null> {
    return this.page.evaluate(() => localStorage.getItem('pibbo:tagline'));
  }
}
