# Legacy calculation table removal - 29 December 2026

Decision: remove `dbo.RopeCalculatedParameterSets`. The owner does not need rollback support and wants faults fixed forward. That was the only reason to keep the table.

## Change

- Migration 14 (`20261229174500_RemoveLegacyCalculations`) drops the table. The entity, `DbSet` and `Rope` navigation are gone.
- The rollback reconciliation script is retired. A guarded [removal script](../deployment/Remove-LegacyCalculations.sql) was run manually in production.
- The migration's `Down` recreates the structure so tests can start from earlier versions. It is not a release procedure.

`RopeCalculatedParameterSetDto` and the `RopeCalculatedParameterSet.*` column names stay. They carry the SQL-computed values, and saved links and the grid use them.

## Dependencies checked

| Consumer | Finding |
| --- | --- |
| Live release (`eefa9f8`) | Maps the table but never queries it |
| October release (`bae57b9`) | Reads it, so it cannot run after the removal |
| Views, procedures, functions and triggers in `RopeParison_Local` | None use it |
| Production SQL objects | The removal script checks for these and completed |
| SimpleBugTracker code | No references in the local backend and client checkouts (May 2024). GitHub could not be reached to confirm they are the latest |

## Evidence

- All 328 tests passed with SQL enabled (256 unit, 72 SQL). The Release build had no warnings or errors.
- SQL tests run the apply and removal scripts twice each, confirm ropes and pending edits survive, and confirm thickness is still computed after an edit. They also cover a missing migration 13 and a dependent view, both of which stop the removal with the table intact.
- Edge checks passed on a disposable database without the table: over-limit and at-limit edits, rejection, approval and a follow-up edit. The API returned computed values there.
- The Edge comparison suite passed on `RopeParison_Local`, before and after its table was removed.

## State

The table is gone from both databases, and both have migration 14. The script ran twice on `RopeParison_Local`, then the Edge comparison suite passed. The owner ran it on `RopeParisonData` on 29 December 2026 and got the success message with 164 ropes and 105 estimates, matching the earlier release. SQL Server also printed "Null value is eliminated by an aggregate". That is expected, because the count skips ropes without an estimate.
