import type {
  Activity,
  ActivityCatalogue,
  ActivityGroup,
  ActivityHeading,
  GroupId,
} from '@pibbo/api';

/** The activities of a group, in catalogue order. */
export function activitiesFor(
  catalogue: ActivityCatalogue,
  group: GroupId | null,
): readonly Activity[] {
  if (group === null) return [];
  return catalogue.activities.filter((a) => a.group === group);
}

/** A group's headings on Home, in catalogue order (L2-043 #5, ADR 0044). */
export function headingsFor(
  catalogue: ActivityCatalogue,
  group: GroupId | null,
): readonly ActivityHeading[] {
  if (group === null) return [];
  return catalogue.headings.filter((h) => h.group === group);
}

/** The heading of `group` with this id, or null when the value names none (from a URL, say). */
export function headingById(
  catalogue: ActivityCatalogue,
  group: GroupId | null,
  id: unknown,
): ActivityHeading | null {
  return headingsFor(catalogue, group).find((h) => h.id === id) ?? null;
}

/**
 * The heading holding the activity whose route is `path` (with or without a query), or null for
 * anything else: Home presses it when the child comes back from that activity (L2-043 #6).
 */
export function headingOf(catalogue: ActivityCatalogue, path: unknown): ActivityHeading | null {
  if (typeof path !== 'string') return null;
  const route = path.split(/[?#]/)[0];
  const activity = catalogue.activities.find((a) => a.path === route);
  return (activity && catalogue.headings.find((h) => h.id === activity.heading)) ?? null;
}

/** The activities under a heading, in catalogue order: one screen of Home. */
export function activitiesUnder(
  catalogue: ActivityCatalogue,
  heading: ActivityHeading | null,
): readonly Activity[] {
  if (heading === null) return [];
  return catalogue.activities.filter((a) => a.group === heading.group && a.heading === heading.id);
}

/** The group with this id, or null when the value is not a group (from a URL, say). */
export function groupById(catalogue: ActivityCatalogue, id: unknown): ActivityGroup | null {
  return catalogue.groups.find((g) => g.id === id) ?? null;
}
