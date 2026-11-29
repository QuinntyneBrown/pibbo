import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * The child pill (`.pill--child`, docs/mocks/pages/home/named, L2-041): the initial of the name
 * a grown-up set, in a leaf circle, then the name as text. A label, not a button: it takes no
 * touch and says nothing, and a screen reader reads the name once.
 */
@Component({
  selector: 'pb-child-pill',
  templateUrl: './child-pill.html',
  styleUrl: './child-pill.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChildPill {
  readonly name = input.required<string>();
  /** The name's first letter, in upper case. */
  readonly initial = input.required<string>();
}
