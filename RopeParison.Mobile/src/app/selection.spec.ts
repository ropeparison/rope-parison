import type { RopeResponse } from '@api/types';
import {
  MEASURES,
  certifiedUses,
  format,
  measure,
  orderLabels,
  read,
  shortTest,
  stepFrom,
} from './measures';
import { Filters, NO_FILTERS, parseIds, select, sheetFilterCount } from './selection';
import { niceScale } from './scale';
import { rope } from './testing';

const names = (ropes: RopeResponse[]) => ropes.map((r) => r.values.name);

it('shows a rope end mark for each certified use', () => {
  expect(certifiedUses('single')).toEqual(['single']);
  expect(certifiedUses('halfTwin')).toEqual(['half', 'twin']);
  expect(certifiedUses('triple')).toEqual(['single', 'half', 'twin']);
});

describe('select', () => {
  const ropes = [
    rope(1, 'Béal', 'Joker', { category: 'triple', diameterMm: 9.1, sheathPercentage: 40 }),
    rope(2, 'Mammut', 'Crag', { diameterMm: 9.8, sheathPercentage: null }),
    rope(3, 'Mammut', 'Alpine', { category: 'half', diameterMm: 8, sheathPercentage: 45 }),
  ];

  it('sorts by name by default and leaves its input alone', () => {
    expect(names(select(ropes, NO_FILTERS))).toEqual(['Alpine', 'Crag', 'Joker']);
    expect(names(ropes)).toEqual(['Joker', 'Crag', 'Alpine']);
  });

  it('matches every word across brand and name, ignoring accents and case', () => {
    expect(names(select(ropes, { ...NO_FILTERS, search: ' beal JOK ' }))).toEqual(['Joker']);
    expect(select(ropes, { ...NO_FILTERS, search: 'mammut joker' })).toEqual([]);
  });

  it('combines category, brand and inclusive ranges', () => {
    expect(names(select(ropes, { ...NO_FILTERS, categories: ['half', 'triple'] }))).toEqual([
      'Alpine',
      'Joker',
    ]);
    expect(
      names(
        select(ropes, {
          ...NO_FILTERS,
          brandIds: [ropes[1].brand.id],
          ranges: { diameterMm: { min: 8, max: 8 } },
        }),
      ),
    ).toEqual(['Alpine']);
  });

  it('limits any measurement and leaves out ropes without that figure', () => {
    const only = (min: number | null, max: number | null) =>
      names(select(ropes, { ...NO_FILTERS, ranges: { sheathPercentage: { min, max } } }));
    expect(only(41, null)).toEqual(['Alpine']);
    expect(only(null, 50)).toEqual(['Alpine', 'Joker']);
    expect(only(0, null)).toEqual(['Alpine', 'Joker']);
  });

  it('keeps each test separate', () => {
    const tested = [
      rope(1, 'A', 'One strand', { impactForce80kgOneStrandKn: 8 }),
      rope(2, 'A', 'Two strands', { impactForce80kgTwoStrandKn: 8 }),
    ];
    const ranges = { impactForce80kgTwoStrandKn: { min: 7, max: 9 } };
    expect(names(select(tested, { ...NO_FILTERS, ranges }))).toEqual(['Two strands']);
  });

  it('matches calculated values as shown, in the unit shown', () => {
    const calculated = [
      rope(1, 'A', 'B', {}, { radialSheathThicknessMm: 0.8838, densityGramsPerMm3: 0.000842 }),
    ];
    const found = (ranges: Filters['ranges']) =>
      select(calculated, { ...NO_FILTERS, ranges }).length;
    expect(found({ radialSheathThicknessMm: { min: 0.88, max: 0.88 } })).toBe(1);
    expect(found({ radialSheathThicknessMm: { min: 0.89, max: null } })).toBe(0);
    expect(found({ densityGramsPerMm3: { min: 0.84, max: 0.84 } })).toBe(1);
  });

  it('keeps unknown values last in both directions', () => {
    const sort = { ...NO_FILTERS, sort: 'sheathPercentage' };
    expect(names(select(ropes, sort))).toEqual(['Joker', 'Alpine', 'Crag']);
    expect(names(select(ropes, { ...sort, descending: true }))).toEqual([
      'Alpine',
      'Joker',
      'Crag',
    ]);
  });

  it('counts a range once', () => {
    const ranges = { diameterMm: { min: 8, max: 9 } };
    expect(sheetFilterCount({ ...NO_FILTERS, ranges, search: 'x' })).toBe(1);
  });
});

describe('measures', () => {
  it('has unique keys and never shows an unknown value as zero', () => {
    expect(new Set(MEASURES.map((m) => m.key)).size).toBe(MEASURES.length);
    expect(format(measure('sheathPercentage'), null)).toBe('–');
    expect(format(measure('sheathPercentage'), 0)).toBe('0%');
  });

  it('names the order for each kind of sort and shortens test notes', () => {
    expect(orderLabels('massPerMetreGrams')).toEqual(['Lightest first', 'Heaviest first']);
    expect(orderLabels('brand')[1]).toBe('Z to A');
    expect(shortTest(measure('impactForce80kgTwoStrandKn'))).toBe('80 kg, 2 strands');
    expect(shortTest(measure('diameterMm'))).toBe('');
  });

  it('steps to the next round limit, and never below zero', () => {
    const step = (key: Parameters<typeof measure>[0], from: number) => [
      stepFrom(measure(key), from, false),
      stepFrom(measure(key), from, true),
    ];
    expect(step('diameterMm', 6.9)).toEqual([6.8, 7]);
    expect(step('massPerMetreGrams', 84)).toEqual([83, 85]);
    expect(step('dynamicElongation55kgOneStrandPercentage', 7.6)).toEqual([7.5, 8]);
    expect(step('radialSheathThicknessMm', 1.43)).toEqual([1.4, 1.45]);
    expect(step('densityGramsPerMm3', 0.71)).toEqual([0.7, 0.72]);
    expect(step('sheathSlippage', 0)).toEqual([0, 0.1]);
  });

  it('converts density to g/cm³', () => {
    const r = rope(1, 'A', 'B', {}, { densityGramsPerMm3: 0.000842 });
    const density = measure('densityGramsPerMm3');
    expect(format(density, read(r, density))).toBe('0.84 g/cm³');
  });
});

describe('parseIds', () => {
  it('drops malformed, repeated and surplus ids', () => {
    expect(parseIds('3,3,x,-1,0,1e3,4,5,6,7', 4)).toEqual([3, 4, 5, 6]);
    expect(parseIds(undefined, 4)).toEqual([]);
  });
});

describe('niceScale', () => {
  it('encloses the data with round ticks', () => {
    expect(niceScale([7.3, 11.2], 5)).toEqual({ min: 7, max: 12, ticks: [7, 8, 9, 10, 11, 12] });
  });

  it('copes with one repeated value and with none', () => {
    const one = niceScale([5, 5], 5);
    expect(one.min).toBeLessThan(5);
    expect(one.max).toBeGreaterThan(5);
    expect(niceScale([], 5).max).toBe(1);
  });
});
