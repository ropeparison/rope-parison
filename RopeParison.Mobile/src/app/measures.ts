import type {
  ApiCategory,
  CalculatedMeasurementsResponse,
  RopeReadValues,
  RopeResponse,
} from '@api/types';

type NumericValue = Exclude<keyof RopeReadValues, 'name' | 'category'>;
export type MeasureKey = NumericValue | keyof CalculatedMeasurementsResponse;

export interface Measure {
  readonly key: MeasureKey;
  readonly group: string;
  readonly label: string;
  /** Test load and strands. Results from different tests are not comparable. */
  readonly test?: string;
  readonly unit: string;
  readonly decimals: number;
  readonly scale?: number;
}

const ONE_55 = '55 kg, one strand';
const ONE_80 = '80 kg, one strand';
const TWO_80 = '80 kg, two strands';

const define = (
  key: MeasureKey,
  group: string,
  label: string,
  unit: string,
  decimals: number,
  test?: string,
  scale?: number,
): Measure => ({ key, group, label, unit, decimals, test, scale });

export const MEASURES: readonly Measure[] = [
  define('diameterMm', 'Size and weight', 'Diameter', 'mm', 1),
  define('massPerMetreGrams', 'Size and weight', 'Weight', 'g/m', 1),
  define('impactForce55kgOneStrandKn', 'Impact force', 'Impact force', 'kN', 1, ONE_55),
  define('impactForce80kgOneStrandKn', 'Impact force', 'Impact force', 'kN', 1, ONE_80),
  define('impactForce80kgTwoStrandKn', 'Impact force', 'Impact force', 'kN', 1, TWO_80),
  define('dropsBeforeBreak55kgOneStrand', 'Drops before break', 'Drops', '', 0, ONE_55),
  define('dropsBeforeBreak80kgOneStrand', 'Drops before break', 'Drops', '', 0, ONE_80),
  define('dropsBeforeBreak80kgTwoStrand', 'Drops before break', 'Drops', '', 0, TWO_80),
  define(
    'dynamicElongation55kgOneStrandPercentage',
    'Dynamic elongation',
    'Dynamic elongation',
    '%',
    1,
    ONE_55,
  ),
  define(
    'dynamicElongation80kgOneStrandPercentage',
    'Dynamic elongation',
    'Dynamic elongation',
    '%',
    1,
    ONE_80,
  ),
  define(
    'dynamicElongation80kgTwoStrandPercentage',
    'Dynamic elongation',
    'Dynamic elongation',
    '%',
    1,
    TWO_80,
  ),
  define(
    'staticElongation80kgOneStrandPercentage',
    'Static elongation',
    'Static elongation',
    '%',
    1,
    ONE_80,
  ),
  define(
    'staticElongation80kgTwoStrandPercentage',
    'Static elongation',
    'Static elongation',
    '%',
    1,
    TWO_80,
  ),
  define('sheathPercentage', 'Sheath', 'Sheath share', '%', 0),
  // The API leaves this unit unset because the source data disagrees about it.
  define('sheathSlippage', 'Sheath', 'Sheath slippage', '', 1),
  define('radialSheathThicknessMm', 'Sheath', 'Sheath thickness (estimate)', 'mm', 2),
  define('areaMm2', 'Construction', 'Cross-section', 'mm²', 1),
  define('sheathAreaMm2', 'Construction', 'Sheath area', 'mm²', 1),
  define('coreAreaMm2', 'Construction', 'Core area', 'mm²', 1),
  define('coreDiameterMm', 'Construction', 'Core diameter', 'mm', 1),
  // Stored as g/mm³, which is unreadably small.
  define('densityGramsPerMm3', 'Construction', 'Density', 'g/cm³', 2, undefined, 1000),
];

export const MEASURE_BY_KEY = new Map<string, Measure>(MEASURES.map((m) => [m.key, m]));

export const MEASURE_GROUPS = [...new Set(MEASURES.map((m) => m.group))].map((name) => ({
  name,
  measures: MEASURES.filter((m) => m.group === name),
}));

export const measure = (key: MeasureKey): Measure => MEASURE_BY_KEY.get(key)!;

