import { TestBed } from '@angular/core/testing';
import { Tip } from '../api/order-types';
import { TipSelector } from './tip-selector';

describe('TipSelector', () => {
  async function render(tip: Tip) {
    const fixture = TestBed.createComponent(TipSelector);
    fixture.componentRef.setInput('tip', tip);
    const changes: Tip[] = [];
    fixture.componentInstance.tipChanged.subscribe((change) => changes.push(change));
    await fixture.whenStable();
    const box = fixture.nativeElement.querySelector('input:not([type])') as HTMLInputElement;
    return { box, changes };
  }

  it('says that an empty box means no tip, without looking like an amount', async () => {
    const { box } = await render({ kind: 'Percent', value: '' });

    expect(box.value).toBe('');
    expect(box.placeholder).toBe('No tip');
  });

  it('passes on each change as it is typed', async () => {
    const { box, changes } = await render({ kind: 'Percent', value: '' });

    box.value = '15';
    box.dispatchEvent(new Event('input'));

    expect(changes).toEqual([{ kind: 'Percent', value: '15' }]);
  });
});
