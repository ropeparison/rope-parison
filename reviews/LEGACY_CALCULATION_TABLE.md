# Legacy calculation table removal - 29 December 2026

Decision: remove `dbo.RopeCalculatedParameterSets`. The owner does not need rollback support and wants faults fixed forward. That was the only reason to keep the table.

## Change

- Migration 14 (`20261229174500_RemoveLegacyCalculations`) drops the table. The entity, `DbSet` and `Rope` navigation are gone.
- The rollback reconciliation script is retired. A guarded [removal script](../deployment/Remove-LegacyCalculations.sql) is ready for a manual production release.
- The migration's `Down` recreates the structure so tests can start from earlier versions. It is not a release procedure.

`RopeCalculatedParameterSetDto` and the `RopeCalculatedParameterSet.*` column names stay. They carry the SQL-computed values, and saved links and the grid use them.

## Dependencies checked

| Consumer | Finding |
| --- | --- |
| Live release (`eefa9f8`) | Maps the table but never queries it |
| October release (`bae57b9`) | Reads it, so it cannot run after the removal |
| Views, procedures, functions and triggers in `RopeParison_Local` | None use it |
| Production SQL objects | Not checked. The removal script stops if it finds one |
| SimpleBugTracker code | Not checked. Confirm before the production release |

## Evidence

- All 328 tests passed with SQL enabled (256 unit, 72 SQL). The Release build had no warnings or errors.
- SQL tests run the apply and removal scripts twice each, confirm ropes and pending edits survive, and confirm thickness is still computed after an edit. They also cover a missing migration 13 and a dependent view, both of which stop the removal with the table intact.
- Edge checks passed on a disposable database without the table: over-limit and at-limit edits, rejection, approval and a follow-up edit. The API returned computed values there.
- The Edge comparison suite passed on `RopeParison_Local`, which still has the table.

## State

`RopeParison_Local` and production still have the table. The app works with or without it. Neither has migration 14.
