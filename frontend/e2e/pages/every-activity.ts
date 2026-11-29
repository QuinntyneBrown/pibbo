import { expect, type Page } from '@playwright/test';
import { HomePage, type GroupName } from './home.page';

/** An activity as Home lists it. */
export interface Listed {
  readonly group: GroupName;
  readonly name: string;
  /** The heading it is under, touched before it shows (L2-043 #5). */
  readonly heading: string;
}

/** Every activity Home lists, heading by heading, read from Home itself (L2-024, L2-043). */
export async function everyActivity(page: Page): Promise<Listed[]> {
  const home = new HomePage(page);
  const listed: Listed[] = [];
  for (const group of ['Count', 'Read'] as const) {
    await home.open();
    await home.touch(home.group(group));
    await expect(home.headings.first()).toBeVisible();
    const headings = (await home.headings.allTextContents()).map((h) => h.replace(/\s+/g, ' '));
    for (const [i, heading] of (await home.headings.all()).entries()) {
      await home.touch(heading);
      await expect(heading).toHaveAttribute('aria-pressed', 'true');
      const name = (await home.activityGroupTitle.textContent())?.trim() ?? headings[i]!;
      await expect(home.activities.first()).toBeVisible();
      const names = (await home.activities.locator('.game-card__title').allTextContents()).map(
        (n) => n.trim(),
      );
      for (const activity of names) listed.push({ group, name: activity, heading: name });
    }
  }
  return listed;
}

/** Opens an activity from Home the way a child does. */
export async function openFromHome(page: Page, activity: Listed): Promise<void> {
  const home = new HomePage(page);
  await home.open();
  await home.touch(home.group(activity.group));
  await home.touch(home.heading(activity.heading));
  await home.touch(home.activity(activity.name));
  await expect(home.root).toHaveCount(0);
}

/** Touches the first few targets of the round shown, as a child might. */
export async function playALittle(page: Page, touches = 3): Promise<void> {
  const home = new HomePage(page);
  const targets = page.locator('main button:not([disabled])');
  for (let i = 0; i < touches; i++) {
    const count = await targets.count();
    if (count === 0) return;
    await home.touch(targets.nth(i % count));
    await page.clock.runFor(2000);
  }
}
