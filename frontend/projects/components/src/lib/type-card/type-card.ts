import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * A typeface on the brand sheet (`.type-card`, docs/mocks/pages/brand, L2-044 #3): a sample and
 * a note. `read` sets the sample in Andika, the face for anything a child reads.
 */
@Component({
  selector: 'pb-type-card',
  templateUrl: './type-card.html',
  styleUrl: './type-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TypeCard {
  readonly sample = input.required<string>();
  readonly note = input.required<string>();
  readonly read = input(false);
}
