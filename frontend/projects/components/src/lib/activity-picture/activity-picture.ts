import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { Activity } from '@pibbo/api';
import { Stars } from '../stars/stars';
import { Tap } from '../tap/tap';

/** One activity on Home: its picture and name, opened by one touch. */
@Component({
  selector: 'pb-activity-picture',
  imports: [Tap, Stars],
  templateUrl: './activity-picture.html',
  styleUrl: './activity-picture.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActivityPicture {
  readonly activity = input.required<Activity>();
  /** Drawn as More, an arrow to the next screen of Home (ADR 0014). */
  readonly more = input(false);
  /** Offline and never opened: greyed with the no-network symbol; it does not open (L2-033). */
  readonly offline = input(false);
  /** The game's stars, 0 to 3, drawn under its name; null draws none, as for More (L2-042 #2). */
  readonly stars = input<number | null>(null);
  readonly touched = output<Activity>();
}
