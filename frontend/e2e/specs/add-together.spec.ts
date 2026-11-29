// Traces to: L2-008, L2-025, ADR 0042
import { test, expect } from '../fixtures/test';
import { AddTogetherPage } from '../pages/add-together.page';

const HOME = [
  '/recordings/home/count.wav',
  '/recordings/home/headings/numbers.wav',
  '/recordings/home/add-together.wav',
];
const rec = (name: string) => `/recordings/count/${name}.wav`;
const number = (n: number) => `/recordings/numbers/${n}.wav`;
const upTo = (n: number) => Array.from({ length: n }, (_, i) => number(i + 1));

test.describe('Add together', () => {
  test('Given a new round, when it starts, then both players are shown by a symbol, never a name, each with their own + and −, the line is spoken and shown, and Done waits for a duck in each set', async ({
    page,
    spoken,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();

    await expect(add.players).toHaveCount(2);
    await expect(add.symbol('Star')).toHaveAttribute('aria-label', 'Star');
    await expect(add.symbol('Moon')).toHaveAttribute('aria-label', 'Moon');
    await expect(add.players.and(page.locator('[aria-current]'))).toHaveCount(0);
    await expect(add.instruction).toHaveText('Star and Moon, add ducks to the pond.');
    await expect(add.allControls).toHaveCount(4);
    for (const who of ['Star', 'Moon'] as const) {
      await expect(add.add(who)).toBeEnabled();
      await expect(add.takeAway(who)).toBeDisabled();
      await expect(add.controls(who)).toHaveAccessibleName(who);
    }
    await expect(add.action).toHaveText(/Done/);
    await expect(add.action).toBeDisabled();
    await expect(add.choices).toHaveCount(0);
    for (const target of [...(await add.allControls.all()), add.action]) {
      const box = (await target.boundingBox())!;
      expect(box.width).toBeGreaterThanOrEqual(60);
      expect(box.height).toBeGreaterThanOrEqual(60);
    }
    expect(await add.scrolls()).toBe(false);
    await expect.poll(() => spoken.recordings()).toEqual([...HOME, rec('star-and-moon-add-ducks')]);

    await add.addDucks('Star', 3);
    await expect(add.action).toBeDisabled();
    await add.addDucks('Moon', 1);
    await expect(add.action).toBeEnabled();
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, rec('star-and-moon-add-ducks'), ...upTo(3), number(1)]);
  });

  test("Given the star has added 3, when the moon's + and − are touched (a stray touch on the other panel), then only the moon's set changes, by one each touch, and nothing counts twice", async ({
    page,
    spoken,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();
    await add.addDucks('Star', 3);

    await add.touch(add.add('Moon'));

    await expect(add.ducks('Moon')).toHaveCount(1);
    await expect(add.ducks('Star')).toHaveCount(3);
    await expect(add.instruction).toHaveText('Star and Moon, add ducks to the pond.');

    await add.touch(add.takeAway('Moon'));

    await expect(add.ducks('Moon')).toHaveCount(0);
    await expect(add.ducks('Star')).toHaveCount(3);
    await expect(add.takeAway('Moon')).toBeDisabled();
    await expect(add.add('Star')).toBeEnabled();
    await expect(add.action).toBeDisabled();

    await add.touch(add.add('Star'));

    await expect(add.ducks('Star')).toHaveCount(4);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, rec('star-and-moon-add-ducks'), ...upTo(3), number(1), number(4)]);
  });

  test('Given either player touches + or −, when the set changes, then the sum shows both numbers at once and the set’s new number is said; + stops at 5, − at 0, and after Done no + or − is shown', async ({
    page,
    spoken,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();
    await expect(add.sum).toHaveText(/0 \+ 0 =\s*\?/);
    await expect(add.sum).toHaveAttribute('aria-live', 'polite');

    await add.addDucks('Moon', 2);
    await expect(add.sum).toHaveText(/0 \+ 2 =\s*\?/);
    await add.addDucks('Star', 5);
    await expect(add.sum).toHaveText(/5 \+ 2 =\s*\?/);
    await expect(add.add('Star')).toBeDisabled();
    await expect(add.add('Moon')).toBeEnabled();

    await add.touch(add.takeAway('Star'));
    await expect(add.sum).toHaveText(/4 \+ 2 =\s*\?/);
    await expect(add.ducks('Star')).toHaveCount(4);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, rec('star-and-moon-add-ducks'), ...upTo(2), ...upTo(5), number(4)]);

    const star = (await add.controls('Star').boundingBox())!;
    const moon = (await add.controls('Moon').boundingBox())!;
    const starPanel = (await add.player('Star').boundingBox())!;
    const moonPanel = (await add.player('Moon').boundingBox())!;
    expect(star.x + star.width).toBeLessThan(moon.x);
    expect(star.x).toBeLessThan(starPanel.x + starPanel.width);
    expect(moon.x + moon.width).toBeGreaterThan(moonPanel.x);
    expect(await add.scrolls()).toBe(false);

    await add.touch(add.action);

    await expect(add.allControls).toHaveCount(0);
    await expect(add.sum).toHaveText(/4 \+ 2 =\s*\?/);
    await expect(add.choices).toHaveCount(3);
    await expect(add.ducks('Star')).toHaveCount(4);
  });

  test('Given the star added 3 and the moon 4, when both sets are shown, then "How many altogether?" is spoken, 7 is among three choices, and a wrong 6 counts all the ducks aloud from 1 to 7 before the players choose again', async ({
    page,
    spoken,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();
    await add.addBoth(3, 4);

    await expect(add.instruction).toHaveText('How many altogether?');
    await expect(add.sum).toHaveText(/3 \+ 4 =\s*\?/);
    await expect(add.choices).toHaveCount(3);
    await expect(add.choice(7)).toHaveCount(1);
    await expect
      .poll(async () => (await spoken.recordings()).at(-1))
      .toBe(rec('how-many-altogether'));
    expect(await add.scrolls()).toBe(false);

    await add.touch(add.choice(6));
    await expect(add.answer).toHaveText('6');
    await add.touch(add.action);

    await expect(add.message).toHaveText('Count all the ducks together, one by one.');
    await expect(add.choice(7)).toBeDisabled();
    await expect(add.ducks('Star')).toHaveCount(3);
    await expect(add.ducks('Moon')).toHaveCount(4);
    await expect
      .poll(async () => (await spoken.recordings()).slice(-8))
      .toEqual([...upTo(7), rec('count-all-the-ducks')]);

    await add.touch(add.action);

    await expect(add.message).toHaveCount(0);
    await expect(add.answer).toHaveText('?');
    await expect(add.choice(7)).toBeEnabled();
  });

  test('Given the total is 7, when 7 is chosen and checked, then "3 and 4 make 7! Great teamwork." is spoken and shown, with no winner, loser or score, and Next starts a new round @critical', async ({
    page,
    spoken,
  }) => {
    const add = new AddTogetherPage(page);
    await add.openFromHome();
    await add.addBoth(3, 4);

    await add.touch(add.choice(7));
    await add.touch(add.action);

    await expect(add.message).toHaveText('3 and 4 make 7! Great teamwork.');
    await expect(add.answer).toHaveText('7');
    await expect(add.root).not.toContainText(/win|lose|score|points/i);
    await expect
      .poll(async () => (await spoken.recordings()).slice(-6))
      .toEqual([number(3), rec('and'), number(4), rec('make'), number(7), rec('great-teamwork')]);

    await add.touch(add.action);

    await expect(add.progress).toHaveAttribute('aria-valuenow', '1');
    await expect(add.ducks('Star')).toHaveCount(0);
    await expect(add.ducks('Moon')).toHaveCount(0);
    await expect(add.allControls).toHaveCount(4);
    await expect
      .poll(async () => (await spoken.recordings()).at(-1))
      .toBe(rec('star-and-moon-add-ducks'));
  });
});
