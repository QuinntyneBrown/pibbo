import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { BrowserAssetPreloader } from '../../browser/browser-asset-preloader';
import {
  type Stroke,
  ASSET_PRELOADER,
  AUDIO_PLAYER,
  CLOCK,
  RANDOM_SOURCE,
  type Instruction,
  ACTIVITY_EXIT,
  WRITE_PAD,
} from '@pibbo/api';
import {
  AnswerBar,
  DigitPad,
  NumberTrack,
  RoundShell,
  WritePad,
  type AnswerBarKind,
} from '@pibbo/components';
import {
  addStroke,
  checkNumeral,
  clearDigits,
  clearStrokes,
  numeralOutline,
  usePad,
  countNumber,
  digitsOf,
  hasWriting,
  hintDone,
  COUNT_AND_WRITE,
  numberRecording,
  startCountAndWriteRound,
  targetShown,
  useKeys,
  writeDigit,
  TRACK_LENGTH,
  type CountAndWriteRound,
  contentAssets,
  numberRecordings,
} from '@pibbo/domain';

/** Praise lasts no more than this (L2-026 #3). */
const PRAISE_MS = 1500;

/** Each key Pibbo touches in a hint stays lit at least this long, so it is seen even muted. */
const HINT_STEP_MS = 700;

/**
 * Count and write to 20 (docs/mocks/pages/count-and-write): the child counts along the number
 * track to the number before the target, then writes the target (ADR 0045). Orchestrates
 * recordings and timers; every rule is in `@pibbo/domain`.
 */
@Component({
  selector: 'pb-count-and-write',
  imports: [RoundShell, NumberTrack, WritePad, DigitPad, AnswerBar],
  templateUrl: './count-and-write.html',
  styleUrl: './count-and-write.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Scoped to the activity: its fetches end when the child leaves.
  providers: [{ provide: ASSET_PRELOADER, useClass: BrowserAssetPreloader }],
})
export class CountAndWrite {
  private readonly audio = inject(AUDIO_PLAYER);
  private readonly clock = inject(CLOCK);
  private readonly random = inject(RANDOM_SOURCE);
  private readonly exit = inject(ACTIVITY_EXIT);

  protected readonly content = COUNT_AND_WRITE;
  protected readonly trackLength = TRACK_LENGTH;
  protected readonly space = WRITE_PAD;
  protected readonly round = signal(startCountAndWriteRound(this.random, COUNT_AND_WRITE));
  /** Rounds finished in this play. */
  protected readonly done = signal(0);
  protected readonly praising = signal(false);
  /** The number key Pibbo is touching in a hint. */
  protected readonly lit = signal<number | null>(null);
  private endPraise: (() => void) | null = null;
  private endHold: (() => void) | null = null;

  protected readonly shown = computed(() => targetShown(this.round()));
  protected readonly outline = computed(() => numeralOutline(this.round().target));
  /** What Pibbo asks: the next number while counting, then the target to write. */
  protected readonly instruction = computed<Instruction>(() => {
    const round = this.round();
    const ask = round.phase === 'counting' ? COUNT_AND_WRITE.count : COUNT_AND_WRITE.write;
    const n = round.phase === 'counting' ? round.reached + 1 : round.target;
    return { ...ask, text: `${ask.text} ${n}.` };
  });
  protected readonly mood = computed(() =>
    this.praising()
      ? 'cheer'
      : this.round().wrong > 0 && this.round().phase !== 'right'
        ? 'oh'
        : 'rest',
  );
  protected readonly bar = computed<{ kind: AnswerBarKind; message: string; ready: boolean }>(
    () => {
      const round = this.round();
      switch (round.phase) {
        case 'right':
          return {
            kind: 'right',
            message: `${round.target}! ${COUNT_AND_WRITE.praise.text}`,
            ready: true,
          };
        case 'modelled':
          return {
            kind: 'model',
            message: `${COUNT_AND_WRITE.model.text} ${round.target}.`,
            ready: true,
          };
        case 'hinting':
          return { kind: 'hint', message: COUNT_AND_WRITE.hint.text, ready: false };
        default:
          return round.wrong > 0
            ? { kind: 'hint', message: this.retryText(round), ready: hasWriting(round) }
            : { kind: 'check', message: '', ready: hasWriting(round) };
      }
    },
  );

  constructor() {
    // Every recording a round can play is fetched before the first touch (L2-032 #3).
    inject(ASSET_PRELOADER).preload([
      ...contentAssets(COUNT_AND_WRITE),
      ...numberRecordings(0, TRACK_LENGTH),
    ]);
    // It rests: sound stops while the tab is hidden, and nothing resumes until a touch.
    const document = inject(DOCUMENT);
    const rest = () => {
      if (document.visibilityState === 'hidden') this.audio.stop();
    };
    document.addEventListener('visibilitychange', rest);
    inject(DestroyRef).onDestroy(() => {
      document.removeEventListener('visibilitychange', rest);
      this.endPraise?.();
      this.endHold?.();
      this.audio.stop();
    });
    void this.ask();
  }

