import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { PibboMood } from '@pibbo/api';
import { Pibbo } from '../pibbo/pibbo';
import { Tap } from '../tap/tap';

/** A face of Pibbo as the brand sheet lists it: its mood, its word and its job. */
export interface MoodCard {
  readonly mood: PibboMood;
  readonly name: string;
  readonly use: string;
}

/**
 * The brand sheet's mood list (`.moods`, docs/mocks/pages/brand, L2-044 #4): four toggle
 * buttons, each a face, a name and its use. The chosen one is pressed, with a ring and a tick,
 * never colour alone. A face is hidden from assistive technology: the words name the button.
 */
@Component({
  selector: 'pb-mood-cards',
  imports: [Pibbo, Tap],
  templateUrl: './mood-cards.html',
  styleUrl: './mood-cards.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MoodCards {
  readonly moods = input.required<readonly MoodCard[]>();
  readonly chosen = input.required<PibboMood>();
  /** The id of the heading that names the group. */
  readonly labelledBy = input.required<string>();

  readonly chose = output<PibboMood>();
}
