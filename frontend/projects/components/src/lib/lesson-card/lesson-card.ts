import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { GroupId } from '@pibbo/api';
import { Pibbo } from '../pibbo/pibbo';
import { Tap } from '../tap/tap';

/** A step dot: done, the current one, or later. */
export type LessonDot = 'done' | 'now' | 'later';

/**
 * Today's lesson on Home (`.lesson-card`, docs/mocks/pages/home, L2-043): the greeting and the
 * lesson's title, one target that is spoken; a dot per step; Start or Keep going; and Pibbo where
 * there is room. Home decides what is said and where Start goes.
 */
@Component({
  selector: 'pb-lesson-card',
  imports: [Pibbo, Tap],
  templateUrl: './lesson-card.html',
  styleUrl: './lesson-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonCard {
  readonly group = input.required<GroupId>();
  /** "Today's lesson", with the child's name before it when one is set (L2-041). */
  readonly greeting = input.required<string>();
  readonly title = input.required<string>();
  /** Steps done, 0 to `total`. */
  readonly done = input.required<number>();
  readonly total = input.required<number>();
  /** "Start" or "Keep going". */
  readonly action = input.required<string>();
  /** The greeting and title were touched. */
  readonly heard = output<void>();
  /** Start or Keep going was touched. */
  readonly started = output<void>();

  protected readonly dots = computed<LessonDot[]>(() =>
    Array.from({ length: this.total() }, (_, i) =>
      i < this.done() ? 'done' : i === this.done() ? 'now' : 'later',
    ),
  );
}
