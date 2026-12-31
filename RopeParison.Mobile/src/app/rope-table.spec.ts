import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RopeTable } from './parts/rope-table';
import { ROPE_API, RopeStore } from './rope-store';
import { NO_FILTERS } from './selection';
import { rope } from './testing';

async function show() {
  const items = [
    rope(1, 'Beal', 'Joker', { diameterMm: 9.1, impactForce80kgOneStrandKn: 8.2 }),
    rope(2, 'Petzl', 'Tango', {
      diameterMm: 8,
      category: 'half',
      impactForce55kgOneStrandKn: 6,
    }),
  ];
  TestBed.configureTestingModule({
    providers: [
      { provide: ROPE_API, useValue: { getRopeSeries: async () => ({ items }) } },
      provideRouter([]),
    ],
  });
  const store = TestBed.inject(RopeStore);
  await store.load();
  const fixture = TestBed.createComponent(RopeTable);
  await fixture.whenStable();
  const page: HTMLElement = fixture.nativeElement;
  return {
    store,
    settle: () => fixture.whenStable(),
    names: () => [...page.querySelectorAll('tbody th')].map((e) => e.textContent.trim()),
    header: (label: string) =>
      [...page.querySelectorAll<HTMLElement>('thead th')].find((e) =>
        e.textContent.includes(label),
      ),
    page,
  };
}

describe('RopeTable', () => {
  beforeEach(() => localStorage.clear());

  it('sorts by a heading, then reverses, then returns to the usual order', async () => {
    const { header, names, settle, store } = await show();
    expect(names()).toEqual(['Joker', 'Tango']);
    header('Diameter')!.querySelector('button')!.click();
    await settle();
    expect(names()).toEqual(['Tango', 'Joker']);
    expect(header('Diameter')!.getAttribute('aria-sort')).toBe('ascending');
    header('Diameter')!.querySelector('button')!.click();
    await settle();
    expect(names()).toEqual(['Joker', 'Tango']);
    expect(header('Category')!.getAttribute('aria-sort')).toBeNull();
    header('Diameter')!.querySelector('button')!.click();
    await settle();
    expect(header('Diameter')!.getAttribute('aria-sort')).toBeNull();
    expect(store.filters()).toEqual(NO_FILTERS);
  });

  it('lines up decimals and marks what is unknown', async () => {
    const { page } = await show();
    expect(page.textContent).toContain('8.0');
    expect(page.textContent).toContain('–');
  });

  it('starts with the figures the chosen categories have', async () => {
    const { store } = await show();
    expect(store.shownColumns()).toContain('impactForce55kgOneStrandKn');
    store.setFilters({ categories: ['single'], search: 'nothing matches' });
    expect(store.shownColumns()).toContain('impactForce80kgOneStrandKn');
    expect(store.shownColumns()).not.toContain('impactForce55kgOneStrandKn');
    expect(store.shownColumns()).not.toContain('areaMm2');
  });

  it('keeps chosen columns, and adds any used to sort or filter', async () => {
    const { store } = await show();
    store.columns.set(['brand']);
    store.setFilters({ sort: 'areaMm2' });
    store.setRange('diameterMm', { min: 8, max: null });
    expect(store.shownColumns()).toEqual(['brand', 'diameterMm', 'areaMm2']);
    store.clearFilters();
    expect(store.shownColumns()).toEqual(['brand', 'areaMm2']);
  });
});
