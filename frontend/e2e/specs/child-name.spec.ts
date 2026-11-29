// Traces to: L2-041
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { GrownUpPage } from '../pages/grown-up.page';
import { AddTogetherPage } from '../pages/add-together.page';
import { CheckGamePage } from '../pages/check-game.page';

/** Keeps `name` as the child's name before Pibbo opens, as the grown-up area does. */
async function keepName(page: import('@playwright/test').Page, name: string): Promise<void> {
  await page.addInitScript(
    (kept) => localStorage.setItem('pibbo:name', kept),
    JSON.stringify(name),
  );
}

test.describe('The child’s name on Home', () => {
  test('@critical Given a grown-up saves the name Maya, when Home is shown, then the child pill shows M in a leaf circle and Maya as text, and touching it says nothing', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    const grownUp = new GrownUpPage(page);
    await grownUp.openArea();
    await grownUp.typeName('Maya');
    await grownUp.touch(grownUp.saveName);
    await grownUp.touch(grownUp.back);

    await expect(home.childPill).toHaveText('MMaya');
    await expect(home.childInitial).toHaveText('M');
    await expect(home.childInitial).toHaveAttribute('aria-hidden', 'true');
    await expect(home.me).toMatchAriaSnapshot('- text: Maya');
    const before = (await spoken.recordings()).length;
    await home.touch(home.childPill);
    expect((await spoken.recordings()).length).toBe(before);
    await expect(page).toHaveURL(/\/$/);
  });

  test('Given no name, when Home is shown, then there is no child pill and Home is as before', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();

    await expect(home.childPill).toHaveCount(0);
    await expect(home.me).toHaveCount(0);
  });

  test('Given a damaged stored name, when Home is shown, then it counts as no name', async ({
    page,
  }) => {
    await keepName(page, '<img src=x onerror=alert(1)>');
    const home = new HomePage(page);
    await home.open();

    await expect(home.childPill).toHaveCount(0);
    await expect(page.locator('.home img[src="x"]')).toHaveCount(0);
  });

  for (const [width, height] of [
    [320, 568],
    [640, 360],
    [1280, 800],
  ] as const) {
    test(`Given the longest name at ${width} x ${height}, when Home is shown with a group chosen, then the name fits with nothing to scroll sideways and the grown-up entry stays 48 px from every activity picture`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });
      await keepName(page, 'Wolfgang-Maximilian');
      const home = new HomePage(page);
      const grownUp = new GrownUpPage(page);
      await home.open('/?group=read');

      await expect(home.childPill).toContainText('Wolfgang-Maximilian');
      const pill = (await home.childPill.boundingBox())!;
      expect(pill.x).toBeGreaterThanOrEqual(0);
      expect(pill.x + pill.width).toBeLessThanOrEqual(width);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
        true,
      );
      const entry = (await grownUp.entry.boundingBox())!;
      for (const target of await home.targetBoxes()) {
        const dx = Math.max(
          0,
          target.x - (entry.x + entry.width),
          entry.x - (target.x + target.width),
        );
        const dy = Math.max(
          0,
          target.y - (entry.y + entry.height),
          entry.y - (target.y + target.height),
        );
        expect(Math.hypot(dx, dy)).toBeGreaterThanOrEqual(48);
      }
    });
  }
});

test.describe('The child’s name in Add together', () => {
  test('Given the name Maya, when Add together is played, then the star’s panel reads “Maya adds 3”, its + and − are named for Maya, and what is said is as with no name', async ({
    page,
    spoken,
  }) => {
    await keepName(page, 'Maya');
    const add = new AddTogetherPage(page);
    await add.openFromHome();

    await expect(add.line('Star')).toHaveText(/^\s*Maya\s+adds 0\s*$/);
    await expect(add.symbol('Star')).toHaveAccessibleName('Star');
    await expect(add.instruction).toHaveText('Star and Moon, add ducks to the pond.');
    await expect(add.takeAway('Maya')).toBeDisabled();
    await expect(add.controls('Star')).toHaveAccessibleName('Maya');
    await add.addDucks('Star', 3, 'Maya');
    await expect(add.line('Star')).toHaveText(/^\s*Maya\s+adds 3\s*$/);
    await add.addDucks('Moon', 4);

    await expect(add.line('Moon')).toHaveText(/^\s*adds 4\s*$/);
    await expect(add.name('Moon')).toHaveCount(0);
    expect((await spoken.recordings()).join(' ')).not.toMatch(/maya/i);
  });

  test('Given no name, when Add together is shown, then the star’s panel has no name and its + is “Star adds one”', async ({
    page,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();

    await expect(add.name('Star')).toHaveCount(0);
    await expect(add.line('Star')).toHaveText(/^\s*adds 0\s*$/);
    await expect(add.add('Star')).toBeVisible();
  });

  for (const [width, height] of [
    [320, 568],
    [360, 640],
    [640, 360],
    [568, 320],
  ] as const) {
    test(`Given the longest name at ${width} x ${height}, when both players add 5 and then choose, then the round fits with nothing to scroll and the whole name is still read out`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });
      await keepName(page, 'Wolfgang-Maximilian');
      const add = new AddTogetherPage(page);
      await add.openFromHome();

      await add.addDucks('Star', 5, 'Wolfgang-Maximilian');
      await add.addDucks('Moon', 5);
      expect(await add.scrolls()).toBe(false);
      await add.touch(add.action);

      await expect(add.choices).toHaveCount(3);
      expect(await add.scrolls()).toBe(false);
      await expect(add.name('Star')).toHaveText('Wolfgang-Maximilian');
      const name = (await add.name('Star').boundingBox())!;
      expect(name.width).toBeGreaterThan(20);
      const panel = (await add.player('Star').boundingBox())!;
      expect(name.x + name.width).toBeLessThanOrEqual(panel.x + panel.width);
    });
  }
});

test.describe('The child’s name on the check game’s results', () => {
  test('Given the name Maya, when the results are shown, then the title is “Look what you can do, Maya!” and the recording is the line without the name', async ({
    page,
    spoken,
  }) => {
    const check = new CheckGamePage(page);
    await check.openWithStored('name', JSON.stringify('Maya'));
    await check.openPractised(['which-is-bigger', 'rhyme-time']);
    await check.play();

    await expect(check.resultsTitle).toHaveText('Look what you can do, Maya!');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Look what you can do, Maya!');
    await expect
      .poll(async () => (await spoken.recordings()).slice(-5)[0])
      .toBe('/recordings/check/look-what-you-can-do.wav');
    expect((await spoken.recordings()).join(' ')).not.toMatch(/maya/i);
  });

  test('Given no name, when the results are shown, then the title is “Look what you can do!”', async ({
    page,
  }) => {
    const check = new CheckGamePage(page);
    await check.openPractised(['which-is-bigger']);
    await check.play();

    await expect(check.resultsTitle).toHaveText('Look what you can do!');
  });

  for (const [width, height] of [
    [320, 568],
    [640, 360],
  ] as const) {
    test(`Given the longest name at ${width} x ${height}, when the results are shown, then the title wraps and nothing scrolls`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });
      const check = new CheckGamePage(page);
      await check.openWithStored('name', JSON.stringify('Wolfgang-Maximilian'));
      await check.openPractised(['which-is-bigger', 'rhyme-time']);
      await check.play();

      await expect(check.resultsTitle).toHaveText('Look what you can do, Wolfgang-Maximilian!');
      expect(await check.scrolls()).toBe(false);
    });
  }
});
