import type { RopeResponse } from '@api/types';
import { MEASURES, MeasureKey, read } from './measures';
import { Filters, rangeKeys } from './selection';

/** A table column. The name is always shown, so it isn't one of these. */
export type ColumnKey = 'brand' | 'category' | MeasureKey;

export const COLUMNS: readonly ColumnKey[] = ['brand', 'category', ...MEASURES.map((m) => m.key)];

/** Estimates and sizes worked out from other figures. They can be added when wanted. */
const EXTRA: ReadonlySet<ColumnKey> = new Set<ColumnKey>([
  'radialSheathThicknessMm',
  'areaMm2',
  'sheathAreaMm2',
  'coreAreaMm2',
  'coreDiameterMm',
  'densityGramsPerMm3',
]);

/**
 * Every recorded figure that ropes in the chosen categories have. Search and ranges are ignored, so
 * that columns don't come and go during typing.
 */
export function defaultColumns(ropes: readonly RopeResponse[], filters: Filters): ColumnKey[] {
  const inCategory = ropes.filter(
    ({ values }) => !filters.categories.length || filters.categories.includes(values.category),
  );
  const known = MEASURES.filter(
    (m) => !EXTRA.has(m.key) && inCategory.some((rope) => read(rope, m) !== null),
  );
  return ['brand', 'category', ...known.map((m) => m.key)];
}

/** Columns that explain the order or the matches, so they show whether chosen or not. */
export function neededColumns(filters: Filters): ColumnKey[] {
  const sort = COLUMNS.find((key) => key === filters.sort);
  return [...(sort ? [sort] : []), ...rangeKeys(filters)];
}
