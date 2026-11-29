// Traces to: L2-018, L2-025, L2-026
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { WordsAndPicturesPage } from '../pages/words-and-pictures.page';

const HOME = [
  '/recordings/home/read.wav',
  '/recordings/home/headings/words-and-sentences.wav',
  '/recordings/home/words-and-pictures.wav',
];
const ASK = '/recordings/read/by-the-sea-read-a-word.wav';
/** The cast: the mock's "by the sea" words that Sound it out already has. */
const WORDS = ['boat', 'ship', 'sun'];
/** The Dress-up box theme the repository owner added (ADR 0035). */
const DRESS_UP = ['hat', 'cap', 'cape', 'teddy'];
/** Seeds whose first round is each theme: the cast of the mocks, not a rule. */
const BY_THE_SEA = 7;
const DRESS_UP_BOX = 1;

test.use({ seed: BY_THE_SEA });

test.describe('Words and pictures: a round', () => {
  test('Given the child chooses Words and pictures, when the round is shown, then the words of one theme and their pictures are shown in a different order, and the instruction naming the theme is spoken and shown', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    expect(await round.wordTexts()).toEqual(WORDS);
    const pictures = await round.pictureWords();
    expect([...pictures].sort()).toEqual([...WORDS].sort());
    expect(pictures).not.toEqual(WORDS);
    await expect(round.word('ship')).toHaveAttribute('aria-label', 'ship');
    await expect(round.word('ship')).toHaveAttribute('aria-pressed', 'false');
    await expect(round.picture('ship')).toHaveAttribute('aria-label', 'Picture of a ship');
    await expect(round.picture('ship').locator('img')).toHaveAttribute('alt', '');
    await expect(round.instruction).toHaveText('By the sea! Read a word, then tap its picture.');
    await expect(page.locator('[role="timer"]')).toHaveCount(0);
    for (const target of [...(await round.words.all()), ...(await round.pictures.all())]) {
      const box = (await target.boundingBox())!;
      expect(box.width).toBeGreaterThanOrEqual(60);
      expect(box.height).toBeGreaterThanOrEqual(60);
    }
    expect(await round.scrolls()).toBe(false);
    await expect.poll(() => spoken.recordings()).toEqual([...HOME, ASK]);
  });

  test('Given a round, when the child touches replay, then the instruction is spoken again; when the grown-up touches leave, then Home returns with Read chosen', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    const home = new HomePage(page);
    await round.openFromHome();

    await round.touch(round.replay);
    await expect.poll(() => spoken.recordings()).toEqual([...HOME, ASK, ASK]);
    await round.touch(round.leave);

    await expect(home.group('Read')).toHaveAttribute('aria-pressed', 'true');
    await expect(home.activity('Words and pictures')).toBeVisible();
  });
});

const sound = (s: string) => `/recordings/sounds/${s}.wav`;
const said = (w: string) => `/recordings/words/${w}.wav`;

test.describe('Words and pictures: a word sounds out', () => {
  test('Given a round, when the child touches boat, then boat is held and its sounds are spoken in turn, never the letter names; when the child touches ship, then ship is held instead', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    await round.touch(round.word('boat'));
    await expect(round.word('boat')).toHaveAttribute('aria-pressed', 'true');
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, ASK, sound('b'), sound('oa'), sound('t')]);
    await round.touch(round.word('ship'));

    await expect(round.word('ship')).toHaveAttribute('aria-pressed', 'true');
    await expect(round.word('boat')).toHaveAttribute('aria-pressed', 'false');
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, ASK, ...['b', 'oa', 't', 'sh', 'i', 'p'].map(sound)]);
  });

  test('Given no word is held, when the child touches the picture of a sun, then "sun" is spoken and nothing is joined: a pair needs two touches', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    await round.touch(round.picture('sun'));

    await expect.poll(() => spoken.recordings()).toEqual([...HOME, ASK, said('sun')]);
    await expect(round.matched).toHaveCount(0);
    await expect(round.missed).toHaveCount(0);
  });
});

test.describe('Words and pictures: connecting', () => {
  test('Given boat is held, when the child touches the picture of a boat, then "boat" is spoken and the two are joined in the same colour, marked matched and take no more touches', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    await round.connect('boat', 'boat');

    await expect(round.word('boat')).toHaveClass(/pair--found-1/);
    await expect(round.picture('boat')).toHaveClass(/pair--found-1/);
    await expect(round.word('boat')).toHaveAttribute('aria-label', 'boat, matched');
    await expect(round.picture('boat')).toHaveAttribute('aria-label', 'Picture of a boat, matched');
    await expect(round.word('boat')).toBeDisabled();
    await expect(round.picture('boat')).toBeDisabled();
    await expect(round.status).toHaveText('boat and Picture of a boat matched. 1 of 3 pairs.');
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, ASK, sound('b'), sound('oa'), sound('t'), said('boat')]);
  });

  test('Given ship is held, when the child touches the picture of a sun, then "ship" and "sun" are spoken, the picture shakes, ship is let go and nothing is taken away; then ship and its picture join', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();
    await round.connect('boat', 'boat');

    await round.connect('ship', 'sun');

    await expect(round.picture('sun')).toHaveClass(/pair--miss/);
    await expect(round.word('ship')).toHaveAttribute('aria-pressed', 'false');
    await expect(round.matched).toHaveCount(2);
    await expect(round.status).toHaveText('ship and Picture of a sun. Try again.');
    await expect(round.message).toHaveCount(0);
    await expect
      .poll(async () => (await spoken.recordings()).slice(-2))
      .toEqual([said('ship'), said('sun')]);
    await page.clock.runFor(1000);
    await expect(round.missed).toHaveCount(0);

    await round.connect('ship', 'ship');

    await expect(round.word('ship')).toHaveClass(/pair--found-2/);
    await expect(round.picture('ship')).toHaveClass(/pair--found-2/);
    await expect.poll(async () => (await spoken.recordings()).at(-1)).toBe(said('ship'));
  });
});

