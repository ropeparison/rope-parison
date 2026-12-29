import type { ApiCategory, RopeResponse } from '@api/types';
import { MEASURE_BY_KEY, read } from './measures';

export interface Filters {
  readonly search: string;
  readonly categories: readonly ApiCategory[];
  readonly brandIds: readonly number[];
  readonly diameterMin: number | null;
  readonly diameterMax: number | null;
  readonly weightMin: number | null;
  readonly weightMax: number | null;
  /** 'name', 'brand' or a measure key. */
  readonly sort: string;
  readonly descending: boolean;
}

export const NO_FILTERS: Filters = {
  search: '',
  categories: [],
  brandIds: [],
  diameterMin: null,
  diameterMax: null,
  weightMin: null,
  weightMax: null,
  sort: 'name',
  descending: false,
};

const fold = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

const within = (value: number, min: number | null, max: number | null) =>
  (min === null || value >= min) && (max === null || value <= max);

export function select(ropes: readonly RopeResponse[], f: Filters): RopeResponse[] {
  const words = fold(f.search).split(/\s+/).filter(Boolean);
  const matches = ropes.filter((rope) => {
    const text = fold(`${rope.brand.name} ${rope.values.name}`);
    return (
      words.every((word) => text.includes(word)) &&
      (!f.categories.length || f.categories.includes(rope.values.category)) &&
      (!f.brandIds.length || f.brandIds.includes(rope.brand.id)) &&
      within(rope.values.diameterMm, f.diameterMin, f.diameterMax) &&
      within(rope.values.massPerMetreGrams, f.weightMin, f.weightMax)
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
    return byName(a, b) * direction;
  });
}

/** Filters set in the sheet. Search and category have their own visible controls. */
export const sheetFilterCount = (f: Filters): number =>
  (f.brandIds.length ? 1 : 0) +
  (f.diameterMin !== null || f.diameterMax !== null ? 1 : 0) +
  (f.weightMin !== null || f.weightMax !== null ? 1 : 0);

export function parseIds(text: string | null | undefined, limit: number): number[] {
  const ids = (text ?? '')
    .split(',')
    .filter((part) => /^\d{1,9}$/.test(part))
    .map(Number)
    .filter((id) => id > 0);
  return [...new Set(ids)].slice(0, limit);
}
