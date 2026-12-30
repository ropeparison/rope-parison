import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { DEFAULT_VIEW, Page, View, fromParams, toParams } from './link';
import { MEASURES } from './measures';
import { ROPE_API, RopeStore } from './rope-store';
import { NO_FILTERS } from './selection';
import { rope } from './testing';

const read = (query: string, page: Page = 'list') => {
  const params = new URLSearchParams(query);
  return fromParams((name) => params.get(name), page, new Set([12, 15]));
};

describe('links', () => {
  const full: View = {
    filters: {
      search: 'core',
      categories: ['half', 'halfTwin'],
      brandIds: [12, 15],
      ranges: {
        diameterMm: { min: 8, max: 9.5 },
        impactForce80kgOneStrandKn: { min: null, max: 8.5 },
        radialSheathThicknessMm: { min: 0.85, max: null },
      },
      sort: 'massPerMetreGrams',
      descending: true,
    },
    x: DEFAULT_VIEW.x,
    y: DEFAULT_VIEW.y,
    columns: ['category', 'massPerMetreGrams'],
    ropes: null,
  };

  it('uses short names and leaves out the defaults', () => {
    expect(toParams(DEFAULT_VIEW, 'list')).toEqual({});
    expect(toParams(DEFAULT_VIEW, 'chart')).toEqual({});
    expect(toParams(full, 'list')).toEqual({
      q: 'core',
      category: 'half,half-twin',
      brand: '12,15',
      diameter: '8-9.5',
      'impact-80': '-8.5',
      'sheath-thickness': '0.85-',
      sort: 'weight-desc',
      columns: 'category,weight',
    });
    // The chart has no columns or order.
    expect(toParams(full, 'chart')['columns']).toBeUndefined();
  });

  it('reads back what it writes, for every measurement', () => {
    expect(read(new URLSearchParams(toParams(full, 'list')).toString())).toEqual(full);
    for (const { key } of MEASURES) {
      const view: View = {
        filters: { ...NO_FILTERS, ranges: { [key]: { min: 1, max: null } } },
        x: key,
        y: key,
        columns: null,
        ropes: [7, 3],
      };
      const query = new URLSearchParams(toParams(view, 'chart')).toString();
      expect(read(query, 'chart')).toEqual(view);
    }
  });

  it('ignores what it does not recognise', () => {
    const query =
      'category=wet,twin&brand=12,99,x&diameter=thin&weight=-&sheath=1-2-3&sort=colour-desc&x=no';
    expect(read(query)).toEqual({
      ...DEFAULT_VIEW,
      filters: { ...NO_FILTERS, categories: ['twin'], brandIds: [12] },
    });
    expect(read(query, 'chart').x).toBe(DEFAULT_VIEW.x);
    expect(read('columns=colour').columns).toBeNull();
    expect(read('columns=weight,colour,brand').columns).toEqual(['brand', 'massPerMetreGrams']);
    expect(read('columns=none').columns).toEqual([]);
  });
});

describe('addresses', () => {
  beforeEach(() => localStorage.clear());

  async function open(address: string) {
    const items = [
      rope(1, 'A', 'Thin', { diameterMm: 8, category: 'half' }),
      rope(2, 'A', 'Thick', { diameterMm: 11 }),
    ];
    TestBed.configureTestingModule({
      providers: [
        { provide: ROPE_API, useValue: { getRopeSeries: async () => ({ items }) } },
        provideRouter(routes, withComponentInputBinding()),
      ],
    });
    const store = TestBed.inject(RopeStore);
    await store.load();
    const harness = await RouterTestingHarness.create(address);
    await harness.fixture.whenStable();
    return { store, harness, url: () => TestBed.inject(Router).url };
  }

  it('opens a shared list, then follows each change', async () => {
    const { store, harness, url } = await open('/?category=half&sort=diameter-desc');
    expect(store.results().map((r) => r.id)).toEqual([1]);
    store.clearFilters();
    await harness.fixture.whenStable();
    expect(url()).toBe('/?sort=diameter-desc');
    // A plain link back to the list keeps the settings and puts them back in the address.
    store.setFilters({ categories: ['single'] });
    await harness.navigateByUrl('/rope/1');
    await harness.navigateByUrl('/');
    await harness.fixture.whenStable();
    expect(store.results().map((r) => r.id)).toEqual([2]);
    await vi.waitFor(() => expect(url()).toBe('/?category=single&sort=diameter-desc'));
  });

  it('opens a chart of someone’s picks, and drops them when the switch is off', async () => {
    const { store, harness, url } = await open('/chart?ropes=2,1');
    expect(store.picks()).toEqual([2, 1]);
    expect(store.onlyPicks()).toBe(true);
    store.togglePick(1);
    await vi.waitFor(() => expect(url()).toBe('/chart?ropes=2'));
    expect(harness.routeNativeElement!.textContent).toContain('1 rope shown');
    store.setFilters({ categories: ['half'] });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement!.textContent).toContain('The filters hide 1 of your picks');
    store.clearFilters();
    store.setPicks([]);
    await vi.waitFor(() => expect(url()).toBe('/chart'));
    expect(harness.routeNativeElement!.textContent).toContain('2 ropes shown');
  });

  it('never cancels a page that is opening', async () => {
    const { store, url } = await open('/');
    const router = TestBed.inject(Router);
    let arrive = () => {};
    const slow = { x: () => new Promise<void>((resolve) => (arrive = resolve)) };
    router.resetConfig([
      { path: 'rope/:id', children: [], resolve: slow },
      ...router.config.filter((r) => r.path !== 'rope/:id'),
    ]);
    store.setFilters({ search: 't' });
    await vi.waitFor(() => expect(url()).toBe('/?q=t'));
    store.setFilters({ search: 'th' });
    const opening = router.navigateByUrl('/rope/1');
    await new Promise((resolve) => setTimeout(resolve, 600));
    arrive();
    expect(await opening).toBe(true);
    expect(url()).toBe('/rope/1');
  });

  it('keeps everything typed while the address catches up', async () => {
    const { store, harness, url } = await open('/');
    for (const search of ['t', 'th', 'thi', 'thin ']) {
      store.setFilters({ search });
      await harness.fixture.whenStable();
      expect(store.filters().search).toBe(search);
    }
    await vi.waitFor(() => expect(url()).toBe('/?q=thin'));
    expect(store.filters().search).toBe('thin ');
  });
});
