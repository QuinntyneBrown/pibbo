import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** A colour as the brand sheet lists it: its chip, name, job and hex. */
export interface Swatch {
  readonly id: 'sun' | 'berry' | 'sky' | 'leaf' | 'ink' | 'paper';
  readonly name: string;
  readonly role: string;
  readonly hex: string;
}

/**
 * The brand sheet's colour list (`.swatches`, docs/mocks/pages/brand, L2-044 #3): a row per
 * colour with its chip, name, role and hex. The chip is decorative: the name carries the colour.
 */
@Component({
  selector: 'pb-swatches',
  templateUrl: './swatches.html',
  styleUrl: './swatches.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Swatches {
  readonly swatches = input.required<readonly Swatch[]>();
}
