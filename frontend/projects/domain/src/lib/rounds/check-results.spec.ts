import { ACTIVITY_CATALOGUE } from '../activities/activity-catalogue';
import { CHECK_GAME } from './check-game-content';
import { checkResults, earnedActivities } from './check-results';

const { activities } = ACTIVITY_CATALOGUE;
const recording = (id: string) => `/recordings/home/${id}.wav`;

describe('earnedActivities', () => {
  it('gives each activity answered right once, in Home’s order', () => {
    const earned = earnedActivities(['rhyme-time', 'count-the-toys', 'rhyme-time'], activities);

    expect(earned.map((a) => a.id)).toEqual(['count-the-toys', 'rhyme-time']);
  });
});

describe('checkResults', () => {
  it('shows what was earned, reading first, and says the title, the next game and then each name', () => {
    const asked = ['which-is-bigger', 'rhyme-time'];
    const results = checkResults(asked, asked, activities, CHECK_GAME);

    expect(results.title).toBe('Look what you can do!');
    expect(results.sections.map((s) => s.heading)).toEqual(['Reading', 'Counting']);
    expect(results.next).toEqual({ lead: 'You’re ready for', activity: activities[0] });
    expect(results.spoken).toEqual([
      CHECK_GAME.look.recording,
      CHECK_GAME.ready.recording,
      recording('count-the-toys'),
      recording('rhyme-time'),
      recording('which-is-bigger'),
    ]);
  });

  it('ends the title with the child’s name, shown only: the recording is the same', () => {
    const asked = ['which-is-bigger'];
    const results = checkResults(asked, asked, activities, CHECK_GAME, 'Maya');

    expect(results.title).toBe('Look what you can do, Maya!');
    expect(results.spoken[0]).toBe(CHECK_GAME.look.recording);
  });

  it('keeps the title as it is with no name, and when nothing was earned', () => {
    expect(checkResults(['rhyme-time'], ['rhyme-time'], activities, CHECK_GAME, null).title).toBe(
      'Look what you can do!',
    );
    expect(checkResults(['rhyme-time'], [], activities, CHECK_GAME, 'Maya').title).toBe(
      'You played the check game!',
    );
  });

  it('leaves out a subject with nothing earned', () => {
    const results = checkResults(
      ['rhyme-time', 'which-is-bigger'],
      ['rhyme-time'],
      activities,
      CHECK_GAME,
    );

    expect(results.sections.map((s) => s.heading)).toEqual(['Reading']);
    expect(results.next?.lead).toBe('Let’s practise');
    expect(results.next?.activity.id).toBe('which-is-bigger');
  });

  it('has no list when nothing was earned, says the child played and suggests a game missed', () => {
    expect(checkResults(['rhyme-time'], [], activities, CHECK_GAME)).toEqual({
      title: 'You played the check game!',
      sections: [],
      next: { lead: 'Let’s practise', activity: activities.find((a) => a.id === 'rhyme-time') },
      spoken: [CHECK_GAME.played.recording, CHECK_GAME.practise.recording, recording('rhyme-time')],
    });
  });

  it('suggests nothing when every activity was asked and answered right', () => {
    const all = activities.map((a) => a.id);
    const results = checkResults(all, all, activities, CHECK_GAME);

    expect(results.next).toBeNull();
    expect(results.spoken).not.toContain(CHECK_GAME.ready.recording);
    expect(results.spoken).toHaveLength(1 + all.length);
  });
});
