// Traces to: L2-003, L2-004, L2-025, L2-026
import { test, expect } from '../fixtures/test';
import { CountAndWritePage } from '../pages/count-and-write.page';

const HOME = ['/recordings/home/count.wav', '/recordings/home/count-and-write.wav'];
const COUNT_ALONG = '/recordings/count/count-along.wav';
const WHAT_NEXT = '/recordings/count/what-comes-next.wav';
const number = (n: number) => `/recordings/numbers/${n}.wav`;
const oneTo = (n: number) => Array.from({ length: n }, (_, i) => number(i + 1));

/** Seeds whose first round's target is 14, 7 and 2 (ADR 0045: targets 2 to 20). */
const TARGET_14 = 17;

interface Box {
  x: number;
  y: number;
  width: number;
  height: number;
}

function overlap(a: Box, b: Box): boolean {
  return a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;
}

test.describe('Count and write: count along the number track', () => {
  test.use({ seed: TARGET_14, viewport: { width: 360, height: 640 } });

  test('Given a round whose target is 14 on a 360 x 640 px viewport, when it is shown, then the track 1 to 20 is visible without scrolling in five columns, each at least 60 x 60 px, 1 next, 14 the target "?", and "Count along! Tap 1." is shown and spoken', async ({
    page,
    spoken,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();

    await expect(count.title).toHaveText('Count and write to 20');
    await expect(count.cells).toHaveCount(20);
    await expect(count.track).toHaveAttribute('aria-label', 'The number track, 1 to 20');
    const boxes = await count.boxes(count.cells);
    for (const b of boxes) {
      expect(b.width).toBeGreaterThanOrEqual(60);
      expect(b.height).toBeGreaterThanOrEqual(60);
    }
    for (let i = 0; i < boxes.length; i++) {
      for (let j = i + 1; j < boxes.length; j++) {
        expect(overlap(boxes[i]!, boxes[j]!)).toBe(false);
      }
    }
    expect(new Set(boxes.map((b) => Math.round(b.x))).size).toBe(5);
    for (let n = 1; n <= 20; n++) expect(await count.inView(count.cell(n))).toBe(true);
    expect(await count.scrolls()).toBe(false);
    await expect(count.next).toHaveCount(1);
    await expect(count.cell(1)).toHaveClass(/track__cell--next/);
    await expect(count.cell(1)).toBeEnabled();
    await expect(count.cell(1)).toHaveAccessibleName('1, tap to count');
    await expect(count.later).toHaveCount(18);
    await expect(count.cell(14)).toHaveClass(/track__cell--target/);
    await expect(count.cell(14)).toHaveText('?');
    await expect(count.cell(14)).toHaveAccessibleName('The number to write');
    for (const n of [2, 13, 14, 15, 20]) await expect(count.cell(n)).toBeDisabled();
    await expect(count.instruction).toHaveText('Count along! Tap 1.');
    await expect(count.instructionPicture).toBeVisible();
    await expect.poll(() => spoken.recordings()).toEqual([...HOME, COUNT_ALONG, number(1)]);
  });

  test('Given 1 to 6 counted, when the child touches 7, then "seven" is spoken, 7 is done, 8 is next and the prompt shows "Count along! Tap 8."; a done, later or target number changes nothing', async ({
    page,
    spoken,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();
    for (let n = 1; n <= 6; n++) await count.touch(count.cell(n));
    await expect(count.instruction).toHaveText('Count along! Tap 7.');

    await count.touch(count.cell(7));

    await expect(count.cell(7)).toHaveClass(/track__cell--done/);
    await expect(count.cell(7)).toHaveAccessibleName('7, counted');
    await expect(count.cell(8)).toHaveClass(/track__cell--next/);
    await expect(count.instruction).toHaveText('Count along! Tap 8.');
    for (const n of [3, 12, 14]) await count.cell(n).click({ force: true });
    await expect(count.done).toHaveCount(7);
    await expect(count.cell(8)).toHaveClass(/track__cell--next/);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, COUNT_ALONG, number(1), ...oneTo(7)]);
  });

  test('Given 1 to 13 counted, when the count reaches 13, then "thirteen" is spoken, then "What comes next? Write 14." is shown and spoken, and the track takes no more touches', async ({
    page,
    spoken,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();

    for (let n = 1; n <= 13; n++) await count.touch(count.cell(n));

    await expect(count.instruction).toHaveText('What comes next? Write 14.');
    await expect(count.next).toHaveCount(0);
    for (let n = 1; n <= 20; n++) await expect(count.cell(n)).toBeDisabled();
    await expect(count.track).toHaveClass(/track--small/);
    expect(await count.scrolls()).toBe(false);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, COUNT_ALONG, number(1), ...oneTo(13), WHAT_NEXT, number(14)]);
  });
});

