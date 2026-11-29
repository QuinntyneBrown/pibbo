// Traces to: L2-042
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { CountingDancePage } from '../pages/counting-dance.page';
import { CountTheToysPage } from '../pages/count-the-toys.page';

const SLOW = 900;

/** Seven stars: Count the toys 2, Rocket countdown 3, Sound it out 1, and the reading lesson. */
const SEVEN = {
  version: 1,
  games: { 'count-the-toys': 2, 'rocket-countdown': 3, 'sound-it-out': 1 },
  lessons: ['read'],
};

test.describe('Stars on Home', () => {
  test('Given stars kept on the device, when Home shows Count, then each picture shows its three stars lit by finishes, More none, and the star pill the total of every star', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.keepStars(SEVEN);
    await home.open();
    await home.touch(home.group('Count'));

    await expect(home.stars('Count the toys').locator('.star')).toHaveCount(3);
    await expect(home.litStars('Count the toys')).toHaveCount(2);
    await expect(home.stars('Count the toys')).toHaveAccessibleName('2 of 3 stars');
    await expect(home.activity('Count the toys')).toHaveAccessibleName(
      /Count the toys\s*2 of 3 stars/,
    );
    await expect(home.litStars('Rocket countdown')).toHaveCount(3);
    await expect(home.litStars('Which is bigger?')).toHaveCount(0);
    await expect(home.stars('Which is bigger?')).toHaveAccessibleName('0 of 3 stars');
    await expect(home.more.locator('.game-card__stars')).toHaveCount(0);
    await expect(home.starPill).toHaveText('7');
    await expect(home.starPill).toHaveAccessibleName('7 stars');

    const before = (await spoken.recordings()).length;
    await home.touch(home.starPill);
    expect((await spoken.recordings()).length).toBe(before);
    await expect(page).toHaveURL(/\/\?group=count$/);
  });

  test('Given no star kept, when Home shows Read, then each picture shows three unlit stars and there is no star pill', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();
    await home.touch(home.group('Read'));

    await expect(home.stars('Sound it out').locator('.star')).toHaveCount(3);
    await expect(home.litStars('Sound it out')).toHaveCount(0);
    await expect(home.starPill).toHaveCount(0);
  });

  test('Given a damaged stored value, when Home is shown, then it counts as no stars and nothing fails', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.keepStars({ version: 1, games: { 'count-the-toys': 7, x: 2 }, lessons: 'read' });
    await home.open();
    await home.touch(home.group('Count'));

    await expect(home.litStars('Count the toys')).toHaveCount(0);
    await expect(home.starPill).toHaveCount(0);
  });

  test('@critical Given Counting dance opened from Home, when the child finishes it, then Home shows its star and the star pill 1, and a reload earns no second star', async ({
    page,
  }) => {
    const home = new HomePage(page);
    const dance = new CountingDancePage(page);
    await dance.openFromHome();
    await dance.touch(dance.play);
    await dance.wait(21 * SLOW);
    await expect(dance.message).toHaveText('You danced all the way to 20!');

    await dance.touch(dance.action);

    await expect(page).toHaveURL(/\/\?group=count$/);
    await expect(home.starPill).toHaveText('1');
    await home.touch(home.more);
    await expect(home.litStars('Counting dance')).toHaveCount(1);
    await home.reload();
    await expect(home.starPill).toHaveText('1');
    expect(await home.storedStars()).toEqual({
      version: 1,
      games: { 'counting-dance': 1 },
      lessons: [],
    });
  });

  test('Given a game with three stars, when it is finished again, then it stays at three and none is taken away', async ({
    page,
  }) => {
    const home = new HomePage(page);
    const dance = new CountingDancePage(page);
    await home.keepStars({ version: 1, games: { 'counting-dance': 3 }, lessons: [] });
    await dance.openFromHome();
    await dance.touch(dance.play);
    await dance.wait(21 * SLOW);
    await dance.touch(dance.action);

    await expect(page).toHaveURL(/\/\?group=count$/);
    await expect(home.starPill).toHaveText('3');
  });

  test('Given a game opened from Home, when the child leaves before its end, then no star is earned and none is taken away', async ({
    page,
  }) => {
    const home = new HomePage(page);
    const toys = new CountTheToysPage(page);
    await home.keepStars({ version: 1, games: { 'count-the-toys': 1 }, lessons: [] });
    await toys.openFromHome();

    await toys.touch(toys.leave);

    await expect(page).toHaveURL(/\/\?group=count$/);
    await expect(home.litStars('Count the toys')).toHaveCount(1);
    await expect(home.starPill).toHaveText('1');
  });

  test('Given no star and no name on a fresh device, when Count and Read are shown, then each picture shows its stars and nothing scrolls', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();
    for (const group of ['Count', 'Read'] as const) {
      await home.touch(home.group(group));
      await expect(home.activities.first().locator('.game-card__stars')).toBeVisible();
      expect(await home.scrolls()).toBe(false);
    }
  });

  for (const [width, height] of [
    [320, 568],
    [844, 390],
    [1280, 800],
  ] as const) {
    test(`Given stars and a name at ${width} x ${height}, when Count and Read are shown, then both pills fit with nothing to scroll sideways`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height });
      await page.addInitScript(() => localStorage.setItem('pibbo:name', '"Wolfgang-Maximilian"'));
      const home = new HomePage(page);
      await home.keepStars(SEVEN);
      await home.open();
      for (const group of ['Count', 'Read'] as const) {
        await home.touch(home.group(group));
        await expect(home.starPill).toBeVisible();
        for (const pill of [home.starPill, home.childPill]) {
          const box = (await pill.boundingBox())!;
          expect(box.x).toBeGreaterThanOrEqual(0);
          expect(box.x + box.width).toBeLessThanOrEqual(width);
        }
        expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
          true,
        );
      }
    });
  }
});
