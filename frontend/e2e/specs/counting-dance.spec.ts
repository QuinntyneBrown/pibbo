// Traces to: L2-009, L2-025
import { test, expect } from '../fixtures/test';
import { CountingDancePage } from '../pages/counting-dance.page';

const HOME = [
  '/recordings/home/count.wav',
  '/recordings/home/more.wav',
  '/recordings/home/counting-dance.wav',
];
const ASK = '/recordings/count/dance-and-say-each-number.wav';
const ALL_THE_WAY = '/recordings/count/you-danced-all-the-way-to.wav';
const beat = (n: number) => `/recordings/dance/${n}.wav`;
const SLOW = 900;
const FAST = 600;

test.describe('Counting dance', () => {
  test('Given the dance has started, when each beat plays, then the next number is spoken, shown and marked, the figure moves, and at 20 "You danced all the way to 20!" is spoken and shown @critical', async ({
    page,
    spoken,
  }) => {
    const dance = new CountingDancePage(page);
    await dance.openFromHome();

    await expect(dance.instruction).toHaveText('Dance and say each number with me!');
    await expect(dance.beats).toHaveText(Array.from({ length: 20 }, (_, i) => `${i + 1}`));
    await expect(dance.row).toHaveAccessibleName('Numbers 1 to 20');
    await expect(dance.play).toHaveText(/Start the music/);
    await expect(dance.chosenSpeed).toHaveText(/Slow/);
    for (const target of [dance.play, ...(await dance.speeds.all())]) {
      const box = (await target.boundingBox())!;
      expect(box.width).toBeGreaterThanOrEqual(60);
      expect(box.height).toBeGreaterThanOrEqual(60);
    }
    expect(await dance.scrolls()).toBe(false);
    // The music plays only after a touch.
    await dance.wait(3 * SLOW);
    await expect.poll(() => spoken.recordings()).toEqual([...HOME, ASK]);

    await dance.touch(dance.play);

    await expect(dance.number).toHaveText('1');
    await expect(dance.now).toHaveText('1');
    await expect(dance.play).toHaveText(/Pause/);
    expect(await dance.sways()).toBe(true);
    await dance.wait(SLOW);
    await expect(dance.number).toHaveText('2');
    await expect(dance.said).toHaveText(['1']);
    expect(await dance.sways()).toBe(false);
    expect(await dance.scrolls()).toBe(false);
    for (let n = 3; n <= 20; n++) {
      await dance.wait(SLOW);
      await expect(dance.now).toHaveText(`${n}`);
    }

    await expect(dance.message).toHaveText('You danced all the way to 20!');
    await expect(dance.play).toHaveCount(0);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([
        ...HOME,
        ASK,
        ...Array.from({ length: 20 }, (_, i) => beat(i + 1)),
        ALL_THE_WAY,
        '/recordings/numbers/20.wav',
      ]);

    await dance.touch(dance.action);
    await expect(page).toHaveURL(/\/\?group=count$/);
  });

  test('Given the dance is playing, when the child touches Pause, then the music and numbers stop at once, Keep dancing says the next number, Fast quickens the beat, and a hidden tab pauses until a touch', async ({
    page,
    spoken,
  }) => {
    const dance = new CountingDancePage(page);
    await dance.openFromHome();
    await dance.touch(dance.play);
    await dance.wait(3 * SLOW);
    await expect(dance.number).toHaveText('4');
    const stopsBefore = await spoken.stops();

    await dance.touch(dance.play);

    await expect(dance.play).toHaveText(/Keep dancing/);
    expect(await spoken.stops()).toBeGreaterThan(stopsBefore);
    const heard = (await spoken.recordings()).length;
    await dance.wait(5 * SLOW);
    await expect(dance.number).toHaveText('4');
    expect(await spoken.recordings()).toHaveLength(heard);

    await dance.touch(dance.speed('Fast'));
    await dance.touch(dance.play);

    await expect(dance.number).toHaveText('5');
    await expect(dance.chosenSpeed).toHaveText(/Fast/);
    await dance.wait(FAST);
    await expect(dance.number).toHaveText('6');

    await dance.setHidden(true);
    await expect(dance.play).toHaveText(/Keep dancing/);
    await dance.wait(5 * SLOW);
    await dance.setHidden(false);
    await dance.wait(5 * SLOW);
    await expect(dance.number).toHaveText('6');
    await expect
      .poll(async () => (await spoken.recordings()).slice(heard))
      .toEqual([beat(5), beat(6)]);

    await dance.touch(dance.play);
    await expect(dance.number).toHaveText('7');
    await expect.poll(async () => (await spoken.recordings()).at(-1)).toBe(beat(7));
  });

  test.describe('muted, with reduced motion', () => {
    test.use({ sound: 'off' });

    test('Given the sound is off and reduced motion is on, when the dance plays, then each count still shows by its numeral and its mark, and the figure does not move', async ({
      page,
    }) => {
      await page.emulateMedia({ reducedMotion: 'reduce' });
      const dance = new CountingDancePage(page);
      await dance.openFromHome();

      await dance.touch(dance.play);

      for (let n = 1; n <= 3; n++) {
        await expect(dance.number).toHaveText(`${n}`);
        await expect(dance.now).toHaveText(`${n}`);
        expect(await dance.sways()).toBe(false);
        await dance.wait(SLOW);
      }
    });
  });
});

