import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Tap } from '../tap/tap';

/**
 * The child's name field in the grown-up area (`.name-field`, docs/mocks/pages/grown-up,
 * L2-041): a labelled text field with its rule, Save name and, once a name is kept, Clear name.
 * It holds no rule of its own: what was typed goes out as it is, and the page checks it.
 */
@Component({
  selector: 'pb-name-field',
  imports: [Tap],
  templateUrl: './name-field.html',
  styleUrl: './name-field.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NameField {
  /** The name kept on the device, shown in the field to edit; none for an empty field. */
  readonly name = input<string | null>(null);
  /** The last name saved was refused: the field is marked and the rule says why. */
  readonly invalid = input(false);

  /** Save name (or Enter): the text as typed. */
  readonly saved = output<string>();
  readonly cleared = output<void>();
  /** The text changed after a save. */
  readonly edited = output<void>();

  protected save(event: Event): void {
    event.preventDefault();
    const field = (event.target as HTMLFormElement).elements.namedItem('name');
    this.saved.emit(field instanceof HTMLInputElement ? field.value : '');
  }
}
