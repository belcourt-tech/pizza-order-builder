import { Injectable } from '@angular/core';
import { DraftOrder } from '../api/order-types';

/** A request that was sent and has no known result yet. */
export interface PendingRequest {
  key: string;
  expectedTotalCents: number;
}

export interface SavedDraft {
  draft: DraftOrder;
  pending: PendingRequest | null;
}

const STORAGE_KEY = 'pizza-draft';

/**
 * Keeps the draft and its request key in the browser, so reloading the page in the middle of a submission can't lead to
 * a second order.
 */
@Injectable({ providedIn: 'root' })
export class DraftStorage {
  load(): SavedDraft | null {
    try {
      const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as SavedDraft | null;
      return Array.isArray(saved?.draft?.lines) && saved.draft.tip ? saved : null;
    } catch {
      return null; // unreadable or blocked storage is the same as none
    }
  }

  save(saved: SavedDraft): void {
    try {
      if (saved.draft.lines.length === 0) localStorage.removeItem(STORAGE_KEY);
      else localStorage.setItem(STORAGE_KEY, JSON.stringify(saved));
    } catch {
      // The order still works without storage. It just isn't kept through a reload.
    }
  }
}
