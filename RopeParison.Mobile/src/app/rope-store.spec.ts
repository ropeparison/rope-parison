import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ApiError } from '@api/client';
import type { RopeResponse } from '@api/types';
import { App } from './app';
import { routes } from './app.routes';
import { ROPE_API, RopeStore } from './rope-store';
import { rope } from './testing';

const ropes = [1, 2, 3, 4, 5].map((id) => rope(id, 'Brand', `Rope ${id}`));

function setup(getRopeSeries: () => Promise<{ items: readonly RopeResponse[] }>) {
  TestBed.configureTestingModule({
    providers: [
      { provide: ROPE_API, useValue: { getRopeSeries } },
      provideRouter(routes, withComponentInputBinding()),
    ],
  });
  return TestBed.inject(RopeStore);
}

describe('RopeStore', () => {
  beforeEach(() => localStorage.clear());

  it('remembers every pick and compares the first four', async () => {
    const store = setup(async () => ({ items: ropes }));
    for (const { id } of ropes) store.togglePick(id);
    await store.load();
    const compared = () => store.compared().map((r) => r.id);
    expect(compared()).toEqual([1, 2, 3, 4]);
    store.showPick(5);
    expect(compared()).toEqual([5, 1, 2, 3]);
    store.togglePick(2);
    expect(localStorage.getItem('ropeparison.compare')).toBe('5,1,3,4');
  });

  it('explains a rate limit, then recovers on retry', async () => {
    let calls = 0;
    const store = setup(async () => {
      if (calls++) return { items: ropes };
      const problem = {
        type: '',
        title: '',
        status: 429,
        code: 'rate_limit_exceeded',
        detail: '',
        traceId: '',
        errors: null,
      };
      throw new ApiError(problem, 12);
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('Try again in 12 seconds');
    fixture.nativeElement.querySelector('[role=alert] button').click();
    await fixture.whenStable();
    expect(store.status()).toBe('ready');
  });

  it('opens a shared comparison and keeps the address in step', async () => {
    const store = setup(async () => ({ items: ropes }));
    store.setPicks([5]);
    await store.load();
    const harness = await RouterTestingHarness.create('/compare?ropes=1,2,99');
    await harness.fixture.whenStable();
    expect(store.compared().map((r) => r.id)).toEqual([1, 2]);
    expect(harness.routeNativeElement!.textContent).toContain('One rope in this link is');
    store.togglePick(1);
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/compare?ropes=2,99');
    store.setPicks([]);
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/compare');
  });
});
