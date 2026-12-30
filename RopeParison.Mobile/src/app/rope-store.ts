import { Injectable, InjectionToken, computed, inject, signal } from '@angular/core';
import { ApiError, RopeParisonV1Client } from '@api/client';
import type { RopeResponse } from '@api/types';
import { DEFAULT_VIEW, Page, View } from './link';
import { MeasureKey } from './measures';
import { Filters, NO_FILTERS, Range, parseIds, select, sheetFilterCount } from './selection';

export const COMPARE_LIMIT = 4;
const STORAGE_KEY = 'ropeparison.compare';

type RopeApi = Pick<
  RopeParisonV1Client,
  | 'getRopeSeries'
  | 'getRope'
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
  readonly compareIds = signal<readonly number[]>(this.savedCompare());
  readonly chartX = signal<MeasureKey>(DEFAULT_VIEW.x);
  readonly chartY = signal<MeasureKey>(DEFAULT_VIEW.y);
  /** Everything that a link to the list or chart carries. */
  readonly view = computed<View>(() => ({
    filters: this.filters(),
    x: this.chartX(),
    y: this.chartY(),
  }));

  readonly byId = computed(() => new Map(this.ropes().map((rope) => [rope.id, rope])));
  readonly results = computed(() => select(this.ropes(), this.filters()));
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
  setView({ filters, x, y }: View, page: Page): void {
    if (page === 'list') {
      this.filters.set(filters);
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
    try {
      localStorage.setItem(STORAGE_KEY, this.compareIds().join(','));
    } catch {
      // Private browsing can refuse storage. The choice still lasts for this visit.
    }
  }

  toggleCompare(id: number): void {
    const ids = this.compareIds();
    if (ids.includes(id)) this.setCompare(ids.filter((other) => other !== id));
    else if (!this.compareFull()) this.setCompare([...ids, id]);
  }

  private savedCompare(): number[] {
    try {
      return parseIds(localStorage.getItem(STORAGE_KEY), COMPARE_LIMIT);
    } catch {
      return [];
    }
  }
}
