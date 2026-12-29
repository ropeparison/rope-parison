import type { CalculatedMeasurementsResponse, RopeReadValues, RopeResponse } from '@api/types';

/** A rope for tests, with every optional value unknown unless given. */
export function rope(
  id: number,
  brand: string,
  name: string,
  values: Partial<RopeReadValues> = {},
  calculated: Partial<CalculatedMeasurementsResponse> = {},
): RopeResponse {
  return {
    id,
    version: 'AAAAAAAAAAE=',
    brand: { id: [...brand].reduce((sum, c) => sum + c.charCodeAt(0), 0), name: brand },
    verified: true,
    values: {
      name,
      category: 'single',
      diameterMm: 9.5,
      massPerMetreGrams: 60,
      sheathPercentage: null,
      sheathSlippage: null,
      impactForce55kgOneStrandKn: null,
      impactForce80kgOneStrandKn: null,
      impactForce80kgTwoStrandKn: null,
      staticElongation80kgOneStrandPercentage: null,
      staticElongation80kgTwoStrandPercentage: null,
      dynamicElongation55kgOneStrandPercentage: null,
      dynamicElongation80kgOneStrandPercentage: null,
      dynamicElongation80kgTwoStrandPercentage: null,
      dropsBeforeBreak55kgOneStrand: null,
      dropsBeforeBreak80kgOneStrand: null,
      dropsBeforeBreak80kgTwoStrand: null,
      ...values,
    },
    calculated: {
      areaMm2: null,
      sheathAreaMm2: null,
      coreAreaMm2: null,
      coreDiameterMm: null,
      radialSheathThicknessMm: null,
      densityGramsPerMm3: null,
      ...calculated,
    },
  };
}
