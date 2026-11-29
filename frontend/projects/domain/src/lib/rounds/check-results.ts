import type { Activity, CheckNextGame, CheckResultSection, GroupId, Instruction } from '@pibbo/api';
import type { CheckGameContent } from './check-game-content';
import { nextGame } from './next-game';

/** Reading first, as the mock lists them. */
const SECTIONS: readonly GroupId[] = ['read', 'count'];

/** What the child sees and hears after the last question (L2-023 #1). */
export interface CheckResults {
  readonly title: Instruction['text'];
  /** The earned pictures by subject; a subject with none is left out. */
  readonly sections: readonly CheckResultSection[];
  /** The one game suggested next, or none (L2-040). */
  readonly next: CheckNextGame | null;
  /** The title, the next game, then each earned name: the order shown. */
  readonly spoken: readonly string[];
}

/** The activities answered right, once each, in Home's order. */
export function earnedActivities(
  right: readonly string[],
  activities: readonly Activity[],
): Activity[] {
  return activities.filter((activity) => right.includes(activity.id));
}

/**
 * The results hold only what was earned and one next game: no score, count or miss goes in,
 * so none can be shown. With nothing earned there is no list and the child is thanked for
 * playing.
 */
export function checkResults(
  asked: readonly string[],
  right: readonly string[],
  activities: readonly Activity[],
  content: Pick<CheckGameContent, 'look' | 'played' | 'subjects' | 'practise' | 'ready'>,
): CheckResults {
  const earned = earnedActivities(right, activities);
  const sections = SECTIONS.map((group) => ({
    group,
    heading: content.subjects[group],
    pictures: earned.filter((activity) => activity.group === group),
  })).filter((section) => section.pictures.length > 0);
  const title = earned.length > 0 ? content.look : content.played;
  const suggested = nextGame(asked, right, activities);
  const lead = suggested ? content[suggested.kind] : null;
  return {
    title: title.text,
    sections,
    next: suggested && lead ? { lead: lead.text, activity: suggested.activity } : null,
    spoken: [
      title.recording,
      ...(suggested && lead ? [lead.recording, suggested.activity.recording] : []),
      ...sections.flatMap((section) => section.pictures.map((picture) => picture.recording)),
    ],
  };
}
