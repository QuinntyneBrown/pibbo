import { Injectable } from '@angular/core';
import type { ChildNameStore } from '@pibbo/api';
import { CHILD_NAME_KEY, childName } from '@pibbo/domain';
/** Under Pibbo's `pibbo:` prefix, so clear progress removes it with everything else. */
const KEY = `pibbo:${CHILD_NAME_KEY}`;

/**
 * The child's name in the device's `localStorage` under `pibbo:name`, and nowhere else (ADR
 * 0041). It is read through `childName`, so a missing, damaged or edited value is no name;
 * storage that throws keeps nothing and reads no name. Clear progress removes it with every
 * other `pibbo:` key.
 */
@Injectable()
export class BrowserChildNameStore implements ChildNameStore {
  read(): string | null {
    try {
      const raw = localStorage.getItem(KEY);
      return raw === null ? null : childName(JSON.parse(raw));
    } catch {
      return null;
    }
  }

  save(name: string): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(name));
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
