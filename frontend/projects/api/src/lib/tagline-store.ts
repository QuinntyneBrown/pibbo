import { InjectionToken } from '@angular/core';

/**
 * The brand sheet's tagline a grown-up may set, kept on this device only and never sent anywhere
 * (L2-044, ADR 0046). Only the brand sheet binds it, so none of it is in the initial bundle.
 */
export interface TaglineStore {
  /** The tagline kept, checked before use: none, or a missing or damaged one, is `null`. */
  read(): string | null;
  /** Keeps a tagline the caller has checked. */
  save(tagline: string): void;
  /** Removes the tagline from the device. */
  clear(): void;
}

export const TAGLINE_STORE = new InjectionToken<TaglineStore>('TAGLINE_STORE');
