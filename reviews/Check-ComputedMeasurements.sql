-- Local feasibility check only. Run with sqlcmd -b against RopeParison_Local.
-- Compare all six expressions with stored values without changing application tables.
SET NOCOUNT ON;
IF DB_NAME() <> N'RopeParison_Local'
    THROW 50000, 'Select the local application database.', 1;

IF EXISTS (SELECT 1 FROM dbo.Ropes WHERE Diameter <= 0 OR MassPerUnitLength <= 0
    OR SheathPercentage <= 0 OR SheathPercentage >= 100)
    THROW 50001, 'Review invalid source measurements before calculating.', 1;

CREATE TABLE #Measurements (
    RopeId int PRIMARY KEY,
    Diameter float NOT NULL,
    MassPerUnitLength float NOT NULL,
    SheathPercentage float NULL,
    Area AS PI() * POWER(Diameter / 2.0, 2),
    Density AS MassPerUnitLength / NULLIF(PI() * POWER(Diameter / 2.0, 2) * 1000.0, 0),
    SheathArea AS PI() * POWER(Diameter / 2.0, 2) * SheathPercentage / 100.0,
    CoreArea AS PI() * POWER(Diameter / 2.0, 2) * (1.0 - SheathPercentage / 100.0),
    CoreDiameter AS Diameter * SQRT(1.0 - SheathPercentage / 100.0),
    SheathThickness AS (Diameter - Diameter * SQRT(1.0 - SheathPercentage / 100.0)) / 2.0
);

INSERT #Measurements (RopeId, Diameter, MassPerUnitLength, SheathPercentage)
SELECT RopeId, Diameter, MassPerUnitLength, SheathPercentage FROM dbo.Ropes;

SELECT COUNT(*) AS Ropes, COUNT(m.SheathPercentage) AS WithSheath,
    COUNT(*) - COUNT(c.RopeId) AS MissingCalculationRows,
    SUM(CASE WHEN ABS(m.Diameter - m.CoreDiameter - 2 * m.SheathThickness) > 1e-9
        OR ABS(m.Area - m.CoreArea - m.SheathArea) > 1e-9 THEN 1 ELSE 0 END) AS GeometryErrors
FROM #Measurements m LEFT JOIN dbo.RopeCalculatedParameterSets c ON m.RopeId = c.RopeId;

SELECT v.Measurement, COUNT(v.Proposed) AS Available,
    SUM(CASE WHEN ABS(v.Proposed - v.Existing) > 1e-9
        OR (v.Proposed IS NULL AND v.Existing IS NOT NULL)
        OR (v.Proposed IS NOT NULL AND v.Existing IS NULL) THEN 1 ELSE 0 END) AS Differences
FROM #Measurements m LEFT JOIN dbo.RopeCalculatedParameterSets c ON m.RopeId = c.RopeId
CROSS APPLY (VALUES
    ('Area', m.Area, c.Area), ('Density', m.Density, c.Density),
    ('CoreArea', m.CoreArea, c.CoreArea), ('CoreDiameter', m.CoreDiameter, c.CoreDiameter),
    ('SheathArea', m.SheathArea, c.SheathArea), ('SheathThickness', m.SheathThickness, c.SheathThickness)
) v(Measurement, Proposed, Existing)
GROUP BY v.Measurement ORDER BY v.Measurement;

-- Exercise changes on a synthetic row in this session only.
INSERT #Measurements (RopeId, Diameter, MassPerUnitLength, SheathPercentage)
VALUES (-1, 10, 65, 36);
IF NOT EXISTS (SELECT 1 FROM #Measurements WHERE RopeId = -1 AND ABS(SheathThickness - 1) < 1e-9)
    THROW 50002, 'Expected 1 mm radial thickness.', 1;
UPDATE #Measurements SET Diameter = 12 WHERE RopeId = -1;
IF NOT EXISTS (SELECT 1 FROM #Measurements WHERE RopeId = -1 AND ABS(SheathThickness - 1.2) < 1e-9)
    THROW 50003, 'Expected thickness to follow diameter.', 1;
UPDATE #Measurements SET SheathPercentage = NULL WHERE RopeId = -1;
IF NOT EXISTS (SELECT 1 FROM #Measurements WHERE RopeId = -1 AND Area IS NOT NULL AND Density IS NOT NULL
    AND CoreDiameter IS NULL AND CoreArea IS NULL AND SheathArea IS NULL AND SheathThickness IS NULL)
    THROW 50004, 'Unexpected missing-percentage behaviour.', 1;
DROP TABLE #Measurements;
