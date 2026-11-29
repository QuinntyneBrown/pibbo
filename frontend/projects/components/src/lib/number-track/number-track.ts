import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Tap } from '../tap/tap';

/** What a track cell shows and how it takes a touch. */
interface Cell {
  readonly n: number;
  readonly state: 'done' | 'next' | 'later' | 'target';
  readonly text: string;
  readonly label: string | null;
}

/**
 * The number track 1 to 20 (`.track`, docs/mocks/pages/count-and-write): done numbers are
 * filled, the next is ringed and is the only one that takes a touch, later ones are faint, and
 * the target is a dashed "?" that shows its numeral once something is written (ADR 0045).
 * While the child writes it is `small` and takes no touches.
 */
@Component({
  selector: 'pb-number-track',
  imports: [Tap],
  templateUrl: './number-track.html',
  styleUrl: './number-track.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NumberTrack {
  /** The number to write. */
  readonly target = input.required<number>();
  /** How many are counted: 1 to `reached` are done. */
  readonly reached = input.required<number>();
  /** The target shows its numeral, not "?". */
  readonly shown = input(false);
  /** The target is written and done. */
  readonly complete = input(false);
  /** Shrunk while the child writes: no number takes a touch. */
  readonly small = input(false);
  /** How long the track is. */
  readonly length = input(20);

  /** The number touched. */
  readonly touched = output<number>();

  protected readonly cells = computed<Cell[]>(() => {
    const target = this.target();
    const reached = this.reached();
    return Array.from({ length: this.length() }, (_, i): Cell => {
      const n = i + 1;
      if (n === target) {
        if (this.complete()) return { n, state: 'target', text: `${n}`, label: `${n}, written` };
        return this.shown()
          ? { n, state: 'target', text: `${n}`, label: `${n}, the number to write` }
          : { n, state: 'target', text: '?', label: 'The number to write' };
      }
      if (n <= reached) return { n, state: 'done', text: `${n}`, label: `${n}, counted` };
      if (n === reached + 1 && !this.small()) {
        return { n, state: 'next', text: `${n}`, label: `${n}, tap to count` };
      }
      return { n, state: 'later', text: `${n}`, label: null };
    });
  });
}
