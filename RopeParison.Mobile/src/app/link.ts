import { DestroyRef, Signal, effect, inject, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import type { ApiCategory } from '@api/types';
import { COLUMNS, ColumnKey } from './columns';
import { CATEGORIES, MEASURES, MeasureKey } from './measures';
import { PICK_LIMIT, RopeStore } from './rope-store';
import { Filters, NO_FILTERS, Range, parseIds } from './selection';

/**
 * Public names, shared with the classic site's links (ComparisonFields.cs). Links that people have
 * saved depend on them, so add names but don't change them.
 */
const NAMES: Record<MeasureKey, string> = {
  diameterMm: 'diameter',
  massPerMetreGrams: 'weight',
  impactForce55kgOneStrandKn: 'impact-55',
  impactForce80kgOneStrandKn: 'impact-80',
  impactForce80kgTwoStrandKn: 'impact-80-pair',
  dropsBeforeBreak55kgOneStrand: 'drops-55',
  dropsBeforeBreak80kgOneStrand: 'drops-80',
  dropsBeforeBreak80kgTwoStrand: 'drops-80-pair',
  dynamicElongation55kgOneStrandPercentage: 'dynamic-55',
  dynamicElongation80kgOneStrandPercentage: 'dynamic-80',
  dynamicElongation80kgTwoStrandPercentage: 'dynamic-80-pair',
  staticElongation80kgOneStrandPercentage: 'static-80',
  staticElongation80kgTwoStrandPercentage: 'static-80-pair',
  sheathPercentage: 'sheath',
  sheathSlippage: 'slippage',
  radialSheathThicknessMm: 'sheath-thickness',
  areaMm2: 'area',
  sheathAreaMm2: 'sheath-area',
  coreAreaMm2: 'core-area',
  coreDiameterMm: 'core-diameter',
  densityGramsPerMm3: 'density',
};
const KEYS = new Map(MEASURES.map(({ key }) => [NAMES[key], key]));
const columnName = (key: string) => NAMES[key as MeasureKey] ?? key;
const categoryName = (code: ApiCategory) => (code === 'halfTwin' ? 'half-twin' : code);

/** What a link to the list or chart carries. */
export interface View {
  readonly filters: Filters;
  readonly x: MeasureKey;
  readonly y: MeasureKey;
  /** Table columns, or null for the usual ones. */
  readonly columns: readonly ColumnKey[] | null;
  /** The picks, when the chart shows only those. */
  readonly ropes: readonly number[] | null;
}
export const DEFAULT_VIEW: View = {
  filters: NO_FILTERS,
  x: 'diameterMm',
  y: 'massPerMetreGrams',
  columns: null,
  ropes: null,
};

export type Page = 'list' | 'chart';
type Params = Record<string, string>;

/** The settings that differ from the defaults, in a fixed order. */
export function toParams({ filters, x, y, columns, ropes }: View, page: Page): Params {
  const params: Params = {};
  const search = filters.search.trim();
  if (search) params['q'] = search;
  const categories = CATEGORIES.filter(({ code }) => filters.categories.includes(code));
  if (categories.length) params['category'] = categories.map((c) => categoryName(c.code)).join();
  if (filters.brandIds.length) params['brand'] = [...filters.brandIds].sort((a, b) => a - b).join();
  for (const { key } of MEASURES) {
    const range = filters.ranges[key];
    if (range) params[NAMES[key]] = `${range.min ?? ''}-${range.max ?? ''}`;
  }
  if (page === 'chart') {
    if (x !== DEFAULT_VIEW.x) params['x'] = NAMES[x];
    if (y !== DEFAULT_VIEW.y) params['y'] = NAMES[y];
    if (ropes?.length) params['ropes'] = ropes.join();
  } else {
    if (filters.sort !== NO_FILTERS.sort || filters.descending) {
      params['sort'] = columnName(filters.sort) + (filters.descending ? '-desc' : '');
    }
    if (columns) params['columns'] = columns.map(columnName).join() || 'none';
  }
  return params;
}

function parseRange(text: string | null): Range | null {
  const match = /^(\d{1,9}(?:\.\d{1,9})?)?-(\d{1,9}(?:\.\d{1,9})?)?$/.exec(text ?? '');
  if (!match || text === '-') return null;
  const limit = (part: string | undefined) => (part === undefined ? null : Number(part));
  return { min: limit(match[1]), max: limit(match[2]) };
}

/** Reads a link, leaving out anything it doesn't recognise. */
export function fromParams(
  get: (name: string) => string | null,
  page: Page,
  brandIds: ReadonlySet<number>,
): View {
  const categories = (get('category') ?? '').split(',');
  const ranges: Partial<Record<MeasureKey, Range>> = {};
  for (const { key } of MEASURES) {
    const range = parseRange(get(NAMES[key]));
    if (range) ranges[key] = range;
  }
  const [, sort, descending] = /^(.*?)(-desc)?$/.exec((page === 'list' && get('sort')) || '') ?? [];
  const sortKey = sort === 'name' ? sort : COLUMNS.find((key) => columnName(key) === sort);
  const names = (page === 'list' && get('columns')?.split(',')) || [];
  const columns = COLUMNS.filter((key) => names.includes(columnName(key)));
  const ropes = page === 'chart' ? parseIds(get('ropes'), PICK_LIMIT) : [];
  return {
    filters: {
      search: (get('q') ?? '').slice(0, 100),
      categories: CATEGORIES.map((c) => c.code).filter((code) =>
        categories.includes(categoryName(code)),
      ),
      brandIds: parseIds(get('brand'), 500).filter((id) => brandIds.has(id)),
      ranges,
      sort: sortKey ?? NO_FILTERS.sort,
      descending: !!sortKey && !!descending,
    },
    x: (page === 'chart' && KEYS.get(get('x') ?? '')) || DEFAULT_VIEW.x,
    y: (page === 'chart' && KEYS.get(get('y') ?? '')) || DEFAULT_VIEW.y,
    columns: columns.length || names[0] === 'none' ? columns : null,
    ropes: ropes.length ? ropes : null,
  };
}

/** Safari refuses more than 100 address changes in 30 seconds. */
const WRITE_GAP = 350;

/**
 * Keeps the address and the store in step, so the address can be shared or bookmarked at any time.
 * An address with settings replaces those in the store. A bare one, such as a link back to the
 * list, keeps them. Call from the constructor of the page.
 */
export function syncAddress(page: Page): void {
  const store = inject(RopeStore);
  const router = inject(Router);
  const route = inject(ActivatedRoute);
  const address: Signal<{ get(name: string): string | null }> = toSignal(route.queryParamMap, {
    requireSync: true,
  });
  const text = (params: Params) => new URLSearchParams(params).toString();
  const read = () =>
    fromParams((name) => address().get(name), page, new Set(store.brands().map((b) => b.id)));

  let written: string | null = null;
  let last = 0;
  let timer: ReturnType<typeof setTimeout> | undefined;
  inject(DestroyRef).onDestroy(() => clearTimeout(timer));

  effect(() => {
    const view = read();
    const found = text(toParams(view, page));
    // Someone may have typed more since this page wrote the address, so don't read that back.
    if (found === written) return;
    written = null;
    if (found) untracked(() => store.setView(view, page));
  });
  effect(() => {
    const params = toParams(store.view(), page);
    const wanted = text(params);
    const same = wanted === text(toParams(read(), page));
    clearTimeout(timer);
    if (same) return;
    const write = () => {
      // Writing now would cancel a page that is still opening. If it opens, this page goes away.
      if (router.currentNavigation()) {
        timer = setTimeout(write, 50);
        return;
      }
      written = wanted;
      last = Date.now();
      void router.navigate([], {
        relativeTo: route,
        queryParams: params,
        replaceUrl: true,
        scroll: 'manual',
      });
    };
    const wait = last + WRITE_GAP - Date.now();
    if (wait > 0) timer = setTimeout(write, wait);
    else untracked(write);
  });
}