/** The number as displayed, or null when it is unknown or does not apply. */
export function read(rope: RopeResponse, m: Measure): number | null {
  const all = { ...rope.values, ...rope.calculated };
  const value = all[m.key];
  return value === null || value === undefined ? null : value * (m.scale ?? 1);
}

export function format(m: Measure, value: number | null): string {
  if (value === null) return '–';
  const text = value.toLocaleString('en-GB', { maximumFractionDigits: m.decimals });
  return m.unit === '%' ? `${text}%` : m.unit ? `${text} ${m.unit}` : text;
}

const STEPS: Partial<Record<MeasureKey, number>> = {
  massPerMetreGrams: 1,
  dynamicElongation55kgOneStrandPercentage: 0.5,
  dynamicElongation80kgOneStrandPercentage: 0.5,
  dynamicElongation80kgTwoStrandPercentage: 0.5,
  staticElongation80kgOneStrandPercentage: 0.5,
  staticElongation80kgTwoStrandPercentage: 0.5,
  radialSheathThicknessMm: 0.05,
  areaMm2: 1,
  sheathAreaMm2: 1,
  coreAreaMm2: 1,
};

/** How far one press of an arrow moves a limit. The rest move by the last digit shown. */
export const stepOf = (m: Measure): number => STEPS[m.key] ?? 10 ** -m.decimals;

/** The next multiple of the step above or below a value, never below zero. */
export function stepFrom(m: Measure, value: number, up: boolean): number {
  const steps = value / stepOf(m);
  const next = up ? Math.floor(steps + 1e-6) + 1 : Math.ceil(steps - 1e-6) - 1;
  return Number((Math.max(0, next) * stepOf(m)).toFixed(m.decimals));
}

/** The number people see, for matching a typed limit against a calculated value. */
export const rounded = (m: Measure, value: number): number =>
  Number(value.toLocaleString('en-GB', { maximumFractionDigits: m.decimals, useGrouping: false }));

/** Fits on one line in a list card. */
export const shortTest = (m: Measure): string =>
  (m.test ?? '').replace('one strand', '1 strand').replace('two strands', '2 strands');

/** Names for ascending and descending order. */
export function orderLabels(sort: string): readonly [string, string] {
  switch (sort) {
    case 'name':
    case 'brand':
      return ['A to Z', 'Z to A'];
    case 'category':
      return ['Single first', 'Triple first'];
    case 'diameterMm':
      return ['Thinnest first', 'Thickest first'];
    case 'massPerMetreGrams':
      return ['Lightest first', 'Heaviest first'];
    default:
      return ['Lowest first', 'Highest first'];
  }
}

export const fullLabel = (m: Measure): string => (m.test ? `${m.label}, ${m.test}` : m.label);

export const axisLabel = (m: Measure): string =>
  m.unit ? `${fullLabel(m)} (${m.unit})` : fullLabel(m);

export const CATEGORIES: readonly { code: ApiCategory; label: string }[] = [
  { code: 'single', label: 'Single' },
  { code: 'half', label: 'Half' },
  { code: 'twin', label: 'Twin' },
  { code: 'halfTwin', label: 'Half and twin' },
  { code: 'triple', label: 'Triple' },
];

export const categoryLabel = (code: ApiCategory): string =>
  CATEGORIES.find((c) => c.code === code)?.label ?? code;

/** What a rope is certified for. Half and twin covers two uses, and triple all three. */
export function certifiedUses(code: ApiCategory): readonly ('single' | 'half' | 'twin')[] {
  if (code === 'triple') return ['single', 'half', 'twin'];
  return code === 'halfTwin' ? ['half', 'twin'] : [code];
}

/** The impact and drop tests that best represent each category. */
export function headline(code: ApiCategory): { impact: Measure; drops: Measure } {
  switch (code) {
    case 'half':
    case 'halfTwin':
      return {
        impact: measure('impactForce55kgOneStrandKn'),
        drops: measure('dropsBeforeBreak55kgOneStrand'),
      };
    case 'twin':
      return {
        impact: measure('impactForce80kgTwoStrandKn'),
        drops: measure('dropsBeforeBreak80kgTwoStrand'),
      };
    default:
      return {
        impact: measure('impactForce80kgOneStrandKn'),
        drops: measure('dropsBeforeBreak80kgOneStrand'),
      };
  }
}