const PRAISE = '/recordings/read/you-read-all-the-by-the-sea-words.wav';

test.describe('Words and pictures: praise and the next round', () => {
  test('Given a round, when every word is joined to its picture, then brief praise naming the theme is spoken and shown, and Next starts the next round @critical', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    for (const word of WORDS) await round.connect(word, word);

    await expect(round.matched).toHaveCount(6);
    await expect(round.message).toHaveText('You read all the by the sea words!');
    await expect(round.pibbo).toHaveClass(/pibbo--cheer/);
    await expect
      .poll(async () => (await spoken.recordings()).slice(-2))
      .toEqual([said('sun'), PRAISE]);
    await page.clock.runFor(1600);
    await expect(round.pibbo).not.toHaveClass(/pibbo--cheer/);

    await round.touch(round.action);

    await expect(round.progress).toHaveAttribute('aria-valuenow', '1');
    await expect(round.matched).toHaveCount(0);
    await expect(round.message).toHaveCount(0);
    // The next round's theme is the random source's to choose (ADR 0035).
    expect([WORDS, DRESS_UP]).toContainEqual(await round.wordTexts());
  });

  test('Given the fifth round is joined, when the child touches Next, then Home returns with Read chosen', async ({
    page,
  }) => {
    const round = new WordsAndPicturesPage(page);
    const home = new HomePage(page);
    await round.openFromHome();

    for (let played = 0; played < 5; played++) {
      await round.connectEvery();
      await round.touch(round.action);
    }

    await expect(home.group('Read')).toHaveAttribute('aria-pressed', 'true');
  });
});

test.describe('Words and pictures: with the sound off', () => {
  test.use({ sound: 'off' });

  test('Given the device is muted, when the child joins every pair, then the round completes and its praise is shown', async ({
    page,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    for (const word of WORDS) await round.connect(word, word);

    await expect(round.message).toHaveText('You read all the by the sea words!');
    await expect(round.action).toBeEnabled();
  });
});

test.describe('Words and pictures: reduced motion', () => {
  test.use({ reducedMotion: 'reduce' });

  test('Given reduced motion, when a picture is missed, then it does not move and is ringed, and the word is let go', async ({
    page,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    await round.connect('ship', 'sun');

    await expect(round.picture('sun')).toHaveClass(/pair--miss/);
    await expect(round.picture('sun')).toHaveCSS('animation-name', 'none');
    await expect(round.word('ship')).toHaveAttribute('aria-pressed', 'false');
  });
});

test.describe('Words and pictures: the Dress-up box theme', () => {
  test.use({ seed: DRESS_UP_BOX });

  test('Given the random source chooses Dress-up box, when the round is shown, then hat, cap, cape and teddy and their pictures are shown, and the instruction naming the theme is spoken and shown', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    expect(await round.wordTexts()).toEqual(DRESS_UP);
    const pictures = await round.pictureWords();
    expect([...pictures].sort()).toEqual([...DRESS_UP].sort());
    expect(pictures).not.toEqual(DRESS_UP);
    await expect(round.picture('teddy')).toHaveAttribute('aria-label', 'Picture of a teddy');
    await expect(round.picture('teddy').locator('img')).toHaveAttribute(
      'src',
      /\/pictures\/words\/teddy\.jpg$/,
    );
    await expect(round.instruction).toHaveText('Dress-up box! Read a word, then tap its picture.');
    for (const target of [...(await round.words.all()), ...(await round.pictures.all())]) {
      const box = (await target.boundingBox())!;
      expect(box.width).toBeGreaterThanOrEqual(60);
      expect(box.height).toBeGreaterThanOrEqual(60);
    }
    expect(await round.scrolls()).toBe(false);
    await expect
      .poll(() => spoken.recordings())
      .toEqual([...HOME, '/recordings/read/dress-up-box-read-a-word.wav']);
  });

  test('Given teddy is held, when the child touches its picture, then its sounds were spoken in turn and "teddy" is spoken as the two join; when every word is joined, then praise naming the theme is spoken and shown', async ({
    page,
    spoken,
  }) => {
    const round = new WordsAndPicturesPage(page);
    await round.openFromHome();

    await round.connect('teddy', 'teddy');
    await expect(round.word('teddy')).toHaveAttribute('aria-label', 'teddy, matched');
    await expect
      .poll(async () => (await spoken.recordings()).slice(-5))
      .toEqual([sound('t'), sound('e'), sound('dd'), sound('y'), said('teddy')]);
    for (const word of ['hat', 'cap', 'cape']) await round.connect(word, word);

    await expect(round.matched).toHaveCount(8);
    await expect(round.message).toHaveText('You read all the dress-up box words!');
    await expect
      .poll(async () => (await spoken.recordings()).at(-1))
      .toBe('/recordings/read/you-read-all-the-dress-up-box-words.wav');
  });
});
