import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { Activity } from '@pibbo/api';
import { ActivityPicture } from '../activity-picture/activity-picture';

/**
 * One heading's activities on Home: the heading's name, for a screen reader (the heading switch
 * shows it), and its activity pictures (L2-043 #5, ADR 0044).
 */
@Component({
  selector: 'pb-activity-grid',
  imports: [ActivityPicture],
  templateUrl: './activity-grid.html',
  styleUrl: './activity-grid.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActivityGrid {
  readonly title = input.required<string>();
  readonly activities = input.required<readonly Activity[]>();
  /** The activities that could not open offline: drawn greyed with the no-network symbol. */
  readonly offline = input<ReadonlySet<string>>(new Set());
  /** Each activity's stars, 0 to 3, by id; with none given, no stars are drawn (L2-042 #2). */
  readonly stars = input<Readonly<Record<string, number>> | null>(null);
  readonly touched = output<Activity>();
}
