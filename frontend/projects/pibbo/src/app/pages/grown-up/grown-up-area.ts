import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { BrowserChildNameStore } from '../../browser/browser-child-name-store';
import { AUDIO_PLAYER, CHILD_NAME_STORE, PROGRESS_STORE } from '@pibbo/api';
import { Confirm, NameField, VolumeSwitch } from '@pibbo/components';
import {
  childName,
  DEFAULT_VOLUME,
  isVolumeLevel,
  volumeGain,
  VOLUMES,
  type VolumeLevel,
} from '@pibbo/domain';
import { GrownUpShell } from './grown-up-shell';

/** Where the area is: Clear progress asks first, in place of its button. */
type Step = 'area' | 'confirm';

/** What the name section last said: kept, removed, or refused (L2-041 #2, #3). */
type NameStatus = 'saved' | 'cleared' | 'invalid' | null;

/**
 * The grown-up area (docs/mocks/pages/grown-up), shown by the shell once the gate is passed:
 * volume, the child's name (L2-041, ADR 0041), clear progress and about Pibbo with the brand
 * sheet (L2-044, ADR 0046), with no link out (L2-037, ADR 0029). Leaving goes back to the
 * address Home was at, so Home is as it was.
 */
@Component({
  selector: 'pb-grown-up-area',
  imports: [VolumeSwitch, NameField, Confirm],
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
  private readonly shell = inject(GrownUpShell);

  protected readonly step = signal<Step>('area');
  protected readonly volumes = VOLUMES;
  protected readonly volume = signal<VolumeLevel>(storedVolume(this.store.read('volume')));
  /** Said once progress is cleared, in a status. */
  protected readonly cleared = signal(false);
  /** The child's name kept on this device, checked; a damaged one counts as none. */
  protected readonly name = signal(this.names.read());
  protected readonly nameStatus = signal<NameStatus>(null);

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
    this.shell.leave();
  }

  /** See the brand sheet: inside the same shell, so the gate is not asked again (L2-044 #1). */
  protected openBrand(): void {
    void this.router.navigateByUrl('/grown-up/brand');
  }
}

/** A stored volume counts only if it is one of the volumes; anything else is the default. */
function storedVolume(value: unknown): VolumeLevel {
  return isVolumeLevel(value) ? value : DEFAULT_VOLUME;
}
