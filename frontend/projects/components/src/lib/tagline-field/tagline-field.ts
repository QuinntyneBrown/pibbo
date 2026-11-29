import {
  type AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';
import { Tap } from '../tap/tap';

/**
 * The brand sheet's tagline field (`.tagline-field`, docs/mocks/pages/brand/tagline-edit,
 * L2-044 #5): opened in place of Edit tagline, a labelled text field with its rule, Save tagline
 * and Cancel (also Escape). It takes the focus when shown and holds no rule of its own: what was
 * typed goes out as it is, and the page checks it.
 */
@Component({
  selector: 'pb-tagline-field',
  imports: [Tap],
  templateUrl: './tagline-field.html',
  styleUrl: './tagline-field.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaglineField implements AfterViewInit {
  /** The tagline shown, to edit. */
  readonly tagline = input.required<string>();
  /** The last tagline saved was refused: the field is marked and the rule says why. */
  readonly invalid = input(false);

  /** Save tagline (or Enter): the text as typed. */
  readonly saved = output<string>();
  /** Cancel (or Escape): closed with nothing changed. */
  readonly cancelled = output<void>();
  /** The text changed after a save. */
  readonly edited = output<void>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** The field takes the focus as soon as it is shown. */
  ngAfterViewInit(): void {
    this.host.nativeElement.querySelector<HTMLInputElement>('.tagline-field__input')?.focus();
  }

  protected save(event: Event): void {
    event.preventDefault();
    const field = (event.target as HTMLFormElement).elements.namedItem('tagline');
    this.saved.emit(field instanceof HTMLInputElement ? field.value : '');
  }
}
