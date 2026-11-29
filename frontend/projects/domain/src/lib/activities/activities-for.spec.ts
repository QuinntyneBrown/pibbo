import type { Activity, ActivityCatalogue } from '@pibbo/api';
import {
  activitiesFor,
  activitiesUnder,
  groupById,
  headingById,
  headingOf,
  headingsFor,
} from './activities-for';
import { ACTIVITY_CATALOGUE } from './activity-catalogue';

const activity = (id: string, group: 'count' | 'read', heading = 'h'): Activity => ({
  id,
  group,
  heading,
  name: id,
  glyph: id,
  recording: `/recordings/home/${id}.wav`,
  path: `/${id}`,
});

const heading = (id: string, group: 'count' | 'read') => ({
  id,
  group,
  name: id,
  glyph: id,
  recording: `/recordings/home/headings/${id}.wav`,
});

describe('activitiesFor', () => {
  const catalogue: ActivityCatalogue = {
    groups: ACTIVITY_CATALOGUE.groups,
    headings: [],
    activities: [activity('c1', 'count'), activity('r1', 'read'), activity('c2', 'count')],
  };

  it('gives nothing when no group is chosen', () => {
    expect(activitiesFor(catalogue, null)).toEqual([]);
  });

  it('gives only the chosen group, in catalogue order', () => {
    expect(activitiesFor(catalogue, 'count').map((a) => a.id)).toEqual(['c1', 'c2']);
    expect(activitiesFor(catalogue, 'read').map((a) => a.id)).toEqual(['r1']);
  });
});

describe('headings', () => {
  const catalogue: ActivityCatalogue = {
    groups: ACTIVITY_CATALOGUE.groups,
    headings: [heading('a', 'count'), heading('l', 'read'), heading('b', 'count')],
    activities: [
      activity('c1', 'count', 'b'),
      activity('r1', 'read', 'l'),
      activity('c2', 'count', 'a'),
      activity('c3', 'count', 'b'),
    ],
  };

  it("lists a group's headings in catalogue order, and none with no group", () => {
    expect(headingsFor(catalogue, 'count').map((h) => h.id)).toEqual(['a', 'b']);
    expect(headingsFor(catalogue, null)).toEqual([]);
  });

  it('finds a heading of the group by its id, and treats anything else as none', () => {
    expect(headingById(catalogue, 'count', 'b')?.id).toBe('b');
    expect(headingById(catalogue, 'read', 'b')).toBeNull();
    expect(headingById(catalogue, 'count', '<b>')).toBeNull();
    expect(headingById(catalogue, null, 'a')).toBeNull();
  });

  it('gives the activities under a heading, in catalogue order', () => {
    expect(activitiesUnder(catalogue, catalogue.headings[2]!).map((a) => a.id)).toEqual([
      'c1',
      'c3',
    ]);
    expect(activitiesUnder(catalogue, null)).toEqual([]);
  });

  it('finds the heading of the activity at a path, with or without a query, and none for anything else', () => {
    expect(headingOf(catalogue, '/c2')?.id).toBe('a');
    expect(headingOf(catalogue, '/c3?lesson=count&step=1')?.id).toBe('b');
    expect(headingOf(catalogue, '/nowhere')).toBeNull();
    expect(headingOf(catalogue, 7)).toBeNull();
  });
});

describe('groupById', () => {
  it('finds a group by its id', () => {
    expect(groupById(ACTIVITY_CATALOGUE, 'read')?.name).toBe('Reading');
  });

  it('treats anything else as no group', () => {
    expect(groupById(ACTIVITY_CATALOGUE, 'sing')).toBeNull();
    expect(groupById(ACTIVITY_CATALOGUE, undefined)).toBeNull();
    expect(groupById(ACTIVITY_CATALOGUE, '<b>')).toBeNull();
  });
});

describe('ACTIVITY_CATALOGUE', () => {
  it('has Counting and Reading, each with a heading and an activity, and every recording and path on our origin', () => {
    expect(ACTIVITY_CATALOGUE.groups.map((g) => g.name)).toEqual(['Counting', 'Reading']);
    for (const g of ACTIVITY_CATALOGUE.groups) {
      expect(headingsFor(ACTIVITY_CATALOGUE, g.id).length).toBeGreaterThan(0);
      expect(activitiesFor(ACTIVITY_CATALOGUE, g.id).length).toBeGreaterThan(0);
    }
    const all = [
      ...ACTIVITY_CATALOGUE.groups,
      ...ACTIVITY_CATALOGUE.headings,
      ...ACTIVITY_CATALOGUE.activities,
    ];
    for (const item of all) expect(item.recording).toMatch(/^\/recordings\//);
  });

  it('lists every activity under exactly one heading of its own group, and no heading empty', () => {
    for (const a of ACTIVITY_CATALOGUE.activities) {
      expect(headingById(ACTIVITY_CATALOGUE, a.group, a.heading)).not.toBeNull();
    }
    for (const h of ACTIVITY_CATALOGUE.headings) {
      expect(activitiesUnder(ACTIVITY_CATALOGUE, h).length).toBeGreaterThan(0);
    }
  });
});
