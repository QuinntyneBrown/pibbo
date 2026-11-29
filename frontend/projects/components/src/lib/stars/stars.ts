import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** The most stars a game can have (L2-042). */
const MOST = 3;

/**
 * A game's three stars (`.stars`, docs/design-system/components/star-rating): one lit for each
 * time the game was finished, up to three (L2-042, ADR 0043). A picture, not a control: it takes
 * no touch, and a screen reader hears "2 of 3 stars". A lit star differs by fill and outline.
 */
@Component({
  selector: 'pb-stars',
  templateUrl: './stars.html',
  styleUrl: './stars.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'stars', role: 'img', '[attr.aria-label]': 'lit() + " of 3 stars"' },
})
export class Stars {
  /** How many are lit, 0 to 3; anything else is drawn as the nearest of those. */
  readonly count = input(0);
  readonly size = input<'sm' | 'md' | 'lg'>('sm');

  protected readonly lit = computed(() => {
    const n = Math.trunc(this.count());
    return Number.isFinite(n) ? Math.min(MOST, Math.max(0, n)) : 0;
  });
  protected readonly stars = computed(() => Array.from({ length: MOST }, (_, i) => i < this.lit()));
}
