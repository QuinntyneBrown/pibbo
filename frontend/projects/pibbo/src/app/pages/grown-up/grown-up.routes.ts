import { Routes } from '@angular/router';
import { GrownUpShell } from './grown-up-shell';

/**
 * The grown-up screen (ADR 0029, ADR 0046): the shell asks the gate first, then shows the area
 * or the brand sheet, each loaded only once the gate is passed.
 */
export const routes: Routes = [
  {
    path: '',
    component: GrownUpShell,
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./grown-up-area').then((m) => m.GrownUpArea),
      },
      {
        path: 'brand',
        loadComponent: () => import('../brand-sheet/brand-sheet').then((m) => m.BrandSheet),
      },
    ],
  },
];
