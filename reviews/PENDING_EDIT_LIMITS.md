# Pending-edit read limits - 29 December 2026

Every read that returns pending edits now counts them before loading any. More than `RopeReadLimits.MaximumSubmissionChanges` (5,000) changes rejects the whole read. No schema, configuration or HTTP contract change was needed.

## Behaviour

| Read | Changes counted |
| --- | --- |
| `GetRopeById_IncEditSuggestionsAsync` (Edit and moderation pages) | The selected rope |
| `GetRopes_All_IncEditSuggestionsAsync`, `GetRopes_WithEditSuggestionsAsync` | All pending changes |
| `GetModerationPageAsync` (HTTP) | The ropes on the page, as before |

All four share one path in `RopeDataService.Moderation.cs`. The parent, count and changes are read in one serializable transaction, so the rope version matches its submissions and no group is partial. Changes are loaded in ID order.

These shared locks can deadlock with an approval or rejection. A new concurrency test reproduced this, and the HTTP moderation page already had the same exposure. SQL Server ended the read in that test, and the approval committed. The read has written nothing, so it is rerun, up to three attempts in total. A third deadlock reports the existing "This rope has changed" conflict.

`RopeReadLimitException.PendingEdits()` supplies a message about pending changes. HTTP still returns the same 422 `read_limit_exceeded` problem.

## Edit and moderation pages

- An oversized rope shows the message and no partial list. The rope selector stays populated, including on a direct link. Previously a failed record discarded the options already loaded.
- The message stays visible after choosing an oversized rope from the selector. Previously, resetting the selector raised a second change event, and that reload erased the message. "Rope not found" messages took the same path.

## Verification

- Isolated Release build: zero warnings and errors. **323 tests pass with SQL enabled**, none skipped (252 unit, 71 SQL).
- Five new SQL cases cover exactly 5,000 changes with whole groups, 5,001 rejected before any change is selected, other ropes and the selector remaining usable, cancellation before and after the count, and a competing approval against both the selected-rope and moderation-page reads.
- Edge, on a disposable database: over-limit messages by direct link and selector on both pages, recovery by choosing another rope, 5,000 changes displayed, and one rejection and one approval.
- `comparisons.cjs` passes against `RopeParison_Local`, which it only reads.

## Open points

- Nothing stops a rope reaching the limit. Public submissions have no per-rope cap, and Blazor submissions bypass the HTTP rate limits. Above the limit, neither page can list the edits, so clearing them needs known submission IDs through the API, deletion of the rope, or SQL. A cap on new submissions would prevent this but changes public behaviour, so it needs a decision.
- 5,000 is a safety bound. The server rendered that page in about 0.1 seconds locally, but the Edge check took 15 to 26 seconds to finish displaying 2,500 submission cards. Paging submissions would be the remedy if real backlogs grow.
