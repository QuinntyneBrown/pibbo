// Traces to: L2-022, L2-024
import { test, expect } from '../fixtures/test';
import { CountTheToysPage } from '../pages/count-the-toys.page';
import { HomePage } from '../pages/home.page';
import { LessonPage } from '../pages/lesson.page';

const COUNT_TITLE = '/recordings/lessons/count.wav';
const UP_NEXT = '/recordings/lessons/up-next.wav';
const DONE = '/recordings/lessons/done-star.wav';
const LESSON = '/recordings/home/lesson.wav';
const YES = '/recordings/count/yes.wav';
const name = (id: string) => `/recordings/home/${id}.wav`;

test.describe('Guided lesson: the path', () => {
  test('Given the counting lesson, when it opens, then a path of 5 steps shows step 1 current by shape and colour, and its title, "Up next" and the first activity are spoken and shown', async ({
    page,
    spoken,
  }) => {
    const lesson = new LessonPage(page);
    await lesson.open('count');

    await expect(lesson.title).toHaveText('Numbers up and down');
    await expect(lesson.steps).toHaveCount(5);
    await expect(lesson.node(1)).toHaveAttribute('aria-current', 'step');
    await expect(lesson.node(1)).toHaveClass(/path__node--now/);
    await expect(lesson.later).toHaveCount(4);
    await expect(lesson.name(1)).toHaveText('Count the toys');
    await expect(lesson.next).toHaveText('Up next: Count the toys');
    await expect(lesson.play).toHaveText('Play game 1');
    // By shape as well as colour: the current node is larger than a later one.
    const [now, later] = [await lesson.node(1).boundingBox(), await lesson.node(2).boundingBox()];
    expect(now!.width).toBeGreaterThan(later!.width);
    expect(now!.width).toBeGreaterThanOrEqual(60);
    expect(await lesson.scrolls()).toBe(false);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([COUNT_TITLE, UP_NEXT, name('count-the-toys')]);
  });

  test('Given the path, when the child touches Play, then the current activity opens as part of the lesson', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    await lesson.open('count');

    await lesson.touch(lesson.play);

    await expect(page).toHaveURL(/\/count\/toys\?lesson=count&step=1$/);
    await expect(page.locator('.shell--count')).toBeVisible();
  });
});

test.describe('Guided lesson: moving on', () => {
  test('Given the counting lesson, when the child finishes activity 1 and touches Next after its brief praise, then the path shows step 1 done and step 2 current by shape and colour, and "Up next" and activity 2 are spoken and shown @critical', async ({
    page,
    spoken,
  }) => {
    const lesson = new LessonPage(page);
    const count = new CountTheToysPage(page);
    await lesson.open('count');
    await lesson.touch(lesson.play);
    await expect(count.root).toBeVisible();

    for (let round = 0; round < 5; round++) {
      await expect(count.counted).toHaveCount(0);
      await count.answer(await count.countAll());
      await expect(count.message).toHaveText(/Yes!/);
      await count.touch(count.action);
    }
    await expect(lesson.root).toBeVisible();
    await expect(lesson.node(1)).toHaveClass(/path__node--done/);
    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');
    await expect(lesson.node(2)).toHaveClass(/path__node--now/);
    await expect(lesson.later).toHaveCount(3);
    await expect(lesson.next).toHaveText('Up next: Count and write');
    await expect(lesson.play).toHaveText('Play game 2');
    await expect
      .poll(async () => (await spoken.recordings()).slice(-3))
      .toEqual([YES, UP_NEXT, name('count-and-write')]);

    await lesson.touch(lesson.play);
    await expect(page).toHaveURL(/\/count\/write\?lesson=count&step=2$/);
  });

  test('Given step 2 is current, when step 1 is finished again (a replay or a reload), then step 2 is still current and nothing is skipped', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    await lesson.open('count', '?finished=1');
    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');

    await lesson.open('count', '?finished=1');

    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');
    await expect(lesson.done).toHaveCount(1);
  });
});

test.describe('Guided lesson: pausing', () => {
  test('Given a lesson in progress, when the child touches Home on the path, then Home shows with the lesson group chosen and no confirmation dialog', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    const home = new HomePage(page);
    await lesson.open('count');

    await lesson.touch(lesson.home);

    await expect(home.root).toBeVisible();
    await expect(home.group('Count')).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByRole('dialog')).toHaveCount(0);
  });

  test('Given an activity opened from the lesson, when the child touches Leave, then the path returns at the same step', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    const count = new CountTheToysPage(page);
    await lesson.open('count');
    await lesson.touch(lesson.play);
    await expect(count.root).toBeVisible();

    await count.touch(count.leave);

    await expect(lesson.root).toBeVisible();
    await expect(lesson.node(1)).toHaveAttribute('aria-current', 'step');
    await expect(lesson.done).toHaveCount(0);
  });
});

