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

/**
 * Keeps the draft and its request key in the browser, so reloading the page in the middle of a submission can't lead to
 * a second order.
 */
@Injectable({ providedIn: 'root' })
export class DraftStorage {
  load(name: string): SavedDraft | null {
    try {
      const saved = JSON.parse(localStorage.getItem(name) ?? 'null') as SavedDraft | null;
      return Array.isArray(saved?.draft?.lines) && saved.draft.tip ? saved : null;
    } catch {
      return null; // unreadable or blocked storage is the same as none
    }
  }

  save(name: string, saved: SavedDraft): void {
    try {
      localStorage.setItem(name, JSON.stringify(saved));
    } catch {
      // The order still works without storage. It just isn't kept through a reload.
    }
  }

  remove(name: string): void {
    try {
      localStorage.removeItem(name);
    } catch {
      // Nothing was saved, so there is nothing to remove.
    }
  }
}
