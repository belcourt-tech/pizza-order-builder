import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-send-button',
  template: `
    <button
      type="button"
      class="btn btn-success btn-lg w-100"
      [disabled]="isSending() || !(canSubmit() || isWaiting())"
      (click)="send.emit()"
    >
      {{ isSending() ? 'Sending…' : isWaiting() ? 'Try again' : label() }}
    </button>
  `,
})
export class SendButton {
  readonly label = input.required<string>();
  readonly canSubmit = input.required<boolean>();
  readonly isSending = input.required<boolean>();
  /** True when a request was sent and its result is unknown. */
  readonly isWaiting = input.required<boolean>();
  readonly send = output<void>();
}