test.describe('Guided lesson: resuming on the same device', () => {
  test('Given step 2 is current, when the child leaves and comes back to the lesson, then it resumes at step 2', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    const home = new HomePage(page);
    await lesson.open('count', '?finished=1');
    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');
    await lesson.touch(lesson.home);
    await expect(home.root).toBeVisible();
    await expect(home.activities.first()).toBeVisible();
    await lesson.settle();

    await lesson.open('count');

    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');
    await expect(lesson.next).toHaveText('Up next: Count and write');
    expect(JSON.parse((await lesson.stored('count')) ?? 'null')).toEqual({
      v: 1,
      step: 2,
      at: 'count-and-write',
    });
  });

  for (const [what, value] of [
    ['damaged', '{"v":1,"step":'],
    ['of an old version', '{"v":0,"step":3,"at":"which-is-bigger"}'],
    ['out of range', '{"v":1,"step":9,"at":"done"}'],
    ['no longer matching the lesson', '{"v":1,"step":3,"at":"count-the-toys"}'],
  ] as const) {
    test(`Given a stored place that is ${what}, when the lesson opens, then it is treated as not there and the lesson starts at step 1`, async ({
      page,
    }) => {
      const lesson = new LessonPage(page);
      await lesson.storeBeforeLoad('count', value);

      await lesson.open('count');

      await expect(lesson.node(1)).toHaveAttribute('aria-current', 'step');
      await expect(lesson.done).toHaveCount(0);
    });
  }

  test('Given the last step is current, when the child finishes it, then every step is done, "Lesson done" is spoken and shown, and Back home returns Home', async ({
    page,
    spoken,
  }) => {
    const lesson = new LessonPage(page);
    const home = new HomePage(page);
    await lesson.storeBeforeLoad('count', '{"v":1,"step":5,"at":"counting-dance"}');

    await lesson.open('count', '?finished=5');

    await expect(lesson.done).toHaveCount(5);
    await expect(lesson.current).toHaveCount(0);
    await expect(page.locator('.lesson__next p')).toHaveText('Lesson done! You earned a star.');
    await expect.poll(async () => (await spoken.recordings()).at(-1)).toBe(DONE);
    await lesson.touch(lesson.play);
    await expect(home.root).toBeVisible();
  });
});

test.describe('Guided lesson: an activity that does not exist yet', () => {
  test('Given the reading lesson, when it opens, then its five steps end with Build a sentence and nothing is warned', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    const warnings = lesson.warnings();

    await lesson.open('read');

    await expect(lesson.steps).toHaveCount(5);
    await expect(lesson.name(5)).toHaveText('Build a sentence');
    await expect(lesson.path).toHaveAttribute('aria-label', '5 games in order');
    expect(warnings).toEqual([]);
  });

  // Every activity the shipped lessons name exists, so the lesson is made to name one that
  // does not for this spec (ADR 0034 #8).
  test('Given the reading lesson names an unknown activity, when it runs, then that step is left off the path and a client warning with no child data is logged', async ({
    page,
  }) => {
    const lesson = new LessonPage(page);
    const warnings = lesson.warnings();
    await lesson.nameUnknownActivity();

    await lesson.open('read');

    await expect(lesson.steps).toHaveCount(5);
    await expect(lesson.name(5)).toHaveText('Build a sentence');
    await expect(lesson.path).toHaveAttribute('aria-label', '5 games in order');
    await expect
      .poll(() => warnings)
      .toEqual(['Lesson "read" names an unknown activity "make-a-story"; it is skipped.']);
  });
});

test.describe('Guided lesson: its picture on Home', () => {
  test('Given Home has just opened, when nothing is chosen, then no lesson picture is shown', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();

    await expect(home.lesson).toHaveCount(0);
  });

  test('Given a group is chosen on Home, when the child touches its Lesson picture, then "Lesson" is spoken and the lesson opens where the child left off', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    const lesson = new LessonPage(page);
    await lesson.storeBeforeLoad('read', '{"v":1,"step":2,"at":"sound-it-out"}');
    await home.open();
    await home.touch(home.group('Read'));
    await expect(home.lesson).toHaveText('Lesson');

    await home.touch(home.lesson);

    await expect(lesson.title).toHaveText('Sounds that team up');
    await expect(lesson.node(2)).toHaveAttribute('aria-current', 'step');
    await expect
      .poll(() => spoken.recordings())
      .toEqual([
        '/recordings/home/read.wav',
        LESSON,
        '/recordings/lessons/read.wav',
        UP_NEXT,
        name('sound-it-out'),
      ]);
  });

  test('Given Count is chosen on Home, when shown, then the Lesson picture is at least 60 px, 16 px from every other target, and nothing scrolls', async ({
    page,
  }) => {
    const home = new HomePage(page);
    await home.open();
    await home.touch(home.group('Count'));
    await expect(home.lesson).toBeVisible();

    const boxes = await home.targetBoxes();
    const picture = (await home.lesson.boundingBox())!;
    expect(picture.width).toBeGreaterThanOrEqual(60);
    expect(picture.height).toBeGreaterThanOrEqual(60);
    for (const b of boxes) {
      if (b.x === picture.x && b.y === picture.y) continue;
      const dx = Math.max(b.x - (picture.x + picture.width), picture.x - (b.x + b.width), 0);
      const dy = Math.max(b.y - (picture.y + picture.height), picture.y - (b.y + b.height), 0);
      expect(Math.max(dx, dy)).toBeGreaterThanOrEqual(16);
    }
    expect(await home.scrolls()).toBe(false);
  });
});
