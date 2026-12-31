import { Component, input, output } from '@angular/core';
import { Tip, TipKind } from '../api/order-types';

/** Passes on what the customer typed. The service reads it and explains any mistake. */
@Component({
  selector: 'app-tip-selector',
  template: `
    <h2 class="h5">Tip</h2>
    <div class="d-flex gap-2">
      <div class="btn-group" role="group" aria-label="Way to tip">
        @for (choice of choices; track choice.kind) {
          <input
            type="radio"
            class="btn-check"
            name="tip-kind"
            autocomplete="off"
            [id]="'tip-' + choice.kind"
            [checked]="tip().kind === choice.kind"
            (change)="tipChanged.emit({ kind: choice.kind, value: '' })"
          />
          <label
            class="btn btn-outline-success px-3"
            [for]="'tip-' + choice.kind"
            [attr.aria-label]="choice.name"
            >{{ choice.symbol }}</label
          >
        }
      </div>
      <input
        #value
        class="form-control"
        inputmode="decimal"
        autocomplete="off"
        maxlength="12"
        [attr.aria-label]="tip().kind === 'Percent' ? 'Tip percentage' : 'Tip in dollars'"
        [placeholder]="tip().kind === 'Percent' ? '15' : '4.50'"
        [value]="tip().value"
        [class.is-invalid]="problem()"
        (input)="tipChanged.emit({ kind: tip().kind, value: value.value })"
      />
    </div>
    @if (problem(); as problem) {
      <div class="text-danger small mt-1" role="alert">{{ problem }}</div>
    } @else if (tip().kind === 'Percent') {
      <div class="form-text">Percent of your order after any discount, before tax.</div>
    }
  `,
})
export class TipSelector {
  readonly tip = input.required<Tip>();
  readonly problem = input<string>();
  readonly tipChanged = output<Tip>();

  protected readonly choices: { kind: TipKind; symbol: string; name: string }[] = [
    { kind: 'Percent', symbol: '%', name: 'Tip as a percentage' },
    { kind: 'Dollars', symbol: '$', name: 'Tip in dollars' },
  ];
}
