# Computed measurement review

The owner accepts using sheath mass fraction as an estimate of cross-sectional area fraction. Describe the resulting sheath thickness as an estimate. The source diameter and published sheath percentage remain unchanged.

## Implemented locally

Migration 13 and the new reader are active on RopeParison_Local. All six values now come from non-persisted columns. The redundant write service was removed. Rollback is no longer supported, and [migration 14 removes the legacy table](LEGACY_CALCULATION_TABLE.md). The rollback steps in the plan below are historical. Follow the [manual release steps](../deployment/COMPUTED_MEASUREMENTS.md) before releasing this branch.

All 314 C# tests passed with SQL enabled, including migration, repeat execution, reconciliation, downgrade and invalid-input checks. The local API matched an independent calculation across 164 ropes and six fields (984 checks at absolute tolerance 1e-9). Edge verified rope 1035 at 0.88 mm in the grid and approximately 0.876894 mm through the API. The generated client matched 30 schemas and 13 operations. All six Node tests passed.

## Original feasibility trial

Run `sqlcmd -S localhost\SQLEXPRESS -E -C -d RopeParison_Local -b -i reviews/Check-ComputedMeasurements.sql`. This checks the six proposed expressions in a temporary table and only reads application tables. At application checkpoint bf8078c, all 164 local ropes had calculation rows. At absolute tolerance 1e-9, all 105 available thicknesses differed, with no differences for area, core area, sheath area, core diameter or density. The other 59 ropes had no sheath percentage. The geometry checks passed. For a synthetic 36% sheath, changing diameter from 10 to 12 mm changed radial thickness from 1 to 1.2 mm. Clearing the percentage left area and density available.

These results describe the local import. Production counts need an independent preflight. The trial does not exercise EF migrations or replace the application’s existing reads.

## Original implementation plan

1. Add six non-persisted computed columns on dbo.Ropes in an additive EF migration. Use the source columns directly in each expression. With diameter D and fraction f, estimated core diameter is D × √(1 − f). Radial thickness is (D − core diameter) / 2. Preserve SQL null propagation. Validate source bounds before migration and guard invalid inputs at the database boundary. Keep the C# calculator for validation and regression comparisons.
2. Map generated values as read-only properties in DataContext. Populate the existing nested DTO from those properties. Preserve the public API, grid names and shared URLs. Update RopeTableQueries field mappings and RopeDataService.Reads range filters together so sorting, distinct choices, paging, charts and details agree. Replace the old Include and calculation-row writes in both synchronous and asynchronous paths.
3. Rehearse on a disposable copy. Compare SQL with RopeCalculator across real and synthetic inputs, allowing floating-point tolerance. Exercise approval, row versions, inserts, edits, null transitions, deletion and rollback. Check every calculated field through the table and API. Run schema drift checks, SQL tests and browser checks.
4. Retain the legacy table during the rollback window. Before reverting to a legacy reader after new writes, pause writes and refresh or insert legacy rows from computed values, preserving existing calculation IDs. Verify counts and values before restarting. Rehearse this reconciliation before release. Remove the legacy table in a later migration only after checking dependencies and closing the rollback window.

No repair update is needed for the new reader. A separate SQL release review is required before production changes. Keep unrelated shared database objects outside the migration.

References include [SQL Server computed columns](https://learn.microsoft.com/en-us/sql/relational-databases/tables/specify-computed-columns-in-a-table?view=sql-server-ver17) and [EF Core generated values](https://learn.microsoft.com/en-us/ef/core/modeling/generated-properties).