test.describe('Counting dance: the speed switch as its mock draws it', () => {
  test('Given the dance is ready, when the switch is shown, then the speeds sit on one tray, the chosen one raised white and the other flat', async ({
    page,
  }) => {
    await page.emulateMedia({ colorScheme: 'light' });
    const dance = new CountingDancePage(page);

    await dance.openFromHome();

    await expect
      .poll(() => dance.switchSurfaces())
      .toEqual({ tray: 'rgb(237, 225, 248)', options: ['rgb(255, 255, 255)', 'rgba(0, 0, 0, 0)'] });
  });
});

test.describe('Counting dance: Pibbo at the size its mock draws on a tablet', () => {
  test.use({ viewport: { width: 768, height: 1024 } });

  test("Given a tablet upright, when the dance is shown and then plays, then the dancing Pibbo is the mock's pibbo--xl (150 px) and the prompt's Pibbo its pibbo--md (72 px), with nothing to scroll", async ({
    page,
  }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    const dance = new CountingDancePage(page);
    await dance.openFromHome();

    expect(await dance.size(dance.figure)).toEqual({ width: 150, height: 150 });
    expect(await dance.size(dance.askFigure)).toEqual({ width: 72, height: 72 });
    expect(await dance.scrolls()).toBe(false);

    await dance.touch(dance.play);

    await expect(dance.figure).toHaveAccessibleName('Pibbo dancing');
    expect(await dance.size(dance.figure)).toEqual({ width: 150, height: 150 });
    expect(await dance.scrolls()).toBe(false);
  });
});

const WIDTHS = [
  { name: 'a short phone upright', viewport: { width: 320, height: 568 }, columns: 5 },
  { name: 'a phone upright', viewport: { width: 360, height: 640 }, columns: 5 },
  { name: 'a phone on its side', viewport: { width: 640, height: 360 }, columns: 10 },
  { name: 'a tablet upright', viewport: { width: 768, height: 1024 }, columns: 10 },
  { name: 'a desktop', viewport: { width: 1280, height: 800 }, columns: 10 },
];

for (const { name, viewport, columns } of WIDTHS) {
  test.describe(`Counting dance: 1 to 20 on ${name}`, () => {
    test.use({ viewport });

    test(`Given ${name}, when the dance plays past 10 and pauses, then the numbers 1 to 20 are in rows of ${columns}, 11 under 1, the controls clear of the answer bar, with nothing to scroll`, async ({
      page,
    }) => {
      await page.emulateMedia({ reducedMotion: 'reduce' });
      const dance = new CountingDancePage(page);
      await dance.openFromHome();

      expect(await dance.rowLayout()).toEqual({
        columns,
        rows: 20 / columns,
        elevenUnderOne: true,
      });
      expect(await dance.scrolls()).toBe(false);
      expect(await dance.controlsClearOfTheBar()).toBe(true);

      await dance.touch(dance.play);
      await dance.wait(12 * SLOW);
      await dance.touch(dance.play);

      await expect(dance.number).toHaveText('13');
      await expect(dance.now).toHaveText('13');
      await expect(dance.said).toHaveCount(12);
      await expect(dance.play).toHaveText(/Keep dancing/);
      expect(await dance.scrolls()).toBe(false);
      expect(await dance.controlsClearOfTheBar()).toBe(true);
    });
  });
}
