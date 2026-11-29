import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { ActivityHeading, GroupId } from '@pibbo/api';
import { Tap } from '../tap/tap';

/**
 * A group's headings on Home (`.switch--headings`, docs/mocks/pages/home, L2-043 #5): each a
 * glyph and a name; the chosen one is pressed, filled, outlined and ticked, and only its games
 * are shown.
 */
@Component({
  selector: 'pb-heading-switch',
  imports: [Tap],
  templateUrl: './heading-switch.html',
  styleUrl: './heading-switch.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HeadingSwitch {
  readonly group = input.required<GroupId>();
  readonly headings = input.required<readonly ActivityHeading[]>();
  readonly chosen = input<string | null>(null);
  readonly touched = output<ActivityHeading>();
}
