// Traces to: L2-042
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { CountingDancePage } from '../pages/counting-dance.page';
import { CountTheToysPage } from '../pages/count-the-toys.page';
import { LessonPage } from '../pages/lesson.page';
import { CheckGamePage } from '../pages/check-game.page';

const SLOW = 900;

/** Seven stars: Count the toys 2, Rocket countdown 3, Sound it out 1, and the reading lesson. */
const SEVEN = {
  version: 1,
  games: { 'count-the-toys': 2, 'rocket-countdown': 3, 'sound-it-out': 1 },
  lessons: ['read'],
};

test.describe('Stars on Home', () => {
  test('Given stars kept on the device, when Home shows Counting, then each picture shows its three stars lit by finishes, and the star pill in the top bar the total of every star', async ({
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
    await home.touch(home.heading('Numbers'));
    await expect(home.litStars('Rocket countdown')).toHaveCount(3);
    await expect(home.litStars('Which is bigger?')).toHaveCount(0);
    await expect(home.stars('Which is bigger?')).toHaveAccessibleName('0 of 3 stars');
    await expect(home.starPill).toHaveText('7');
    await expect(home.top.locator('.pill--stars')).toBeVisible();
    await expect(home.starPill).toHaveAccessibleName('7 stars');

    const before = (await spoken.recordings()).length;
    await home.touch(home.starPill);
    expect((await spoken.recordings()).length).toBe(before);
    await expect(page).toHaveURL(/\/\?group=count&heading=numbers$/);
  });

  test('Given no star kept, when Home shows Read, then each picture shows three unlit stars and there is no star pill', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();
    await home.touch(home.group('Read'));
    await home.touch(home.heading('Sounds into words'));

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
    await expect(home.heading('Counting')).toHaveAttribute('aria-pressed', 'true');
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

  test('Given stars and a name, when every heading of Counting and Reading is shown, then both pills sit in the top bar and nothing scrolls', async ({
    page,
  }) => {
    await page.addInitScript(() => localStorage.setItem('pibbo:name', '"Maya"'));
    const home = new HomePage(page);
    await home.keepStars(SEVEN);
    await home.open();
    await expect(home.top.locator('.pill--stars')).toBeVisible();
    await expect(home.top.locator('.pill--child')).toBeVisible();
    for (const group of ['Count', 'Read'] as const) {
      await home.touch(home.group(group));
      for (const heading of await home.headings.all()) {
        await home.touch(heading);
        await expect(heading).toHaveAttribute('aria-pressed', 'true');
        expect(await home.scrolls()).toBe(false);
      }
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

test.describe('Stars in a guided lesson', () => {
  test('Given the last step of the counting lesson is current, when it is finished, then "Lesson done! You earned a star." is spoken and shown with a star, the lesson and its last game each earn one star, and a reload earns neither again', async ({
    page,
    spoken,
  }) => {
    const lesson = new LessonPage(page);
    const home = new HomePage(page);
    await lesson.storeBeforeLoad('count', '{"v":1,"step":5,"at":"counting-dance"}');

    await lesson.open('count', '?finished=5');

    await expect(lesson.next).toHaveText('Lesson done! You earned a star.');
    await expect(lesson.doneStar).toHaveCount(1);
    await expect(lesson.doneStar).toHaveAttribute('aria-hidden', 'true');
    await expect
      .poll(async () => (await spoken.recordings()).at(-1))
      .toBe('/recordings/lessons/done-star.wav');
    await expect(page).toHaveURL(/\/lesson\/count$/);
    const kept = { version: 1, games: { 'counting-dance': 1 }, lessons: ['count'] };
    expect(await lesson.storedStars()).toEqual(kept);

    await lesson.reload();
    await expect(lesson.next).toHaveText('Lesson done! You earned a star.');
    expect(await lesson.storedStars()).toEqual(kept);

    await lesson.touch(lesson.play);
    await expect(home.starPill).toHaveText('2');
  });

  test('Given a lesson step that is not the last, when it is finished, then its game earns a star and the lesson none', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    await lesson.storeBeforeLoad('count', '{"v":1,"step":1,"at":"count-the-toys"}');

    await lesson.open('count', '?finished=1');

    await expect(lesson.current).toHaveCount(1);
    await expect(page).toHaveURL(/\/lesson\/count$/);
    expect(await lesson.storedStars()).toEqual({
      version: 1,
      games: { 'count-the-toys': 1 },
      lessons: [],
    });
  });
});

test.describe('Stars on the check results', () => {
  test("Given stars kept on the device, when the check results are shown, then each earned picture shows its game's three stars, as on Home, and the check earns and takes none", async ({
    page,
  }) => {
    const check = new CheckGamePage(page);
    const kept = { version: 1, games: { 'rhyme-time': 2 }, lessons: [] };
    await check.openWithStored('stars', JSON.stringify(kept));
    await check.openPractised(['which-is-bigger', 'rhyme-time']);
    await check.play();

    await expect(check.earned).toHaveCount(2);
    await expect(check.earnedStars('Rhyme time').locator('.star')).toHaveCount(3);
    await expect(check.earnedStars('Rhyme time').locator('.star--on')).toHaveCount(2);
    await expect(check.earnedStars('Rhyme time')).toHaveAccessibleName('2 of 3 stars');
    await expect(check.earnedStars('Which is bigger?').locator('.star--on')).toHaveCount(0);
    expect(await check.stored('stars')).toEqual(kept);
  });
});
