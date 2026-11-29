import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Pibbo } from '../pibbo/pibbo';

/**
 * An app icon tile on the brand sheet (`.app-icon`, docs/mocks/pages/brand, L2-044 #3): Pibbo
 * on sky at 112 (`lg`), 64 (`md`) or 32 px (`sm`).
 */
@Component({
  selector: 'pb-app-icon',
  imports: [Pibbo],
  templateUrl: './app-icon.html',
  styleUrl: './app-icon.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppIcon {
  readonly size = input.required<'lg' | 'md' | 'sm'>();
}