  /** Says the instruction: its words, then the number it names. */
  private async ask(): Promise<void> {
    const round = this.round();
    const played = await this.audio.play(this.instruction().recording);
    if (played !== 'stopped' && this.round() === round) {
      const n = round.phase === 'counting' ? round.reached + 1 : round.target;
      void this.audio.play(numberRecording(n));
    }
  }

  /** One touch, one number; the number before the target is followed by the ask to write. */
  protected async countNumber(n: number): Promise<void> {
    const { round, spoken } = countNumber(this.round(), n);
    if (spoken === null) return;
    this.round.set(round);
    const outcome = await this.audio.play(numberRecording(spoken));
    if (round.phase === 'writing' && outcome !== 'stopped' && this.round() === round) {
      void this.ask();
    }
  }

  /** A finger lifted from the pad: its stroke is kept. */
  protected addStroke(stroke: Stroke): void {
    this.round.set(addStroke(this.round(), stroke));
  }

  protected clearStrokes(): void {
    this.round.set(clearStrokes(this.round()));
  }

  /** The number keys take the pad's place (the tap-only fallback), and back. */
  protected useKeys(): void {
    this.round.set(useKeys(this.round()));
  }

  protected usePad(): void {
    this.round.set(usePad(this.round()));
  }

  protected writeDigit(digit: number): void {
    const { round, spoken } = writeDigit(this.round(), digit);
    if (spoken === null) return;
    this.round.set(round);
    void this.audio.play(numberRecording(spoken));
  }

  protected clearDigits(): void {
    this.round.set(clearDigits(this.round()));
  }

  /** Check while writing; Next once the round is done. */
  protected action(): void {
    const phase = this.round().phase;
    if (phase === 'right' || phase === 'modelled') this.next();
    else this.check();
  }

  private retryText(round: CountAndWriteRound): string {
    return round.mode === 'pad' ? COUNT_AND_WRITE.retry.text : COUNT_AND_WRITE.hint.text;
  }

  private check(): void {
    const { round, outcome } = checkNumeral(this.round());
    if (outcome === null) return;
    this.round.set(round);
    if (outcome === 'right') void this.praise(round);
    else if (outcome === 'hint') void this.showHow();
    else
      void this.audio.play(COUNT_AND_WRITE.model.recording).then((played) => {
        if (played !== 'stopped' && this.round() === round) {
          void this.audio.play(numberRecording(round.target));
        }
      });
  }

  /**
   * After a wrong numeral (L2-004 #3, #5): on the pad Pibbo asks the child to follow the dots;
   * on the keys the boxes are clear and Pibbo lights each right key in turn and says it, then
   * the child writes again. Any newer sound ends it.
   */
  private async showHow(): Promise<void> {
    const round = this.round();
    if (round.mode === 'pad') {
      void this.audio.play(COUNT_AND_WRITE.retry.recording);
      return;
    }
    let outcome = await this.audio.play(COUNT_AND_WRITE.hint.recording);
    for (const digit of digitsOf(round.target)) {
      if (outcome === 'stopped' || this.round() !== round) break;
      this.lit.set(digit);
      [outcome] = await Promise.all([this.audio.play(numberRecording(digit)), this.hold()]);
    }
    this.lit.set(null);
    if (this.round() !== round) return;
    this.round.set(hintDone(round));
    if (outcome !== 'stopped') void this.ask();
  }

  /** The number is said, then brief praise that never blocks Next: it ends after 1.5 s. */
  private async praise(round: CountAndWriteRound): Promise<void> {
    this.praising.set(true);
    this.endPraise?.();
    this.endPraise = this.clock.after(PRAISE_MS, () => this.stopPraise());
    const said = await this.audio.play(numberRecording(round.target));
    if (said !== 'stopped' && this.round() === round) {
      void this.audio.play(COUNT_AND_WRITE.praise.recording);
    }
  }

  /** Waits `HINT_STEP_MS` on the injected clock. */
  private hold(): Promise<void> {
    return new Promise((resolve) => {
      this.endHold?.();
      this.endHold = this.clock.after(HINT_STEP_MS, () => {
        this.endHold = null;
        resolve();
      });
    });
  }

  private stopPraise(): void {
    this.endPraise?.();
    this.endPraise = null;
    this.praising.set(false);
  }

  private next(): void {
    this.stopPraise();
    this.lit.set(null);
    const done = this.done() + 1;
    if (done >= COUNT_AND_WRITE.roundsPerPlay) {
      this.finish();
      return;
    }
    this.done.set(done);
    this.round.set(startCountAndWriteRound(this.random, COUNT_AND_WRITE));
    void this.ask();
  }

  protected replay(): void {
    void this.ask();
  }

  protected leave(): void {
    this.audio.stop();
    this.exit.leave('count');
  }

  /** After the last round: Home, or back to the lesson's path (ADR 0026). */
  protected finish(): void {
    this.audio.stop();
    this.exit.finish('count');
  }
}
