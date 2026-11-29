import {
  canCheckChoice,
  checkQuestionRound,
  chooseAnswer,
  isCheckOver,
  startCheckRound,
  type CheckRound,
} from './check-round';

const question = { answer: '7' };
const answer = (round: CheckRound, id: string) =>
  checkQuestionRound(chooseAnswer(round, id), question);

describe('CheckRound', () => {
  it('takes no Check until a choice is made', () => {
    const start = startCheckRound();

    expect(canCheckChoice(start)).toBe(false);
    expect(checkQuestionRound(start, question)).toBe(start);
    expect(canCheckChoice(chooseAnswer(start, '6'))).toBe(true);
  });

  it('is over, right, on a right answer, and no further touch changes it', () => {
    const right = answer(startCheckRound(), '7');

    expect(right.phase).toBe('right');
    expect(isCheckOver(right)).toBe(true);
    expect(chooseAnswer(right, '6')).toBe(right);
    expect(checkQuestionRound(right, question)).toBe(right);
  });

  it('is over, wrong, on a wrong answer, keeping the choice, and no further touch changes it (ADR 0039)', () => {
    const wrong = answer(startCheckRound(), '6');

    expect(wrong).toEqual({ phase: 'wrong', chosen: '6' });
    expect(isCheckOver(wrong)).toBe(true);
    expect(canCheckChoice(wrong)).toBe(false);
    expect(chooseAnswer(wrong, '7')).toBe(wrong);
    expect(checkQuestionRound(wrong, question)).toBe(wrong);
  });
});
