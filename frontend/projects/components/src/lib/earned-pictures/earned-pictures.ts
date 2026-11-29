import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { CheckNextGame, CheckResultSection } from '@pibbo/api';
import { Pibbo } from '../pibbo/pibbo';
import { Stars } from '../stars/stars';
import { Tap } from '../tap/tap';

/**
 * The check game's results (docs/mocks/pages/progress-check, `.results`): what the child can
 * do, as earned pictures that say their names when touched, one next game with Try it
 * (L2-040), and one way Home. It is given nothing it could score with: the stars under each
 * picture count the game's finishes, never the check's answers (L2-042 #5).
 */
@Component({
  selector: 'pb-earned-pictures',
  imports: [Pibbo, Tap, Stars],
  templateUrl: './earned-pictures.html',
  styleUrl: './earned-pictures.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EarnedPictures {
  readonly title = input.required<string>();
  readonly sections = input.required<readonly CheckResultSection[]>();
  /** The game suggested next; with none, only Home is offered. */
  readonly next = input<CheckNextGame | null>(null);
  /** Each game's stars, 0 to 3, by id; with none given, no stars are drawn. */
  readonly stars = input<Readonly<Record<string, number>> | null>(null);

  /** The recording of the picture touched. */
  readonly heard = output<string>();
  readonly home = output<void>();
  /** Try it: the suggested game is to open. */
  readonly tryIt = output<CheckNextGame>();
}
