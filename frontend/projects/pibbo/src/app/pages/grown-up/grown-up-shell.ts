import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { RANDOM_SOURCE } from '@pibbo/api';
import { GateView } from '@pibbo/components';
import { gateTask, newGate, touchGate } from '@pibbo/domain';

/**
 * The grown-up screen's shell (ADR 0029, ADR 0046): the gate always comes first; once passed it
 * shows the area or the brand sheet, and moving between them keeps it passed. Typed or reloaded,
 * a new shell starts at the gate (L2-037 #7). It keeps Home's address from the entry, so leaving
 * returns to Home as it was.
 */
@Component({
  selector: 'pb-grown-up-shell',
  imports: [GateView, RouterOutlet],
  templateUrl: './grown-up-shell.html',
  styleUrl: './grown-up-shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GrownUpShell {
  private readonly router = inject(Router);
  /** Home's address when the entry was touched; only a path on Pibbo's own origin. */
  private readonly from = homeAddress(this.router.currentNavigation()?.extras.state?.['from']);

  protected readonly passed = signal(false);
  protected readonly gate = signal(newGate(inject(RANDOM_SOURCE)));
  protected readonly task = computed(() => gateTask(this.gate()));

  protected touchKey(n: number): void {
    const { gate, outcome } = touchGate(this.gate(), n);
    this.gate.set(gate);
    if (outcome === 'passed') this.passed.set(true);
    else if (outcome === 'failed') this.leave();
  }

  /** Back to Pibbo: Home's address, as it was. */
  leave(): void {
    void this.router.navigateByUrl(this.from);
  }
}

/** A stored or passed address counts only if it is Home's; anything else is Home itself. */
function homeAddress(value: unknown): string {
  return typeof value === 'string' && /^\/(\?group=(count|read))?$/.test(value) ? value : '/';
}
