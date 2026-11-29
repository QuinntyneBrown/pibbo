// Traces to: L2-044, L2-037
import { test, expect } from '../fixtures/test';
import { BrandSheetPage } from '../pages/brand-sheet.page';
import { HomePage } from '../pages/home.page';

const USUAL = 'Little steps in reading and counting.';

test.describe('The brand sheet behind the gate', () => {
  test('@critical Given the grown-up area, when See the brand sheet is touched, then the sheet opens without the gate again, and Back to grown-ups returns to the area', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.grownUp.openArea();
    await expect(brand.open).toHaveText('See the brand sheet');

    await brand.grownUp.touch(brand.open);

    await expect(page).toHaveURL(/\/grown-up\/brand$/);
    await expect(brand.sheet).toBeVisible();
    await expect(brand.grownUp.gate).toHaveCount(0);
    await expect(brand.back).toHaveText('Back to grown-ups');

    await brand.grownUp.touch(brand.back);

    await expect(page).toHaveURL(/\/grown-up$/);
    await expect(brand.grownUp.area).toBeVisible();
    await expect(brand.grownUp.gate).toHaveCount(0);
  });

  test('Given the brand sheet, when it is opened by typing its address, then the gate is shown first, and passing it shows the sheet', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await page.goto('/grown-up/brand');

    await expect(brand.grownUp.gate).toBeVisible();
    await expect(brand.sheet).toHaveCount(0);

    await brand.passGate();
    await expect(brand.sheet).toBeVisible();
  });

  test('Given the brand sheet typed, when the gate is closed, then Home is shown', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await page.goto('/grown-up/brand');
    await brand.grownUp.touch(brand.grownUp.gateClose);

    await expect(page).toHaveURL(/\/$/);
    await expect(brand.sheet).toHaveCount(0);
  });

  test('Given Home, when it is shown, then nothing on it leads to the brand sheet', async ({
    page,
  }) => {
    await new HomePage(page).open();

    await expect(page.locator('a[href*="brand"]')).toHaveCount(0);
    await expect(page.getByText(/brand/i)).toHaveCount(0);
  });

  test('Given the brand sheet, when it is shown, then it draws the mock’s sections in order: the lockup, the lockups, the icon tiles, the moods, the colours and the typefaces', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();

    await expect(brand.kicker).toHaveText('Pibbo · brand basics');
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expect(brand.heroWordmark).toHaveAccessibleName('Pibbo');
    await expect(brand.heroPibbo).toHaveAccessibleName('Pibbo');
    await expect(brand.tagline).toHaveText(USUAL);
    await expect(page.getByRole('heading', { level: 2 })).toHaveText([
      'Lockups',
      'Pibbo guides every game',
      'Colour does a job',
      'Two typefaces',
    ]);
    await expect(brand.lockupCaptions).toHaveText([
      'Horizontal · on sun',
      'Stacked · on ink',
      'Wordmark alone · on berry',
    ]);
    await expect(brand.iconCaptions).toHaveText(['App icon', 'Home screen', 'Small']);
    const icons = page.locator('.brand__icons .app-icon');
    const sizes = await icons.evaluateAll((all) =>
      all.map((el) => Math.round(el.getBoundingClientRect().width)),
    );
    expect(sizes).toEqual([144, 80, 40]);
    const pibbos = await page
      .locator('.brand__icons .pibbo')
      .evaluateAll((all) => all.map((el) => Math.round(el.getBoundingClientRect().width)));
    expect(pibbos).toEqual([112, 64, 32]);
    await expect(brand.moodNames).toHaveText(['Hello', 'Hmm', 'Oh!', 'Yay']);
    await expect(brand.moodUses).toHaveText([
      'Asks the question and waits, patiently.',
      'Offers a hint after a pause.',
      'A near miss. “Let’s try that one again.”',
      'A right answer, a finished game.',
    ]);
    await expect(brand.swatchNames).toHaveText(['Sun', 'Berry', 'Sky', 'Leaf', 'Ink', 'Paper']);
    await expect(brand.swatchHexes).toHaveText([
      '#f4a6e6',
      '#d43cbc',
      '#6d2ee6',
      '#3a4fe0',
      '#210b4a',
      '#FFF7E8',
    ]);
    await expect(brand.typeNotes).toHaveText([
      'Fredoka · buttons, titles, Pibbo’s voice',
      'Andika · single-storey a and g, as children learn to write them',
    ]);
    await expect(page.locator('a[href]:not([href^="#"])')).toHaveCount(0);
  });

  for (const [width, height] of [
    [360, 800],
    [1280, 800],
  ]) {
    test(`Given the brand sheet at ${width} x ${height}, when it is shown, then nothing scrolls sideways`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });
      const brand = new BrandSheetPage(page);
      await brand.openFromArea();

      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
      );
      expect(overflow).toBe(0);
    });
  }
});
