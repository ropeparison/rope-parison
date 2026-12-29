-- Rollback only. Stop writers first. Leave the additive schema in place.
IF @@TRANCOUNT <> 0 THROW 51013, 'Use a fresh session without an open transaction.', 1;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() NOT IN (N'RopeParisonData', N'RopeParison_Local') AND DB_NAME() NOT LIKE N'RopeParison[_]Tests[_]%'
    THROW 51014, 'Unexpected database. Select the RopeParison database.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20260918143951_GroupedRopeEditSubmissions')
    OR EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId > N'20261229103400_ComputedRopeMeasurements')
    THROW 51015, 'Unexpected migration baseline. Check migration history.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261229103400_ComputedRopeMeasurements')
    THROW 51018, 'Computed measurement migration is missing.', 1;
IF (SELECT COUNT(*) FROM sys.computed_columns
    WHERE object_id = OBJECT_ID(N'dbo.Ropes') AND is_persisted = 0
    AND name IN ('Area','CoreArea','CoreDiameter','SheathArea','SheathThickness','Density')) <> 6
    OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Ropes')
        AND name = N'CK_Ropes_Measurements' AND is_disabled = 0 AND is_not_trusted = 0)
    THROW 51016, 'Expected six virtual columns and a trusted source constraint.', 1;

BEGIN TRANSACTION;
UPDATE c
SET Area = r.Area, Density = r.Density, CoreArea = r.CoreArea,
    CoreDiameter = r.CoreDiameter, SheathArea = r.SheathArea, SheathThickness = r.SheathThickness
FROM dbo.RopeCalculatedParameterSets AS c
JOIN dbo.Ropes AS r ON r.RopeId = c.RopeId;

INSERT dbo.RopeCalculatedParameterSets
    (RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness)
SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness
FROM dbo.Ropes AS r
WHERE NOT EXISTS (SELECT 1 FROM dbo.RopeCalculatedParameterSets AS c WHERE c.RopeId = r.RopeId);

IF EXISTS (
    SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness FROM dbo.Ropes
    EXCEPT
    SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness FROM dbo.RopeCalculatedParameterSets
)
    THROW 51012, 'Legacy measurements did not reconcile.', 1;
COMMIT;
PRINT 'Legacy measurements reconciled and committed.';
