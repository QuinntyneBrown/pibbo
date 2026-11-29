import { Injectable } from '@angular/core';
import type { TaglineStore } from '@pibbo/api';
import { TAGLINE_KEY, tagline } from '@pibbo/domain';
/** Under Pibbo's `pibbo:` prefix, so clear progress removes it with everything else. */
const KEY = `pibbo:${TAGLINE_KEY}`;

/**
 * The brand sheet's tagline in the device's `localStorage` under `pibbo:tagline`, and nowhere
 * else (ADR 0046). It is read through `tagline`, so a missing, damaged or edited value is none;
 * storage that throws keeps nothing and reads none.
 */
@Injectable()
export class BrowserTaglineStore implements TaglineStore {
  read(): string | null {
    try {
      const raw = localStorage.getItem(KEY);
      return raw === null ? null : tagline(JSON.parse(raw));
    } catch {
      return null;
    }
  }

  save(line: string): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(line));
    } catch {
      /* nothing is kept */
    }
  }

  clear(): void {
    try {
      localStorage.removeItem(KEY);
    } catch {
      /* nothing kept to remove */
    }
  }
}
