import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import {
  ASSET_PRELOADER,
  AUDIO_PLAYER,
  CHILD_NAME_STORE,
  CLOCK,
  PROGRESS_STORE,
  RANDOM_SOURCE,
  type CheckChoice,
  type CheckNextGame,
} from '@pibbo/api';
import {
  AnswerBar,
  CheckQuestionView,
  EarnedPictures,
  RoundShell,
  type AnswerBarKind,
} from '@pibbo/components';
import {
  ACTIVITY_CATALOGUE,
  addActivities,
  CHECK_GAME,
  canCheckChoice,
  checkQuestionRound,
  checkResults,
  EARNED_KEY,
  CHECKED_ACTIVITIES,
  chooseAnswer,
  isCheckOver,
  makeQuestion,
  nextGame,
  planCheck,
  PRACTISED_KEY,
  LESSONS,
  readActivities,
  readStars,
  startCheckRound,
  STARS_KEY,
  type CheckResults,
} from '@pibbo/domain';
import { BrowserAssetPreloader } from '../../browser/browser-asset-preloader';
import { BrowserChildNameStore } from '../../browser/browser-child-name-store';

/** Praise lasts no more than this (L2-026 #3). */
const PRAISE_MS = 1500;

/**
 * The check game (docs/mocks/pages/progress-check): a few mixed questions, then what the
 * child can do. Orchestrates recordings; every rule is in `@pibbo/domain` (ADR 0027).
 */
@Component({
  selector: 'pb-check-game',
  imports: [RoundShell, CheckQuestionView, AnswerBar, EarnedPictures],
  templateUrl: './check-game.html',
  styleUrl: './check-game.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Scoped to the game: its fetches end when the child leaves.
  providers: [
    { provide: ASSET_PRELOADER, useClass: BrowserAssetPreloader },
    { provide: CHILD_NAME_STORE, useClass: BrowserChildNameStore },
  ],
})
export class CheckGame {
  private readonly audio = inject(AUDIO_PLAYER);
  private readonly clock = inject(CLOCK);
  private readonly random = inject(RANDOM_SOURCE);
  private readonly router = inject(Router);
  /** The child's name a grown-up set, for the results' title, shown only (L2-041 #4). */
  private readonly childName = inject(CHILD_NAME_STORE).read();
  private readonly preloader = inject(ASSET_PRELOADER);
  private readonly progress = inject(PROGRESS_STORE);

  protected readonly questions = planCheck(
    this.random,
    CHECK_GAME,
    readActivities(this.progress.read(PRACTISED_KEY), CHECKED_ACTIVITIES),
    CHECKED_ACTIVITIES,
  ).map((activity) => makeQuestion(this.random, activity));
  /** Each game's stars, read once: shown on the results, never earned or taken here (L2-042 #5). */
  protected readonly stars = readStars(
    this.progress.read(STARS_KEY),
    ACTIVITY_CATALOGUE.activities.map((a) => a.id),
    LESSONS.map((l) => l.id),
  ).games;
  /** Which question is asked. */
  protected readonly at = signal(0);
  protected readonly question = computed(() => this.questions[this.at()]!);
  protected readonly round = signal(startCheckRound());
  protected readonly over = computed(() => isCheckOver(this.round()));

  /** The activities answered right: all that is carried from one question to the next. */
  private readonly earned: string[] = [];
  /** Set once the last question is over. */
  protected readonly results = signal<CheckResults | null>(null);

  protected readonly praising = signal(false);
  private endPraise: (() => void) | null = null;
  protected readonly mood = computed(() =>
    this.praising() ? 'cheer' : this.round().phase === 'wrong' ? 'oh' : 'rest',
  );
  protected readonly bar = computed<{ kind: AnswerBarKind; message: string; ready: boolean }>(
    () => {
      switch (this.round().phase) {
        case 'right':
          return { kind: 'right', message: CHECK_GAME.praise.text, ready: true };
        case 'wrong':
          // The lilac bar with Next: the effort is praised and the check moves on (ADR 0039).
          return { kind: 'model', message: CHECK_GAME.goodTry.text, ready: true };
        default:
          return { kind: 'check', message: '', ready: canCheckChoice(this.round()) };
      }
    },
  );

  constructor() {
    this.preloader.preload([CHECK_GAME.praise.recording, CHECK_GAME.goodTry.recording]);
    this.fetch(0);
    this.fetch(1);
    // It rests: sound stops while the tab is hidden, and nothing resumes until a touch.
    const document = inject(DOCUMENT);
    const rest = () => {
      if (document.visibilityState === 'hidden') this.audio.stop();
    };
    document.addEventListener('visibilitychange', rest);
    inject(DestroyRef).onDestroy(() => {
      document.removeEventListener('visibilitychange', rest);
      this.endPraise?.();
      this.audio.stop();
    });
    this.replay();
  }

