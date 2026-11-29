import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import type { PibboMood } from '@pibbo/api';
import {
  AppIcon,
  MoodCards,
  Pibbo,
  Swatches,
  TypeCard,
  Wordmark,
  type MoodCard,
  type Swatch,
} from '@pibbo/components';
import { USUAL_TAGLINE } from '@pibbo/domain';

/** Pibbo's four faces, as the brand sheet lists them (L2-044 #3, #4). */
const MOODS: readonly MoodCard[] = [
  { mood: 'rest', name: 'Hello', use: 'Asks the question and waits, patiently.' },
  { mood: 'think', name: 'Hmm', use: 'Offers a hint after a pause.' },
  { mood: 'oh', name: 'Oh!', use: 'A near miss. “Let’s try that one again.”' },
  { mood: 'cheer', name: 'Yay', use: 'A right answer, a finished game.' },
];

/** Each colour's job, as the brand sheet's swatches say it. */
const SWATCHES: readonly Swatch[] = [
  { id: 'sun', name: 'Sun', role: 'Pibbo, stars and rewards', hex: '#f4a6e6' },
  { id: 'berry', name: 'Berry', role: 'Reading games', hex: '#d43cbc' },
  { id: 'sky', name: 'Sky', role: 'Counting games', hex: '#6d2ee6' },
  { id: 'leaf', name: 'Leaf', role: 'Right answers and progress', hex: '#3a4fe0' },
  { id: 'ink', name: 'Ink', role: 'Text and outlines', hex: '#210b4a' },
  { id: 'paper', name: 'Paper', role: 'Every background', hex: '#FFF7E8' },
];

/**
 * Pibbo's brand sheet (docs/mocks/pages/brand, L2-044, ADR 0046): a grown-up screen behind the
 * gate, a lazy child of the grown-up shell, never linked from Home. It shows the lockup, the
 * lockups, the app icon tiles, the moods, the colours and the typefaces.
 */
@Component({
  selector: 'pb-brand-sheet',
  imports: [Pibbo, Wordmark, MoodCards, AppIcon, Swatches, TypeCard],
  templateUrl: './brand-sheet.html',
  styleUrl: './brand-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandSheet {
  private readonly router = inject(Router);

  protected readonly moods = MOODS;
  protected readonly swatches = SWATCHES;
  /** The hero's face: Hello until a grown-up touches another. */
  protected readonly mood = signal<PibboMood>('rest');
  protected readonly heroLabel = computed(() => {
    const mood = this.mood();
    return mood === 'rest' ? 'Pibbo' : `Pibbo, ${MOODS.find((m) => m.mood === mood)?.name}`;
  });
  protected readonly tagline = signal(USUAL_TAGLINE);

  /** Back to grown-ups: the area, inside the same shell, so the gate is not asked again. */
  protected back(): void {
    void this.router.navigateByUrl('/grown-up');
  }
}
