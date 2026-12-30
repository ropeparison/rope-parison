import { Injectable, InjectionToken, computed, inject, signal } from '@angular/core';
import { ApiError, RopeParisonV1Client } from '@api/client';
import type { RopeResponse } from '@api/types';
import { ColumnKey, COLUMNS, defaultColumns, neededColumns } from './columns';
import { DEFAULT_VIEW, Page, View } from './link';
import { MeasureKey } from './measures';
import { Filters, NO_FILTERS, Range, parseIds, select, sheetFilterCount } from './selection';

export const COMPARE_LIMIT = 4;
const STORAGE_KEY = 'ropeparison.compare';
const LAYOUT_KEY = 'ropeparison.layout';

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
  readonly compareIds = signal<readonly number[]>(parseIds(saved(STORAGE_KEY), COMPARE_LIMIT));
  readonly chartX = signal<MeasureKey>(DEFAULT_VIEW.x);
  readonly chartY = signal<MeasureKey>(DEFAULT_VIEW.y);
  /** Chosen table columns, or null for the usual ones. */
  readonly columns = signal<readonly ColumnKey[] | null>(null);
  /** Wide screens start with the table. Narrow ones always use cards. */
  readonly layout = signal<'cards' | 'table'>(saved(LAYOUT_KEY) === 'cards' ? 'cards' : 'table');
  /** Where the table was scrolled to, for coming back to it. */
  tableScroll = { left: 0, top: 0 };

  /** Everything that a link to the list or chart carries. */
  readonly view = computed<View>(() => ({
    filters: this.filters(),
    x: this.chartX(),
    y: this.chartY(),
    columns: this.columns(),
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
  readonly compared = computed(() =>
    this.compareIds()
      .map((id) => this.byId().get(id))
      .filter((rope): rope is RopeResponse => rope !== undefined),
  );
  readonly compareFull = computed(() => this.compareIds().length >= COMPARE_LIMIT);
  readonly compareParam = computed(() => this.compareIds().join(',') || null);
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
  setView({ filters, x, y, columns }: View, page: Page): void {
    if (page === 'list') {
      this.filters.set(filters);
      this.columns.set(columns);
      return;
    }
    const { sort, descending } = this.filters();
    this.filters.set({ ...filters, sort, descending });
    this.chartX.set(x);
    this.chartY.set(y);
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

  setCompare(ids: readonly number[]): void {
    this.compareIds.set(ids.slice(0, COMPARE_LIMIT));
    save(STORAGE_KEY, this.compareIds().join(','));
  }

  setLayout(layout: 'cards' | 'table'): void {
    this.layout.set(layout);
    save(LAYOUT_KEY, layout);
  }

  toggleCompare(id: number): void {
    const ids = this.compareIds();
    if (ids.includes(id)) this.setCompare(ids.filter((other) => other !== id));
    else if (!this.compareFull()) this.setCompare([...ids, id]);
  }
}
