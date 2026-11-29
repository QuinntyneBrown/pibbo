import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type WordmarkSize = 'md' | 'lg' | 'hero';

/** Ink on paper and light grounds; white on ink and berry (the brand sheet's lockups). */
export type WordmarkTone = 'ink' | 'white';

/**
 * Pibbo's wordmark, as docs/mocks/pages/brand draws it: "p", the sprouting stem, "bbo". A page
 * may size it to its own box with `--wordmark-size`, as the brand sheet's lockups do.
 */
@Component({
  selector: 'pb-wordmark',
  templateUrl: './wordmark.html',
  styleUrl: './wordmark.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Wordmark {
  readonly size = input<WordmarkSize>('md');
  readonly tone = input<WordmarkTone>('ink');
}
