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
