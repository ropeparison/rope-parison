# Manual release of computed measurements

The owner confirmed the production SQL committed on 29 December 2026 with 164 ropes, 105 estimates and 59 missing percentages. Skip the apply step for this deployment. The [application release](PRODUCTION_RELEASE_20261229.md) is complete. The updated app requires migration 13, and the previous app continues reading legacy values until replaced.

## Before the release

1. Prepare a fresh sanitized Release package. Confirm database recovery is available. The database also hosts SimpleBugTracker, so do not restore the whole database to fix an app fault.
2. In SSMS, confirm the server and select `RopeParisonData`. Check the last migration, count and invalid inputs with the queries below. Expect `20260918143951_GroupedRopeEditSubmissions` on first application and zero invalid rows. Investigate discrepancies before continuing.

```sql
SELECT DB_NAME() AS TargetDatabase, MAX(MigrationId) AS LatestMigration
FROM dbo.__EFMigrationsHistory;
SELECT COUNT(*) AS Ropes, COUNT(SheathPercentage) AS ExpectedThicknesses FROM dbo.Ropes;
SELECT RopeId, Diameter, MassPerUnitLength, SheathPercentage FROM dbo.Ropes
WHERE Diameter <= 0 OR MassPerUnitLength <= 0 OR SheathPercentage <= 0 OR SheathPercentage >= 100;
```

## Release

1. Pause RopeParison and any other rope writers. In a fresh query on the confirmed database, run the whole [apply script](Apply-ComputedMeasurements.sql) as one batch. It owns its transaction and records `20261229103400_ComputedRopeMeasurements`. It leaves the source measurements and legacy rows intact.
2. Require the message **Computed measurements verified and committed.** Compare the returned counts with the preflight. The script can be rerun to verify this migration. On error, stop and check the database and migration history before proceeding.
3. Deploy the new app and restart. Compare the grid, details and API for a rope with a sheath percentage and one without. Check filtering and sorting by thickness. For the local sample, `/ropes?v=1&ropes=1035&columns=name,sheath-thickness` shows 0.88 mm and `/api/v1/ropes/1035` returns about 0.876894 mm. Live data can differ.

## Remove the legacy table

The owner completed this in production on 29 December 2026, with 164 ropes and 105 estimates. Migration 14 drops `dbo.RopeCalculatedParameterSets`. The live release (`eefa9f8`) and later code do not query it, so this can run before or after an app deployment. The October release cannot run afterwards.

1. Confirm that SimpleBugTracker's code does not query the table. The script detects dependent SQL objects, not queries inside application code.
2. In a fresh query on `RopeParisonData`, run the whole [removal script](Remove-LegacyCalculations.sql) as one batch. It requires migration 13 and stops if another SQL object uses the table. It can be rerun.
3. Require the message **Legacy calculation table removed and committed.** Compare the returned counts with the preflight, then check the grid and API as above.

## If something goes wrong

Fix forward. Pause rope writers if data is at risk, correct the fault in a new commit or migration, and release that. There is no supported route back to an application that reads the legacy table. For data loss, use the [recovery checklist](README.md).

## Script provenance

The Inspector generates SQL offline. To review the underlying EF migration, run the following from the repository root. The checked-in apply script adds target checks and verification. Run only the checked-in script for release.

```powershell
dotnet build deployment/Inspector/Inspector.csproj -c Release
dotnet deployment/Inspector/bin/Release/net10.0/Inspector.dll script 20260918143951_GroupedRopeEditSubmissions 20261229103400_ComputedRopeMeasurements
```
