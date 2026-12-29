# Async reads and SQL paging

Completed locally on 12 October 2026 on `major-update`.

## Result

The table previously paged a complete, synchronously loaded entity list. Rope and brand read ports now return tasks, pass cancellation through EF Core, and use untracked queries. The main table and legacy `/ropeList` load 50 rows per page from SQL. Filtering and sorting precede paging, and rope ID breaks sort ties. Each page uses a count query and a bounded data query; filters reset the current page.

The shared rope-selection component sends a filter descriptor to the table without loading a chart series. Charts still request the complete filtered series. Selectors project rope IDs and names rather than loading calculations and complete rope records. Brand metadata and selector options are reused within the selection component until the publication mode changes.

The Syncfusion-specific adaptor lives in the Blazor project. Paging, sort and predicate descriptors in Protocol have no Syncfusion dependency, so a future HTTP API can reuse the same read operations. Supported grid fields include nested brand/category labels and calculated measurements. Unknown fields/operators fail closed; predicates are limited to 64 nodes and eight levels, and sorting to eight fields. Category display labels translate to SQL expressions instead of invoking DTO helpers inside a query.

Excel filter choices come from a distinct SQL projection across the complete filtered query, independently of the current page. The adaptor returns typed choice rows for the typed grid, retaining nested paths and nullable values. This is required for the actual filter popup to populate correctly.

## Limits and cancellation

| Read | Contract |
| --- | --- |
| Table page | 1–200 rows; current UI requests 50; nonnegative offset |
| Chart/full-series query | Up to 5,000 ropes, including all matching rows |
| Rope options, brand list, distinct column choices | Up to 5,000 entries |
| Oversized series/choices | Fetch at most 5,001 to detect overflow, then reject with an explicit message; never silently return a truncated result |

Each overlapping component read cancels the previous request. A request also checks that it is still current before publishing its result, protecting against providers that complete after cancellation. Sources remain alive until their owning request completes; navigation cancels active reads. Main-page reads and filter-choice reads have separate cancellation scopes. Expected cancellation is excluded from the grid failure message, and successful binding clears previous errors.

The moderation component now loads asynchronously through one parameter lifecycle path, shows a loading state, and loads one selected snapshot for both displayed/current and proposed values. Their concurrency token remains identical. Callbacks and toast operations touched by this change are awaited.

## Verification

- Release application build succeeds with zero errors. Existing nullable/component warnings remain; this is not a warning-free build.
- **131 tests pass, zero failures and zero skips**, with `ROPEPARISON_SQL_TESTS=1`. SQL tests run against disposable, guarded `RopeParison_Tests_<guid>` databases on SQLExpress.
- Eleven new SQL cases cover counts/page boundaries, stable sorting, filtering before paging, publication/empty-selection semantics, nested and calculated fields, category labels, null values, complete series versus bounded pages, distinct values beyond a page, async/untracked execution, lightweight lookup SQL and cancellation before SQL starts. A 5,001-row case proves that series overflow rejects while a 50-row table page remains usable.
- Ten new boundary/UI-helper cases cover invalid page requests before database access, late-result protection, source lifetime/navigation cancellation, and typed filter-choice mapping.
- Browser smoke checks use the existing `RopeParison_Local` database: main grid 50+49 rows in the default 99-row selection; descending sort across the dataset; brand choice/filter and blank numeric filtering; empty category selection; legacy paging and category-filter page reset; scatter/bubble/line rendering; edit/approval snapshot loading and navigation back to a cleared add form. The line chart reports 99 points in each of its three series.
- The existing pending suggestion #83 for rope 1060 was viewed only. No application records were added, approved, rejected or deleted during browser verification.

Commands:

```powershell
dotnet build RopeParison/RopeParison.csproj --configuration Release --no-restore
$env:ROPEPARISON_SQL_TESTS='1'
dotnet test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release --no-restore
```

## Remaining work and resolution plan

This addresses the read-path portion of F15 and some awaited lifecycle/callback work in F14. Transactional writes and their validation/uniqueness reads still use synchronous EF operations; converting those requires a separate change preserving transaction, authorization and concurrency tests. Tables still map a bounded entity page; only lookup/choice queries project directly in SQL. Parent entities are bounded, but existing suggestion-inclusive compatibility reads do not yet independently cap child suggestions.

1. Category applicability and separate chart/view state were completed in the [following structural stage](SHARED_CATEGORY_RULES_AND_CHART_STATE.md); [pure calculator extraction](PURE_CALCULATOR.md) is also complete. Application-port ownership and client metadata/form boundaries are next; see [current handover](../HANDOVER.md).
2. Chart recreation and attribute/display callbacks were subsequently cleaned up. The column-visibility callback and toast timing still need attention (F14); these stages do not claim to fix all UI async work.
3. Establish practical latency, memory and query-count budgets and measure representative concurrent reads. The small local database and correctness tests do not constitute a production load test. Add server-side searchable options if lookup sets approach the explicit limit; do not raise limits without measurement.
4. Introduce versioned HTTP read/use-case endpoints before the Angular pilot. HTTP handlers should supply request cancellation and validate descriptors, and independently cover authentication, rate limiting and error responses.

No schema migration or Azure deployment is required for this stage. Individual account sign-in remains a documented later improvement, as previously agreed.
