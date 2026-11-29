import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  computed,
  ElementRef,
  inject,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { TAGLINE_STORE, type PibboMood } from '@pibbo/api';
import { BrowserTaglineStore } from '../../browser/browser-tagline-store';
import {
  AppIcon,
  MoodCards,
  Pibbo,
  Swatches,
  TaglineField,
  TypeCard,
  Wordmark,
  type MoodCard,
  type Swatch,
} from '@pibbo/components';
import { tagline, USUAL_TAGLINE } from '@pibbo/domain';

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

/** What the tagline field last said: kept, or refused (L2-044 #5). */
type TaglineStatus = 'saved' | 'invalid' | null;

/**
 * Pibbo's brand sheet (docs/mocks/pages/brand, L2-044, ADR 0046): a grown-up screen behind the
 * gate, a lazy child of the grown-up shell, never linked from Home. It shows the lockup, the
 * lockups, the app icon tiles, the moods, the colours and the typefaces; the hero's face follows
 * the mood list, and the tagline is edited in place and kept on this device only.
 */
@Component({
  selector: 'pb-brand-sheet',
  imports: [Pibbo, Wordmark, MoodCards, AppIcon, Swatches, TypeCard, TaglineField],
  templateUrl: './brand-sheet.html',
  styleUrl: './brand-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Bound here, not in the app: only the brand sheet reads or keeps the tagline.
  providers: [{ provide: TAGLINE_STORE, useClass: BrowserTaglineStore }],
})
export class BrandSheet {
  private readonly router = inject(Router);
  private readonly taglines = inject(TAGLINE_STORE);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly changes = inject(ChangeDetectorRef);

  protected readonly moods = MOODS;
  protected readonly swatches = SWATCHES;
  /** The hero's face: Hello until a grown-up touches another. */
  protected readonly mood = signal<PibboMood>('rest');
  protected readonly heroLabel = computed(() => {
    const mood = this.mood();
    return mood === 'rest' ? 'Pibbo' : `Pibbo, ${MOODS.find((m) => m.mood === mood)?.name}`;
  });
  /** The tagline kept on this device, checked; a damaged one counts as none. */
  protected readonly tagline = signal(this.taglines.read() ?? USUAL_TAGLINE);
  protected readonly editing = signal(false);
  protected readonly taglineStatus = signal<TaglineStatus>(null);

  protected editTagline(): void {
    this.taglineStatus.set(null);
    this.editing.set(true);
  }

  /**
   * Save tagline: a tagline `tagline` accepts is kept on this device; an empty field brings the
   * usual line back; anything else is refused and what was kept stays (L2-044 #5).
   */
  protected saveTagline(text: string): void {
    if (text.trim() === '') {
      this.taglines.clear();
      this.tagline.set(USUAL_TAGLINE);
    } else {
      const line = tagline(text);
      if (line === null) return this.taglineStatus.set('invalid');
      this.taglines.save(line);
      this.tagline.set(line);
    }
    this.taglineStatus.set('saved');
    this.closeField();
  }

  /** Typing again after a refused tagline takes the mark away. */
  protected editedTagline(): void {
    if (this.taglineStatus() === 'invalid') this.taglineStatus.set(null);
  }

  /** Cancel or Escape: closed, nothing changed. */
  protected cancelTagline(): void {
    this.taglineStatus.set(null);
    this.closeField();
  }

  /** Closes the field and gives the focus back to Edit tagline, shown again in its place. */
  private closeField(): void {
    this.editing.set(false);
    this.changes.detectChanges();
    this.host.nativeElement.querySelector<HTMLButtonElement>('.brand__edit')?.focus();
  }

  /** Back to grown-ups: the area, inside the same shell, so the gate is not asked again. */
  protected back(): void {
    void this.router.navigateByUrl('/grown-up');
  }
}
