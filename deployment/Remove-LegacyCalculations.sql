-- Run as one batch in the intended database. See COMPUTED_MEASUREMENTS.md.
-- Applies 20261229174500_RemoveLegacyCalculations. Safe to rerun.
IF @@TRANCOUNT <> 0 THROW 51013, 'Use a fresh session without an open transaction.', 1;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() NOT IN (N'RopeParisonData', N'RopeParison_Local') AND DB_NAME() NOT LIKE N'RopeParison[_]Tests[_]%'
    THROW 51014, 'Unexpected database. Select the RopeParison database.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261229103400_ComputedRopeMeasurements')
    OR EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId > N'20261229174500_RemoveLegacyCalculations')
    THROW 51015, 'Unexpected migration baseline. Check migration history.', 1;
IF (SELECT COUNT(*) FROM sys.computed_columns
    WHERE object_id = OBJECT_ID(N'dbo.Ropes') AND is_persisted = 0
    AND name IN ('Area','CoreArea','CoreDiameter','SheathArea','SheathThickness','Density')) <> 6
    THROW 51016, 'Expected six computed columns before removing the stored copies.', 1;
-- The database is shared. Stop if anything else depends on the table.
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE referenced_object_id = OBJECT_ID(N'dbo.RopeCalculatedParameterSets'))
    OR EXISTS (SELECT 1 FROM sys.sql_expression_dependencies WHERE referenced_entity_name = N'RopeCalculatedParameterSets'
        AND COALESCE(NULLIF(referenced_schema_name, N''), N'dbo') = N'dbo')
    THROW 51019, 'Another database object uses the legacy calculation table.', 1;

BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261229174500_RemoveLegacyCalculations')
BEGIN
    DROP TABLE dbo.RopeCalculatedParameterSets;
    INSERT dbo.__EFMigrationsHistory (MigrationId, ProductVersion) VALUES (N'20261229174500_RemoveLegacyCalculations', N'10.0.16');
END;
IF OBJECT_ID(N'dbo.RopeCalculatedParameterSets') IS NOT NULL
    THROW 51020, 'The legacy calculation table is still present.', 1;
COMMIT;
-- Compile this after the baseline check, so a missing column cannot hide that error.
EXEC(N'SELECT DB_NAME() AS DatabaseName, COUNT(*) AS Ropes, COUNT(SheathThickness) AS EstimatedThicknesses FROM dbo.Ropes;');
PRINT 'Legacy calculation table removed and committed.';
