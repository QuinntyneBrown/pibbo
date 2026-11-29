import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * The star pill (`.pill--stars`, docs/mocks/pages/home, L2-042 #4): a lit star and the total of
 * every star earned. A label, not a button: it takes no touch and says nothing, and a screen
 * reader hears "13 stars".
 */
@Component({
  selector: 'pb-star-pill',
  templateUrl: './star-pill.html',
  styleUrl: './star-pill.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StarPill {
  readonly total = input.required<number>();
}
