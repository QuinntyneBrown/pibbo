// Traces to: L2-041
import { test, expect } from '../fixtures/test';
import { HomePage } from '../pages/home.page';
import { GrownUpPage } from '../pages/grown-up.page';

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
