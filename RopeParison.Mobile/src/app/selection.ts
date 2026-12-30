import type { ApiCategory, RopeResponse } from '@api/types';
import {
  CATEGORIES,
  MEASURE_BY_KEY,
  Measure,
  MeasureKey,
  measure,
  read,
  rounded,
} from './measures';

/** Inclusive limits, in the unit shown. */
export interface Range {
  readonly min: number | null;
  readonly max: number | null;
}

export const ANY: Range = { min: null, max: null };

export interface Filters {
  readonly search: string;
  readonly categories: readonly ApiCategory[];
  readonly brandIds: readonly number[];
  /** Only measures with at least one limit. */
  readonly ranges: Readonly<Partial<Record<MeasureKey, Range>>>;
  /** 'name', 'brand', 'category' or a measure key. */
  readonly sort: string;
  readonly descending: boolean;
}

export const NO_FILTERS: Filters = {
  search: '',
  categories: [],
  brandIds: [],
  ranges: {},
  sort: 'name',
  descending: false,
};

const fold = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

export const rangeKeys = (f: Filters): MeasureKey[] => Object.keys(f.ranges) as MeasureKey[];

/** Categories sort in the order of their buttons. */
const rank = (rope: RopeResponse) => CATEGORIES.findIndex((c) => c.code === rope.values.category);

/** An unknown value is never in range, because it can't be shown to meet the limit. */
function within(rope: RopeResponse, m: Measure, { min, max }: Range): boolean {
  const value = read(rope, m);
  if (value === null) return false;
  // A calculated 0.884 is shown as 0.88, so it has to match limits of 0.88.
  const shown = rounded(m, value);
  return (
    (min === null || Math.max(value, shown) >= min) &&
    (max === null || Math.min(value, shown) <= max)
  );
}

export function select(ropes: readonly RopeResponse[], f: Filters): RopeResponse[] {
  const words = fold(f.search).split(/\s+/).filter(Boolean);
  const ranges = rangeKeys(f).map((key) => ({ m: measure(key), range: f.ranges[key]! }));
  const matches = ropes.filter((rope) => {
    const text = fold(`${rope.brand.name} ${rope.values.name}`);
    return (
      words.every((word) => text.includes(word)) &&
      (!f.categories.length || f.categories.includes(rope.values.category)) &&
      (!f.brandIds.length || f.brandIds.includes(rope.brand.id)) &&
      ranges.every(({ m, range }) => within(rope, m, range))
    );
  });

  const byName = (a: RopeResponse, b: RopeResponse) =>
    a.values.name.localeCompare(b.values.name, 'en') || a.id - b.id;
  const direction = f.descending ? -1 : 1;
  const sortMeasure = MEASURE_BY_KEY.get(f.sort);
  return matches.sort((a, b) => {
    if (sortMeasure) {
      const x = read(a, sortMeasure);
      const y = read(b, sortMeasure);
      // Unknown values stay last in both directions.
      if (x === null || y === null) return x === y ? byName(a, b) : x === null ? 1 : -1;
      return (x - y) * direction || byName(a, b);
    }
    if (f.sort === 'brand') {
      return a.brand.name.localeCompare(b.brand.name, 'en') * direction || byName(a, b);
    }
    if (f.sort === 'category') {
      return (rank(a) - rank(b)) * direction || byName(a, b);
    }
    return byName(a, b) * direction;
  });
}

/** Filters set in the sheet. Search and category have their own visible controls. */
export const sheetFilterCount = (f: Filters): number =>
  (f.brandIds.length ? 1 : 0) + rangeKeys(f).length;

export function parseIds(text: string | null | undefined, limit: number): number[] {
  const ids = (text ?? '')
    .split(',')
    .filter((part) => /^\d{1,9}$/.test(part))
    .map(Number)
    .filter((id) => id > 0);
  return [...new Set(ids)].slice(0, limit);
}
