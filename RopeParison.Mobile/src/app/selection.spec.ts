import type { RopeResponse } from '@api/types';
import { MEASURES, format, measure, orderLabels, read, shortTest } from './measures';
import { NO_FILTERS, parseIds, select, sheetFilterCount } from './selection';
import { niceScale } from './scale';
import { rope } from './testing';

const names = (ropes: RopeResponse[]) => ropes.map((r) => r.values.name);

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
          diameterMin: 8,
          diameterMax: 8,
        }),
      ),
    ).toEqual(['Alpine']);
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
    expect(sheetFilterCount({ ...NO_FILTERS, diameterMin: 8, diameterMax: 9, search: 'x' })).toBe(
      1,
    );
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
