# Legacy calculation table review - 29 December 2026

Decision: keep `dbo.RopeCalculatedParameterSets`. The October application reads it, so it is required while that release is a rollback option. This review changed no code, schema or data.

## Dependencies

| Dependency | Use |
| --- | --- |
| October release (`bae57b9`) | Reads all six stored values |
| [Rollback reconciliation](../deployment/Reconcile-LegacyMeasurements.sql) | Refreshes existing rows and inserts missing ones |
| EF model, `Rope` navigation and migration 13 downgrade | Mapping only at runtime. No current query loads the table |
| `FK_RopeCalculatedParameterSets_Ropes_RopeId` | Deleting a rope cascades to its row |
| Tests and historical audit scripts | Regression coverage and evidence |

`RopeCalculatedParameterSetDto` and the `RopeCalculatedParameterSet.*` column names are separate. They carry the SQL-computed values and must survive any table removal, because saved links and the grid use them.

No view, procedure, function or trigger in `RopeParison_Local` references the table. Production has not been checked for this review.

## Current state in RopeParison_Local

There are 164 ropes and 164 legacy rows. All 105 stored thicknesses differ from the computed values. The other five measurements match. This is the known thickness correction, and it shows why reconciliation must run before the old application starts.

## Rollback confidence

`Manual_upgrade_is_repeatable_and_rollback_reconciles_edits_and_new_rows` runs the checked-in apply and reconciliation scripts twice each on a disposable database, with an edited rope and new ropes. It passed in this stage. Recovery of the shared production database has not been rehearsed.

The reconciliation script refuses to run if any migration after 13 exists. A future migration 14, for any purpose, must update and retest that check or close the rollback window first.

## Before removal

1. The owner confirms that the October release is no longer a rollback option.
2. Check production for other consumers, including SimpleBugTracker objects in the shared database.
3. Keep a copy of the table and rehearse its restoration.
4. Remove the entity, navigation and table in one migration of their own. Its downgrade must recreate and fill the table from the computed columns.
5. Retire the reconciliation script and update the [release instructions](../deployment/COMPUTED_MEASUREMENTS.md) in the same change.
