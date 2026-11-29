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

test.describe('The hero’s mood', () => {
  test('Given the brand sheet, when it is shown, then Hello is pressed with a tick and the others are not', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();

    await expect(page.getByRole('group', { name: 'Pibbo guides every game' })).toBeVisible();
    await expect(brand.moods).toHaveCount(4);
    await expect(brand.mood('Hello')).toHaveAttribute('aria-pressed', 'true');
    await expect(brand.mood('Hello').locator('.icon')).toHaveCount(1);
    for (const name of ['Hmm', 'Oh!', 'Yay']) {
      await expect(brand.mood(name)).toHaveAttribute('aria-pressed', 'false');
      await expect(brand.mood(name).locator('.icon')).toHaveCount(0);
    }
  });

  for (const [name, mark] of [
    ['Hmm', 'circle.pibbo__ink[cx="47.5"]'],
    ['Oh!', 'ellipse.pibbo__beak-deep'],
    ['Yay', 'path.pibbo__line'],
  ] as const) {
    test(`Given the brand sheet, when ${name} is touched, then the hero shows that face, is named for it, and only ${name} is pressed`, async ({
      page,
      spoken,
    }) => {
      const brand = new BrandSheetPage(page);
      await brand.openFromArea();

      await brand.grownUp.touch(brand.mood(name));

      await expect(brand.heroPibbo).toHaveAccessibleName(`Pibbo, ${name}`);
      await expect(brand.heroPibbo.locator(mark).first()).toBeAttached();
      await expect(brand.mood(name)).toHaveAttribute('aria-pressed', 'true');
      await expect(brand.mood('Hello')).toHaveAttribute('aria-pressed', 'false');
      expect(await spoken.recordings()).toEqual([]);
      expect(await page.evaluate(() => Object.keys(localStorage))).not.toContain('pibbo:mood');
    });
  }

  test('Given Yay chosen, when the sheet is left and opened again, then the hero is back to Hello', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await brand.grownUp.touch(brand.mood('Yay'));

    await brand.grownUp.touch(brand.back);
    await brand.grownUp.touch(brand.open);

    await expect(brand.heroPibbo).toHaveAccessibleName('Pibbo');
    await expect(brand.mood('Hello')).toHaveAttribute('aria-pressed', 'true');
  });
});

