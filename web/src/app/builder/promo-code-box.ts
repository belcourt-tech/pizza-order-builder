import { Component, ElementRef, input, model, output, viewChild } from '@angular/core';
import { Promo } from '../api/order-types';

@Component({
  selector: 'app-promo-code-box',
  template: `
    <h2 class="h5">Promo code</h2>
    @if (promo(); as promo) {
      <div class="d-flex justify-content-between align-items-center gap-2 mb-2">
        <span>
          <strong>{{ promo.code }}</strong> {{ promo.isActive ? 'is on' : 'is off for now' }}
        </span>
        <button type="button" class="btn btn-link link-danger" (click)="codeRemoved.emit()">
          Remove<span class="visually-hidden"> {{ promo.code }}</span>
        </button>
      </div>
      @if (!promo.isActive) {
        <div class="alert alert-warning py-2" role="status">
          {{ promo.message }} It comes back by itself when your order qualifies.
        </div>
      }
    }
    <form class="input-group" (submit)="$event.preventDefault(); codeEntered.emit(typed())">
      <input
        #box
        class="form-control"
        aria-label="Promo code"
        autocapitalize="characters"
        autocomplete="off"
        maxlength="40"
        [value]="typed()"
        (input)="typed.set(box.value)"
        [placeholder]="promo() ? 'Use a different code' : 'Enter a code'"
      />
      <button class="btn btn-outline-success">Apply</button>
    </form>
    @if (message(); as message) {
      <div
        class="alert py-2 mt-2 mb-0"
        [class]="isError() ? 'alert-danger' : 'alert-success'"
        role="status"
      >
        {{ message }}
      </div>
    }
  `,
})
export class PromoCodeBox {
  readonly promo = input.required<Promo | null>();
  readonly message = input('');
  readonly isError = input(false);
  /** What is in the box. It isn't part of the order until it is applied. */
  readonly typed = model('');
  readonly codeEntered = output<string>();
  readonly codeRemoved = output<void>();
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  focus(): void {
    this.box().nativeElement.focus({ preventScroll: true });
    this.box().nativeElement.scrollIntoView({ block: 'center' });
  }
}
