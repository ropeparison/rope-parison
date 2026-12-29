-- Run as one batch in the intended database. See COMPUTED_MEASUREMENTS.md.
-- Inspector script 20260918143951_GroupedRopeEditSubmissions 20261229103400_ComputedRopeMeasurements, with guards and verification.
IF @@TRANCOUNT <> 0 THROW 51013, 'Use a fresh session without an open transaction.', 1;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() NOT IN (N'RopeParisonData', N'RopeParison_Local') AND DB_NAME() NOT LIKE N'RopeParison[_]Tests[_]%'
    THROW 51014, 'Unexpected database. Select the RopeParison database.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20260918143951_GroupedRopeEditSubmissions')
    OR EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId > N'20261229103400_ComputedRopeMeasurements')
    THROW 51015, 'Unexpected migration baseline. Check migration history.', 1;

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Ropes WHERE NOT ([Diameter] > 0 AND [MassPerUnitLength] > 0 AND ([SheathPercentage] IS NULL OR ([SheathPercentage] > 0 AND [SheathPercentage] < 100))))
        THROW 51011, 'Invalid source measurements. Review the affected ropes first.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD CONSTRAINT [CK_Ropes_Measurements] CHECK ([Diameter] > 0 AND [MassPerUnitLength] > 0 AND ([SheathPercentage] IS NULL OR ([SheathPercentage] > 0 AND [SheathPercentage] < 100)))');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [Area] AS PI() * POWER([Diameter] / 2.0, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [CoreArea] AS PI() * POWER([Diameter] / 2.0, 2) * (1.0 - [SheathPercentage] / 100.0)');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [CoreDiameter] AS [Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [Density] AS [MassPerUnitLength] / NULLIF(PI() * POWER([Diameter] / 2.0, 2) * 1000.0, 0)');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [SheathArea] AS PI() * POWER([Diameter] / 2.0, 2) * [SheathPercentage] / 100.0');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    EXEC(N'ALTER TABLE dbo.[Ropes] ADD [SheathThickness] AS ([Diameter] - [Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)) / 2.0');
END;

IF NOT EXISTS (
    SELECT * FROM dbo.[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229103400_ComputedRopeMeasurements'
)
BEGIN
    INSERT INTO dbo.[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229103400_ComputedRopeMeasurements', N'10.0.12');
END;

IF (SELECT COUNT(*) FROM sys.computed_columns
    WHERE object_id = OBJECT_ID(N'dbo.Ropes') AND is_persisted = 0
    AND name IN ('Area','CoreArea','CoreDiameter','SheathArea','SheathThickness','Density')) <> 6
    OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Ropes')
        AND name = N'CK_Ropes_Measurements' AND is_disabled = 0 AND is_not_trusted = 0)
    THROW 51016, 'Expected six virtual columns and a trusted source constraint.', 1;

-- Compile the checks after the new columns exist, before committing.
EXEC(N'
IF EXISTS (SELECT 1 FROM dbo.Ropes WHERE Area IS NULL OR Density IS NULL OR Area <= 0 OR Density <= 0
    OR (SheathPercentage IS NULL AND (CoreArea IS NOT NULL OR CoreDiameter IS NOT NULL
        OR SheathArea IS NOT NULL OR SheathThickness IS NOT NULL))
    OR (SheathPercentage IS NOT NULL AND (CoreArea IS NULL OR CoreDiameter IS NULL
        OR SheathArea IS NULL OR SheathThickness IS NULL
        OR ABS(Diameter - CoreDiameter - 2 * SheathThickness) > 1e-9
        OR ABS(Area - CoreArea - SheathArea) > 1e-9)))
    THROW 51017, ''Calculated measurement check failed.'', 1;

SELECT DB_NAME() AS DatabaseName, COUNT(*) AS Ropes, COUNT(SheathThickness) AS EstimatedThicknesses,
    COUNT(*) - COUNT(SheathThickness) AS MissingSheathPercentages FROM dbo.Ropes;
');
COMMIT;
PRINT 'Computed measurements verified and committed.';
