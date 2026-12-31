import { TestBed } from '@angular/core/testing';
import { testMenu } from '../testing';
import { LineItemEditor } from './line-item-editor';
import { EditableLine } from './order-draft-store';

describe('LineItemEditor', () => {
  async function render(line: EditableLine) {
    const fixture = TestBed.createComponent(LineItemEditor);
    fixture.componentRef.setInput('line', line);
    fixture.componentRef.setInput('menu', testMenu);
    fixture.componentRef.setInput('position', 1);
    const changes: EditableLine[] = [];
    fixture.componentInstance.lineChanged.subscribe((change) => changes.push(change));
    await fixture.whenStable();
    return { page: fixture.nativeElement as HTMLElement, changes };
  }

  it('shows topping prices for the chosen size', async () => {
    const { page } = await render({ id: 1, sizeCode: 'LARGE', quantity: 1, toppingCodes: [] });

    expect(page.querySelector('label[for="line-1-ONIONS"]')?.textContent).toContain('+$0.96');
  });

  it('adds and removes toppings without changing the rest of the line', async () => {
    const line = { id: 1, sizeCode: 'SMALL', quantity: 3, toppingCodes: ['ONIONS'] };
    const { page, changes } = await render(line);

    page.querySelector<HTMLInputElement>('#line-1-SAUSAGE')!.click();
    page.querySelector<HTMLInputElement>('#line-1-ONIONS')!.click();

    expect(changes).toEqual([
      { ...line, toppingCodes: ['ONIONS', 'SAUSAGE'] },
      { ...line, toppingCodes: [] },
    ]);
  });
});
