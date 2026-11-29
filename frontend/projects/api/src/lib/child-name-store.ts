import { InjectionToken } from '@angular/core';

/**
 * The child's name a grown-up may set, kept on this device only and never sent anywhere
 * (L2-041, ADR 0041). Each screen that shows it binds its own store, so none of it is in the
 * initial bundle.
 */
export interface ChildNameStore {
  /** The name kept, checked before use: none, or a missing or damaged one, is `null`. */
  read(): string | null;
  /** Keeps a name the caller has checked. */
  save(name: string): void;
  /** Removes the name from the device. */
  clear(): void;
}

export const CHILD_NAME_STORE = new InjectionToken<ChildNameStore>('CHILD_NAME_STORE');
