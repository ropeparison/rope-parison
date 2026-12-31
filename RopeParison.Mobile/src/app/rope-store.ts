import { Injectable, InjectionToken, computed, inject, signal } from '@angular/core';
import { ApiError, RopeParisonV1Client } from '@api/client';
import type { RopeResponse } from '@api/types';
import { ColumnKey, COLUMNS, defaultColumns, neededColumns } from './columns';
import { DEFAULT_VIEW, Page, View } from './link';
import { MeasureKey } from './measures';
import { Filters, NO_FILTERS, Range, parseIds, select, sheetFilterCount } from './selection';

/** How many picked ropes fit side by side. */
export const COMPARE_LIMIT = 4;
/** Keeps links to a set of picks short enough to share. */
export const PICK_LIMIT = 100;
const STORAGE_KEY = 'ropeparison.compare';
const LAYOUT_KEY = 'ropeparison.layout';
const SMALL_LAYOUT_KEY = 'ropeparison.layout.small';
export type Layout = 'cards' | 'table';

function saved(key: string): string | null {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

function save(key: string, value: string): void {
  try {
    localStorage.setItem(key, value);
  } catch {
    // Private browsing can refuse storage. The choice still lasts for this visit.
  }
}

type RopeApi = Pick<
  RopeParisonV1Client,
  | 'getRopeSeries'
  | 'getRope'
  | 'getRopeSubmissions'
  | 'getBrands'
  | 'getMetadata'
  | 'createRopeSubmission'
  | 'editRopeSubmission'
>;

export const ROPE_API = new InjectionToken<RopeApi>('Rope API', {
  providedIn: 'root',
  // Browsers reject fetch when it is called as a method of another object, so wrap it.
  factory: () => new RopeParisonV1Client('', (input, init) => fetch(input, init)),
});

export function describe(error: unknown): string {
  if (error instanceof ApiError) {
    return error.retryAfterSeconds
      ? `Too many requests. Try again in ${error.retryAfterSeconds} seconds.`
      : error.problem.detail;
  }
  return 'Check your connection and try again.';
}

/**
 * Loads every published rope once and filters in memory. The whole set is small, so search and
 * filters respond immediately and need no further requests on a poor signal.
 */
@Injectable({ providedIn: 'root' })
export class RopeStore {
  private readonly api = inject(ROPE_API);

  readonly status = signal<'idle' | 'loading' | 'ready' | 'failed'>('idle');
  readonly error = signal('');
  readonly ropes = signal<readonly RopeResponse[]>([]);
  readonly filters = signal<Filters>(NO_FILTERS);
  /** The ropes someone has picked, in the order they are compared. */
  readonly picks = signal<readonly number[]>(parseIds(saved(STORAGE_KEY), PICK_LIMIT));
  /** Whether the chart leaves out every other rope. */
  readonly onlyPicks = signal(false);
  readonly chartX = signal<MeasureKey>(DEFAULT_VIEW.x);
  readonly chartY = signal<MeasureKey>(DEFAULT_VIEW.y);
  /** Chosen table columns, or null for the usual ones. */
  readonly columns = signal<readonly ColumnKey[] | null>(null);
  /** Wide screens start with the table. */
  readonly layout = signal<Layout>(saved(LAYOUT_KEY) === 'cards' ? 'cards' : 'table');
  /** Small screens start with cards, whatever was chosen on a wide one. */
  readonly smallLayout = signal<Layout>(saved(SMALL_LAYOUT_KEY) === 'table' ? 'table' : 'cards');
  /** Where the table was scrolled to, for coming back to it. */
  tableScroll = { left: 0, top: 0 };

  /** Everything that a link to the list or chart carries. */
  readonly view = computed<View>(() => ({
    filters: this.filters(),
    x: this.chartX(),
    y: this.chartY(),
    columns: this.columns(),
    ropes: this.onlyPicks() ? this.picks() : null,
  }));

  readonly byId = computed(() => new Map(this.ropes().map((rope) => [rope.id, rope])));
  readonly results = computed(() => select(this.ropes(), this.filters()));
  readonly shownColumns = computed(() => {
    const filters = this.filters();
    const shown = new Set([
      ...(this.columns() ?? defaultColumns(this.ropes(), filters)),
      ...neededColumns(filters),
    ]);
    return COLUMNS.filter((key) => shown.has(key));
  });
  readonly sheetFilters = computed(() => sheetFilterCount(this.filters()));
  readonly filtered = computed(
    () =>
      this.sheetFilters() > 0 ||
      this.filters().search.trim() !== '' ||
      this.filters().categories.length > 0,
  );
  readonly pickedRopes = computed(() =>
    this.picks()
      .map((id) => this.byId().get(id))
      .filter((rope): rope is RopeResponse => rope !== undefined),
  );
  /** The picks shown side by side. */
  readonly compared = computed(() => this.pickedRopes().slice(0, COMPARE_LIMIT));
  readonly picksFull = computed(() => this.picks().length >= PICK_LIMIT);
  readonly picksParam = computed(() => this.picks().join(',') || null);
  readonly brands = computed(() => {
    const brands = new Map<number, { id: number; name: string; count: number }>();
    for (const { brand } of this.ropes()) {
      const entry = brands.get(brand.id) ?? { ...brand, count: 0 };
      entry.count++;
      brands.set(brand.id, entry);
    }
    return [...brands.values()].sort((a, b) => a.name.localeCompare(b.name, 'en'));
  });

  async load(): Promise<void> {
    if (this.status() === 'loading' || this.status() === 'ready') return;
    this.status.set('loading');
    try {
      const { items } = await this.api.getRopeSeries({});
      this.ropes.set(items);
      this.status.set('ready');
    } catch (error) {
      this.error.set(describe(error));
      this.status.set('failed');
    }
  }

  setFilters(change: Partial<Filters>): void {
    this.filters.update((current) => ({ ...current, ...change }));
  }

  /** Opens a link. The list doesn't set the chart's axes, and the chart doesn't set the order. */
  setView({ filters, x, y, columns, ropes }: View, page: Page): void {
    if (page === 'list') {
      this.filters.set(filters);
      this.columns.set(columns);
      return;
    }
    const { sort, descending } = this.filters();
    this.filters.set({ ...filters, sort, descending });
    this.chartX.set(x);
    this.chartY.set(y);
    if (ropes) this.setPicks(ropes);
    this.onlyPicks.set(!!ropes);
  }

  setRange(key: MeasureKey, range: Range): void {
    const { [key]: _, ...ranges } = this.filters().ranges;
    const empty = range.min === null && range.max === null;
    this.setFilters({ ranges: empty ? ranges : { ...ranges, [key]: range } });
  }

  clearFilters(): void {
    const { sort, descending } = this.filters();
    this.filters.set({ ...NO_FILTERS, sort, descending });
  }

  setPicks(ids: readonly number[]): void {
    this.picks.set(ids.slice(0, PICK_LIMIT));
    save(STORAGE_KEY, this.picks().join(','));
    // Otherwise the next pick would empty the chart of everything else.
    if (!ids.length) this.onlyPicks.set(false);
  }

  setLayout(layout: Layout): void {
    this.layout.set(layout);
    save(LAYOUT_KEY, layout);
  }

  setSmallLayout(layout: Layout): void {
    this.smallLayout.set(layout);
    save(SMALL_LAYOUT_KEY, layout);
  }

  togglePick(id: number): void {
    const ids = this.picks();
    if (ids.includes(id)) this.setPicks(ids.filter((other) => other !== id));
    else if (!this.picksFull()) this.setPicks([...ids, id]);
  }

  /** Moves a pick to the front, so that it is one of those shown side by side. */
  showPick(id: number): void {
    this.setPicks([id, ...this.picks().filter((other) => other !== id)]);
  }
}
