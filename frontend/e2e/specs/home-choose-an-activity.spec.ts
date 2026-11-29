// Traces to: L2-024, L2-043, L2-009
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { SoundItOutPage } from '../pages/sound-it-out.page';
import { CountTheToysPage } from '../pages/count-the-toys.page';
import { everyActivity } from '../pages/every-activity';

interface Box {
  x: number;
  y: number;
  width: number;
  height: number;
}

function gapBetween(a: Box, b: Box): number {
  const dx = Math.max(b.x - (a.x + a.width), a.x - (b.x + b.width), 0);
  const dy = Math.max(b.y - (a.y + a.height), a.y - (b.y + b.height), 0);
  return Math.max(dx, dy);
}

async function expectTargetsSizedAndApart(home: HomePage): Promise<void> {
  const boxes = await home.targetBoxes();
  expect(boxes.length).toBeGreaterThan(0);
  for (const b of boxes) {
    expect(b.width).toBeGreaterThanOrEqual(60);
    expect(b.height).toBeGreaterThanOrEqual(60);
  }
  for (let i = 0; i < boxes.length; i++) {
    for (let j = i + 1; j < boxes.length; j++) {
      expect(gapBetween(boxes[i]!, boxes[j]!)).toBeGreaterThanOrEqual(16);
    }
  }
  expect(await home.scrolls()).toBe(false);
}