test.describe('Count and write: the write pad', () => {
  test.use({ seed: TARGET_14, viewport: { width: 360, height: 640 } });

  test('Given 1 to 13 counted on a 360 x 640 px viewport, when the child is asked to write, then the write pad shows 14 dotted on its baseline and takes strokes, and nothing scrolls', async ({
    page,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();
    await expect(count.writePad).toBeHidden();

    await count.countAlong();

    await expect(count.writePad).toBeVisible();
    await expect(count.guide).toHaveCount(1);
    await expect(count.surface).toHaveAccessibleName('Write 14 here');
    await expect(count.padClear).toBeHidden();
    for (const target of [count.surface, count.useKeys, count.action]) {
      expect(await count.inView(target)).toBe(true);
    }
    const keys = (await count.useKeys.boundingBox())!;
    expect(keys.width).toBeGreaterThanOrEqual(60);
    expect(keys.height).toBeGreaterThanOrEqual(60);
    expect(await count.scrolls()).toBe(false);
  });

  test('Given the child is writing 14, when they draw on the pad, then each stroke is shown, the target cell shows 14, a Clear pill appears and Check takes a touch; Clear removes every stroke', async ({
    page,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();
    await count.countAlong();
    await expect(count.action).toBeDisabled();

    await count.trace();

    await expect(count.ink).toHaveCount(3);
    await expect(count.cell(14)).toHaveText('14');
    await expect(count.cell(14)).toHaveClass(/track__cell--written/);
    await expect(count.cell(14)).toHaveAccessibleName('14, the number to write');
    await expect(count.padClear).toBeVisible();
    await expect(count.padClear).toHaveText('Clear');
    const clear = (await count.padClear.boundingBox())!;
    expect(clear.height).toBeGreaterThanOrEqual(60);
    await expect(count.surface).toHaveAccessibleName('Write 14 here, 3 strokes');
    await expect(count.action).toBeEnabled();
    expect(await count.scrolls()).toBe(false);

    await count.touch(count.padClear);

    await expect(count.ink).toHaveCount(0);
    await expect(count.cell(14)).toHaveText('?');
    await expect(count.padClear).toBeHidden();
    await expect(count.action).toBeDisabled();
  });
});

test.describe('Count and write: the pad beside the track', () => {
  test.use({ seed: TARGET_14, viewport: { width: 1280, height: 720 } });

  test('Given a width of 64rem or more, when the round is shown, then the track and the write pad sit side by side, the pad dimmed and taking no strokes until the writing', async ({
    page,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();

    await expect(count.writePad).toBeVisible();
    await expect(count.writePad).toHaveAttribute('aria-disabled', 'true');
    await expect(count.useKeys).toBeDisabled();
    const track = (await count.track.boundingBox())!;
    const pad = (await count.writePad.boundingBox())!;
    expect(pad.x).toBeGreaterThanOrEqual(track.x + track.width);
    await count.draw([
      [
        [60, 30],
        [140, 90],
      ],
    ]);
    await expect(count.ink).toHaveCount(0);
    expect(await count.scrolls()).toBe(false);

    await count.countAlong();

    await expect(count.writePad).not.toHaveAttribute('aria-disabled', 'true');
    await count.trace();
    await expect(count.ink).toHaveCount(3);
    expect(await count.scrolls()).toBe(false);
  });
});

test.describe('Count and write: one finger at a time', () => {
  test.use({ seed: TARGET_14, viewport: { width: 412, height: 839 }, hasTouch: true });

  test('Given a finger already drawing, when a second finger or a resting palm touches the pad, then it draws nothing', async ({
    page,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();
    await count.countAlong();

    await count.touchDraw([
      { from: [70, 30], to: [70, 95] },
      { from: [130, 30], to: [130, 95] },
    ]);
    await expect(count.ink).toHaveCount(1);

    await count.touchDraw([{ from: [40, 40], to: [160, 80], radius: 80 }]);
    await expect(count.ink).toHaveCount(1);

    await count.touchDraw([{ from: [130, 30], to: [130, 95] }]);
    await expect(count.ink).toHaveCount(2);
  });
});

test.describe('Count and write: the number keys, a tap-only fallback', () => {
  test.use({ seed: TARGET_14 });

  test('Given the child is writing, when they touch the number keys button, then the keys replace the pad: each key says its digit and fills the next box, a third is ignored, Clear empties the boxes and the pencil goes back to the pad', async ({
    page,
    spoken,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();
    await count.countAlong();
    await expect(count.useKeys).toHaveAccessibleName('Use number keys');

    await count.openKeys();

    await expect(count.writePad).toHaveCount(0);
    await expect(count.keys).toHaveCount(10);
    for (const b of await count.boxes(count.keys)) {
      expect(b.width).toBeGreaterThanOrEqual(60);
      expect(b.height).toBeGreaterThanOrEqual(60);
    }
    expect(await count.scrolls()).toBe(false);
    await count.write('147');
    await expect(count.filledSlots).toHaveText(['1', '4']);
    await expect(count.written).toHaveAttribute('aria-label', 'You wrote 14');
    await expect(count.cell(14)).toHaveText('14');
    await expect
      .poll(async () => (await spoken.recordings()).slice(-2))
      .toEqual([number(1), number(4)]);
    await count.touch(count.clear);
    await expect(count.filledSlots).toHaveCount(0);
    await expect(count.action).toBeDisabled();

    await expect(count.usePad).toHaveAccessibleName('Write with your finger');
    await count.touch(count.usePad);

    await expect(count.pad).toHaveCount(0);
    await expect(count.writePad).toBeVisible();
    await count.trace();
    await expect(count.action).toBeEnabled();
  });

  test('Given only a keyboard, when the child plays a round, then they count along the track and write the numeral with the number keys', async ({
    page,
  }) => {
    const count = new CountAndWritePage(page);
    await count.openFromHome();

    for (let n = 1; n <= 13; n++) {
      await expect(count.cell(n)).toBeEnabled();
      await count.cell(n).press('Enter');
    }
    await expect(count.useKeys).toBeEnabled();
    await count.useKeys.press('Enter');
    await count.key(1).press('Enter');
    await count.key(4).press('Enter');
    await expect(count.action).toBeEnabled();
    await count.action.press('Enter');

    await expect(count.answerBar).toHaveClass(/answer-bar--right/);
  });
});