  protected replay(): void {
    void this.say(this.question().spoken);
  }

  /** The choice is pressed; a numeral or a picture is said, a word to read is not. */
  protected choose(id: string): void {
    if (this.round().phase !== 'choosing') return;
    this.round.set(chooseAnswer(this.round(), id));
    const choice: CheckChoice | undefined = this.question().choices.find((c) => c.id === id);
    if (choice?.recording) void this.audio.play(choice.recording);
    else this.audio.stop();
  }

  /** Check while choosing; Next once the question is over. */
  protected action(): void {
    if (this.over()) this.next();
    else this.check();
  }

  /** The right choice is praised; a wrong one is praised for the effort, and the check goes on. */
  private check(): void {
    if (!canCheckChoice(this.round())) return;
    const question = this.question();
    const round = checkQuestionRound(this.round(), question);
    this.round.set(round);
    if (round.phase === 'wrong') void this.audio.play(CHECK_GAME.goodTry.recording);
    else {
      this.earned.push(question.activity);
      // Brief praise that never blocks Next: it ends itself after at most 1.5 s.
      this.praising.set(true);
      this.endPraise?.();
      this.endPraise = this.clock.after(PRAISE_MS, () => this.stopPraise());
      void this.audio.play(CHECK_GAME.praise.recording);
    }
  }

  private stopPraise(): void {
    this.endPraise?.();
    this.endPraise = null;
    this.praising.set(false);
  }

  /** An earned picture says its name. */
  protected hear(recording: string): void {
    void this.audio.play(recording);
  }

  /** What the child can do, spoken and shown. */
  private finish(): void {
    const results = checkResults(
      this.questions.map((question) => question.activity),
      this.earned,
      ACTIVITY_CATALOGUE.activities,
      CHECK_GAME,
      this.childName,
    );
    this.results.set(results);
    this.keep();
    void this.sayResults(results.spoken);
  }

  /** Saved on this device only: the ids of what was ever earned, and nothing else. */
  private keep(): void {
    const kept = this.progress.read(EARNED_KEY);
    this.progress.write(EARNED_KEY, addActivities(kept, this.earned, CHECKED_ACTIVITIES));
  }

  /** The title and each name in turn, until a touch or leaving stops them. */
  private async sayResults(recordings: readonly string[]): Promise<void> {
    for (const recording of recordings) {
      if ((await this.audio.play(recording)) === 'stopped') return;
    }
  }

  /** The next question; after the last, the results. */
  private next(): void {
    this.stopPraise();
    if (this.at() + 1 >= this.questions.length) {
      this.finish();
      return;
    }
    this.at.update((at) => at + 1);
    this.round.set(startCheckRound());
    this.fetch(this.at() + 1);
    this.replay();
  }

  /**
   * Try it opens the suggested game (L2-040 #4). It counts as practised, as if opened from
   * Home, so a later check can ask about it.
   */
  protected tryIt(next: CheckNextGame): void {
    this.audio.stop();
    const kept = this.progress.read(PRACTISED_KEY);
    this.progress.write(PRACTISED_KEY, addActivities(kept, [next.activity.id], CHECKED_ACTIVITIES));
    void this.router.navigate([next.activity.path]);
  }

  protected leave(): void {
    this.audio.stop();
    void this.router.navigate(['/']);
  }

  /** A question's assets; past the last, what the results will say. */
  private fetch(at: number): void {
    this.preloader.preload(this.questions[at]?.assets ?? this.resultRecordings());
  }

  private resultRecordings(): string[] {
    const asked = this.questions.map((question) => question.activity);
    const { activities } = ACTIVITY_CATALOGUE;
    // The game suggested is one asked or, with none missed, the one this would give.
    const ready = nextGame(asked, asked, activities)?.activity;
    return [
      CHECK_GAME.look.recording,
      CHECK_GAME.played.recording,
      CHECK_GAME.practise.recording,
      CHECK_GAME.ready.recording,
      ...activities
        .filter((activity) => asked.includes(activity.id) || activity === ready)
        .map((activity) => activity.recording),
    ];
  }

  /** The recordings in turn, until a newer sound or step stops them. */
  private async say(recordings: readonly string[]): Promise<void> {
    const at = this.at();
    const round = this.round();
    for (const recording of recordings) {
      const heard = await this.audio.play(recording);
      if (heard === 'stopped' || this.at() !== at || this.round() !== round) return;
    }
  }
}