test.describe('Home: choose an activity', () => {
  test('Given Home has just opened, when shown, then Count and Read show, nothing is chosen or spoken, nothing scrolls and targets are 60 px with 16 px between', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.open();

    await expect(home.groups).toHaveCount(2);
    await expect(home.groups).toHaveText([/Counting/, /Reading/]);
    await expect(home.subjects).toHaveAccessibleName('Subjects');
    await expect(home.group('Count')).toHaveAttribute('aria-pressed', 'false');
    await expect(home.group('Read')).toHaveAttribute('aria-pressed', 'false');
    await expect(home.activities).toHaveCount(0);
    await expectTargetsSizedAndApart(home);
    expect(await spoken.recordings()).toEqual([]);
  });

  test('Given Home, when the child touches the Counting tab, then "Counting" is spoken, its lesson card shows and its first heading, Counting, is pressed with its games', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.open();

    await home.touch(home.group('Count'));

    await expect(home.group('Count')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.lessonCard).toBeVisible();
    await expect(home.headings).toHaveText([/Counting/, /Numbers/]);
    await expect(home.heading('Counting')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.activityGroupTitle).toHaveText('Counting');
    await expect(home.activities).toHaveText([
      /Count the toys/,
      /Count and write/,
      /Skip-count/,
      /Counting dance/,
    ]);
    expect(await spoken.recordings()).toEqual(['/recordings/home/count.wav']);
    await expectTargetsSizedAndApart(home);
  });

  test('Given Counting is chosen, when the child touches the Numbers heading, then "Numbers" is spoken and only its games show', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.open();
    await home.touch(home.group('Count'));

    await home.touch(home.heading('Numbers'));

    await expect(home.heading('Numbers')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.heading('Counting')).toHaveAttribute('aria-pressed', 'false');
    await expect(home.activities).toHaveText([
      /Which is bigger\?/,
      /Rocket countdown/,
      /Add together/,
    ]);
    await expect(page).toHaveURL(/[?&]heading=numbers/);
    expect(await spoken.recordings()).toEqual([
      '/recordings/home/count.wav',
      '/recordings/home/headings/numbers.wav',
    ]);
    await expectTargetsSizedAndApart(home);
  });

  test('Given Reading is chosen, when each heading is touched, then Letters, Sounds into words and Words and sentences each show their games and nothing scrolls', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.open();
    await home.touch(home.group('Read'));

    await expect(home.headings).toHaveText([/Letters/, /Sounds into words/, /Words and sentences/]);
    await expect(home.activities).toHaveText([/Letter sounds/, /Big and small letters/]);
    await expectTargetsSizedAndApart(home);

    await home.touch(home.heading('Sounds into words'));
    await expect(home.activities).toHaveText([/Sound it out/, /Spell by sound/]);

    await home.touch(home.heading('Words and sentences'));
    await expect(home.activities).toHaveText([
      /Words and pictures/,
      /Spot the word/,
      /Rhyme time/,
      /Build a sentence/,
    ]);
    await expectTargetsSizedAndApart(home);
    expect(await spoken.recordings()).toEqual([
      '/recordings/home/read.wav',
      '/recordings/home/headings/sounds-into-words.wav',
      '/recordings/home/headings/words-and-sentences.wav',
    ]);
  });

  test('Given every heading, when its games are listed, then every game that exists is under exactly one heading: 7 for Counting and 8 for Reading', async ({
    page,
  }) => {
    const listed = await everyActivity(page);

    expect(listed.filter((a) => a.group === 'Count')).toHaveLength(7);
    expect(listed.filter((a) => a.group === 'Read')).toHaveLength(8);
    expect(new Set(listed.map((a) => a.name)).size).toBe(15);
  });

  test('Given Home, when the child touches the Reading tab, then "Reading" is spoken and the reading lesson card and Letters games are shown', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    await home.open();

    await home.touch(home.group('Read'));

    await expect(home.group('Read')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.group('Count')).toHaveAttribute('aria-pressed', 'false');
    await expect(home.lessonCard).toHaveClass(/lesson-card--read/);
    await expect(home.activity('Letter sounds')).toBeVisible();
    await expect(home.activity('Count the toys')).toHaveCount(0);
    expect(await spoken.recordings()).toEqual(['/recordings/home/read.wav']);
    await expectTargetsSizedAndApart(home);
  });

  test('Given the counting activities, when the child touches an activity picture once, then its name is spoken and it opens @critical', async ({
    page,
    spoken,
  }) => {
    const home = new HomePage(page);
    const activity = new CountTheToysPage(page);
    await home.open();
    await home.touch(home.group('Count'));

    await home.touch(home.activity('Count the toys'));

    await expect(activity.root).toBeVisible();
    expect(new URL(page.url()).pathname).toBe('/count/toys');
    expect((await spoken.recordings()).slice(0, 2)).toEqual([
      '/recordings/home/count.wav',
      '/recordings/home/count-the-toys.wav',
    ]);
  });

  test("Given an open activity, when the grown-up touches leave, then Home returns with the group and the game's heading still chosen", async ({
    page,
  }) => {
    const home = new HomePage(page);
    const activity = new SoundItOutPage(page);
    await home.open();
    await home.touch(home.group('Read'));
    await home.touch(home.heading('Sounds into words'));
    await home.touch(home.activity('Sound it out'));
    await expect(activity.root).toBeVisible();

    await home.touch(activity.leave);

    await expect(home.group('Read')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.heading('Sounds into words')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.activity('Sound it out')).toBeVisible();
  });

  test('Given a desktop with a keyboard, when Reading, a heading and an activity are reached with Tab and Enter, then each is spoken and the activity opens', async ({
    page,
    spoken,
  }, testInfo) => {
    test.skip(testInfo.project.name !== 'chromium-desktop', 'the keyboard is for the desktop');
    const home = new HomePage(page);
    const activity = new SoundItOutPage(page);
    await home.open();

    await home.activateWithKeyboard(home.group('Read'));
    await home.activateWithKeyboard(home.heading('Sounds into words'));
    await home.activateWithKeyboard(home.activity('Sound it out'));

    await expect(activity.root).toBeVisible();
    expect((await spoken.recordings()).slice(0, 3)).toEqual([
      '/recordings/home/read.wav',
      '/recordings/home/headings/sounds-into-words.wav',
      '/recordings/home/sound-it-out.wav',
    ]);
  });
});

test.describe('Home: the group switch as its mock draws it', () => {
  test('Given a group is chosen, when the switch is shown, then both sit on one tray, the chosen one filled and the other flat', async ({
    page,
  }) => {
    await page.emulateMedia({ colorScheme: 'light' });
    const home = new HomePage(page);
    await home.open();

    await home.touch(home.group('Count'));

    await expect
      .poll(() => home.switchSurfaces())
      .toEqual({ tray: 'rgb(237, 225, 248)', options: ['rgb(80, 25, 192)', 'rgba(0, 0, 0, 0)'] });
  });
});