test.describe('The tagline', () => {
  const MINE = 'Counting and sounds, one step at a time.';

  test('Given the brand sheet, when Edit tagline is touched, then the field labelled Tagline opens in its place with focus, holding the tagline, with its rule, Save tagline and Cancel', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await expect(brand.edit).toHaveText('Edit tagline');

    await brand.grownUp.touch(brand.edit);

    const field = page.getByRole('textbox', { name: 'Tagline' });
    await expect(field).toBeFocused();
    await expect(field).toHaveValue(USUAL);
    await expect(brand.taglineInput).toHaveAccessibleDescription(
      'Up to 60 letters, numbers and punctuation. Leave it empty for the usual line.',
    );
    await expect(brand.saveTagline).toHaveText('Save tagline');
    await expect(brand.cancel).toHaveText('Cancel');
    await expect(brand.edit).toHaveCount(0);
    await expect(page.locator('[role="dialog"], dialog')).toHaveCount(0);
  });

  test('Given the field, when a tagline is saved, then it is kept on the device only, shown as text under the wordmark, "Tagline saved." is said, and it is there when the sheet opens again', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await brand.grownUp.touch(brand.edit);

    await brand.typeTagline(`  ${MINE.replace(', ', ',   ')} `);
    await brand.grownUp.touch(brand.saveTagline);

    await expect(brand.tagline).toHaveText(MINE);
    await expect(brand.status).toHaveText('Tagline saved.');
    await expect(brand.taglineInput).toHaveCount(0);
    await expect(brand.edit).toBeFocused();
    expect(await brand.keptTagline()).toBe(JSON.stringify(MINE));

    await page.reload();
    await brand.passGate();
    await expect(brand.tagline).toHaveText(MINE);
  });

  test('Given the field, when Enter is pressed, then the tagline is saved as with Save tagline', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await brand.grownUp.touch(brand.edit);

    await brand.typeTagline(MINE);
    await brand.taglineInput.press('Enter');

    await expect(brand.tagline).toHaveText(MINE);
    expect(await brand.keptTagline()).toBe(JSON.stringify(MINE));
  });

  test('Given the field, when a tagline with a picture is saved, then nothing changes on the device, the tagline shown stays, and the field is marked invalid with the rule in words; typing again takes the mark away', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await brand.grownUp.touch(brand.edit);

    await brand.typeTagline('Count with me! 🎉');
    await brand.grownUp.touch(brand.saveTagline);

    await expect(brand.taglineInput).toHaveAttribute('aria-invalid', 'true');
    await expect(brand.taglineRule).toHaveText(
      'Use letters, numbers and punctuation only, up to 60.',
    );
    await expect(brand.taglineRule.locator('.icon')).toHaveCount(1);
    await expect(brand.tagline).toHaveText(USUAL);
    await expect(brand.status).toHaveText('');
    expect(await brand.keptTagline()).toBeNull();

    await brand.taglineInput.press('End');
    await brand.taglineInput.press('Backspace');
    await expect(brand.taglineInput).not.toHaveAttribute('aria-invalid', 'true');
  });

  test('Given a kept tagline, when an empty field is saved, then the usual tagline is back and nothing is kept', async ({
    page,
  }) => {
    await page.addInitScript(
      (line) => localStorage.setItem('pibbo:tagline', JSON.stringify(line)),
      MINE,
    );
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();
    await expect(brand.tagline).toHaveText(MINE);
    await brand.grownUp.touch(brand.edit);
    await expect(brand.taglineInput).toHaveValue(MINE);

    await brand.taglineInput.fill('');
    await brand.grownUp.touch(brand.saveTagline);

    await expect(brand.tagline).toHaveText(USUAL);
    await expect(brand.status).toHaveText('Tagline saved.');
    expect(await page.evaluate(() => localStorage.getItem('pibbo:tagline'))).toBeNull();
  });

  test('Given the field, when Cancel is touched or Escape pressed, then it closes unchanged and focus is back on Edit tagline', async ({
    page,
  }) => {
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();

    await brand.grownUp.touch(brand.edit);
    await brand.typeTagline(MINE);
    await brand.grownUp.touch(brand.cancel);
    await expect(brand.taglineInput).toHaveCount(0);
    await expect(brand.edit).toBeFocused();
    await expect(brand.tagline).toHaveText(USUAL);

    await brand.grownUp.touch(brand.edit);
    await brand.typeTagline(MINE);
    await brand.taglineInput.press('Escape');
    await expect(brand.taglineInput).toHaveCount(0);
    await expect(brand.edit).toBeFocused();
    await expect(brand.tagline).toHaveText(USUAL);
    expect(await brand.keptTagline()).toBeNull();
  });

  test('Given a damaged stored tagline, when the sheet is shown, then the usual tagline shows, as text', async ({
    page,
  }) => {
    await page.addInitScript(() =>
      localStorage.setItem('pibbo:tagline', JSON.stringify('<img src=x onerror=alert(1)>')),
    );
    const brand = new BrandSheetPage(page);
    await brand.openFromArea();

    await expect(brand.tagline).toHaveText(USUAL);
    await expect(page.locator('.brand img')).toHaveCount(0);
  });

  test('Given a kept tagline, when Clear progress is confirmed, then the confirmation names the tagline and it is erased', async ({
    page,
  }) => {
    await page.addInitScript(() => {
      if (sessionStorage.getItem('seeded')) return;
      sessionStorage.setItem('seeded', '1');
      localStorage.setItem('pibbo:tagline', '"Counting and sounds."');
    });
    const brand = new BrandSheetPage(page);
    await brand.grownUp.openArea();

    await brand.grownUp.touch(brand.grownUp.clear);
    await expect(page.locator('.confirm__text')).toContainText('the brand sheet’s tagline');
    await brand.grownUp.touch(brand.grownUp.confirmClear);
    await expect(brand.grownUp.status).toHaveText('Progress cleared.');
    expect(await brand.keptTagline()).toBeNull();

    await brand.grownUp.touch(brand.open);
    await expect(brand.tagline).toHaveText(USUAL);
  });
});
