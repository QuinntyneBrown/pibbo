import { ACTIVITY_CATALOGUE } from '../activities/activity-catalogue';
import { nextGame } from './next-game';

const { activities } = ACTIVITY_CATALOGUE;
const ids = activities.map((a) => a.id);

describe('nextGame', () => {
  it('suggests practising the first activity missed, in Home’s order', () => {
    const next = nextGame(
      ['rhyme-time', 'which-is-bigger', 'count-the-toys', 'words-and-pictures'],
      ['rhyme-time', 'count-the-toys'],
      activities,
    );

    expect(next).toEqual({ kind: 'practise', activity: activities[2] });
    expect(next?.activity.id).toBe('which-is-bigger');
  });

  it('suggests practising the first activity asked when nothing was answered right', () => {
    const next = nextGame(['rhyme-time', 'which-is-bigger', 'count-the-toys'], [], activities);

    expect(next?.kind).toBe('practise');
    expect(next?.activity.id).toBe('count-the-toys');
  });

  it('with nothing missed, suggests the first activity not asked, in Home’s order', () => {
    const asked = ['count-the-toys', 'which-is-bigger', 'rhyme-time'];
    const next = nextGame(asked, asked, activities);

    expect(next?.kind).toBe('ready');
    expect(next?.activity.id).toBe('count-and-write');
  });

  it('takes an activity asked twice and answered right once as earned, not missed', () => {
    // It is shown as an earned picture, so it is not offered to practise.
    const next = nextGame(
      ['skip-count', 'rhyme-time', 'skip-count'],
      ['skip-count', 'rhyme-time'],
      activities,
    );

    expect(next?.kind).toBe('ready');
  });

  it('suggests nothing when every activity was asked and answered right', () => {
    expect(nextGame(ids, ids, activities)).toBeNull();
  });

  it('ignores ids that are not activities', () => {
    const next = nextGame(['nope'], [], activities);

    expect(next).toEqual({ kind: 'ready', activity: activities[0] });
  });
});
