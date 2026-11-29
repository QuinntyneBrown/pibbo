import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { BrowserChildNameStore } from '../../browser/browser-child-name-store';
import { AUDIO_PLAYER, CHILD_NAME_STORE, PROGRESS_STORE, RANDOM_SOURCE } from '@pibbo/api';
import { Confirm, GateView, NameField, VolumeSwitch } from '@pibbo/components';
import {
  childName,
  DEFAULT_VOLUME,
  gateTask,
  isVolumeLevel,
  newGate,
  touchGate,
  volumeGain,
  VOLUMES,
  type VolumeLevel,
} from '@pibbo/domain';

/** Where the grown-up screen is: the gate always comes first (L2-037 #7). */
type Step = 'gate' | 'area' | 'confirm';

/** What the name section last said: kept, removed, or refused (L2-041 #2, #3). */
type NameStatus = 'saved' | 'cleared' | 'invalid' | null;

/**
 * The grown-up screen (docs/mocks/pages/grown-up): first the gate, then the area with volume,
 * the child's name (L2-041, ADR 0041), clear progress and about Pibbo, with no link out (L2-037, ADR 0029). Leaving goes back to
 * the address Home was at, so Home is as it was.
 */
@Component({
  selector: 'pb-grown-up-area',
  imports: [GateView, VolumeSwitch, NameField, Confirm],
  templateUrl: './grown-up-area.html',
  styleUrl: './grown-up-area.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Bound here, not in the app: only screens that show the name load its store.
  providers: [{ provide: CHILD_NAME_STORE, useClass: BrowserChildNameStore }],
})
export class GrownUpArea {
  private readonly router = inject(Router);
  private readonly audio = inject(AUDIO_PLAYER);
  private readonly store = inject(PROGRESS_STORE);
  private readonly names = inject(CHILD_NAME_STORE);
  /** Home's address when the entry was touched; only a path on Pibbo's own origin. */
  private readonly from = homeAddress(this.router.currentNavigation()?.extras.state?.['from']);

  protected readonly step = signal<Step>('gate');
  protected readonly gate = signal(newGate(inject(RANDOM_SOURCE)));
  protected readonly task = computed(() => gateTask(this.gate()));
  protected readonly volumes = VOLUMES;
  protected readonly volume = signal<VolumeLevel>(storedVolume(this.store.read('volume')));
  /** Said once progress is cleared, in a status. */
  protected readonly cleared = signal(false);
  /** The child's name kept on this device, checked; a damaged one counts as none. */
  protected readonly name = signal(this.names.read());
  protected readonly nameStatus = signal<NameStatus>(null);

  protected touchKey(n: number): void {
    const { gate, outcome } = touchGate(this.gate(), n);
    this.gate.set(gate);
    if (outcome === 'passed') this.step.set('area');
    else if (outcome === 'failed') this.back();
  }

  protected chooseVolume(level: string): void {
    if (!isVolumeLevel(level)) return;
    this.volume.set(level);
    this.store.write('volume', level);
    this.audio.setVolume(volumeGain(level));
  }

  /**
   * Save name: a name `childName` accepts is kept on this device and nothing else; an empty
   * field clears it; anything else is refused and what was kept stays (L2-041 #2).
   */
  protected saveName(text: string): void {
    if (text.trim() === '') return this.clearName();
    const name = childName(text);
    if (name === null) return this.nameStatus.set('invalid');
    this.names.save(name);
    this.name.set(name);
    this.nameStatus.set('saved');
  }

  /** Clear name: removed from this device (L2-041 #3). */
  protected clearName(): void {
    this.names.clear();
    this.name.set(null);
    this.nameStatus.set('cleared');
  }

  /** Typing again after a refused name takes the mark away. */
  protected editName(): void {
    if (this.nameStatus() === 'invalid') this.nameStatus.set(null);
  }

  protected askToClear(): void {
    this.cleared.set(false);
    this.step.set('confirm');
  }

  protected keep(): void {
    this.step.set('area');
  }

  /** Erases all progress on this device; the volume stays (L2-029 #4, L2-037 #5). */
  protected clear(): void {
    this.store.clearAll();
    this.name.set(null);
    this.nameStatus.set(null);
    this.step.set('area');
    this.cleared.set(true);
  }

  protected back(): void {
    void this.router.navigateByUrl(this.from);
  }
}

/** A stored or passed address counts only if it is Home's; anything else is Home itself. */
function homeAddress(value: unknown): string {
  return typeof value === 'string' && /^\/(\?group=(count|read))?$/.test(value) ? value : '/';
}

/** A stored volume counts only if it is one of the volumes; anything else is the default. */
function storedVolume(value: unknown): VolumeLevel {
  return isVolumeLevel(value) ? value : DEFAULT_VOLUME;
}
