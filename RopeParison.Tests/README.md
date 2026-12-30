# Regression tests

Use the .NET 10 SDK in `global.json`. See `../reviews/DOTNET10_UPGRADE.md` for the local SDK installation instructions.

```powershell
# Unit tests; SQL tests are explicitly skipped unless opted in:
dotnet test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release

# Include SQL Server integration tests on Windows with local SQL Express:
$env:ROPEPARISON_SQL_TESTS = '1'
dotnet test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release
Remove-Item Env:ROPEPARISON_SQL_TESTS
```

The SQL tests use Windows integrated authentication to `localhost\SQLEXPRESS`. Each creates its own `RopeParison_Tests_<GUID>` database and removes that database on completion. The login needs permission to create databases. No connection-string override is accepted, and no BACPAC, Azure, app database or review database is used. If a test process is forcibly terminated, a database with that prefix may remain for manual cleanup.

## Current result — 13 October 2026

**214 unit cases and 50 SQL cases pass (264 total, zero failures/skips with SQL opted in).** The original 11 failing cases now pass; their assertions remain and `Finding` traits link them to `../MAJOR_UPDATE_REVIEW.md`. Standard hosted CI explicitly skips the 50 local SQL cases. The [HTTP endpoint stage](../reviews/HTTP_V1_ENDPOINTS.md) adds nine real Kestrel/HttpClient cases (three without SQL, six with disposable databases): strict/media/body/query boundaries, publication, server-owned fields, no-op/stale edits, operation-specific denials, grouped approval/rejection, versioned verify/delete, child preflight, complete-read budgets, cancellation and OpenAPI snapshot drift. Endpoint source is linked into the test host, so tests execute the production route-registration/binding/adapter code rather than a duplicate controller. Blazor-host integration is additionally smoke-checked in the local browser. Older stage counts are historical.

`api/v1/client` has six Node tests and strict TypeScript compilation. Five use mock fetch transport to verify paths/body/privacy, typed errors, 204 responses and cancellation; the sixth reads the live local host only when `ROPEPARISON_HTTP_URL` is supplied. See [generation and test commands](../api/v1/README.md). No live client write test touches the application database. The application workflow checks schema/type snapshot drift and these client checks; hosted execution of the new workflow steps is not yet verified.

Coverage includes geometry/density, clearing stale optional calculations, finite numeric inputs, required category-specific drop counts, required-field and duplicate-name validation, validation at add/update/suggestion boundaries, category normalization, equivalent categories, and approval recalculation/error propagation.

SQL tests exercise the real production service and SQL Server provider: successful approval, missing suggestion, repeat approval, mismatched target, invalid proposed value, brand changes, category cleanup, verification/thickness DTO mapping, and rollback. The rollback interceptor throws after SQL commands have executed but before the enclosing transaction commits; fresh reads verify that rope measurements, calculations, and suggestion deletion all rolled back.

## Limits

The initial baseline was 15 passing and 11 failing cases. Additional tests were added with the fixes; no failed assertion was weakened to accept a known defect.

The thickness test assumes sheath percentage is a cross-sectional area fraction, matching the existing calculation model. Manufacturer mass-vs-area interpretation still needs resolution before a bulk data repair. Existing stored values are not migrated by these tests or fixes.

Backend authorization, SQL name uniqueness and rowversion concurrency checks are now covered. Concurrent-load testing and durable moderation history remain follow-up work. Grouped submissions now support category changes and dependent measurements atomically. Two unit cases and six SQL cases cover grouping, no-op edits, complete category approval, rollback, independent rejection, invalid candidates and stale submissions. See [grouped submission notes](../reviews/GROUPED_EDIT_SUBMISSIONS.md).

Backend authorization adds 42 cases covering operation-specific passwords, denials before persistence, unconfigured credentials, and continued public submissions. See [authorization notes](../reviews/BACKEND_AUTHORIZATION.md).

The SQL fixture now applies the actual migration chain. Eight integrity cases cover missing records, duplicate-name races, stale writes/moderation, fresh deletion, SQL concurrency enforcement and migration refusal for legacy duplicates. See [record integrity notes](../reviews/RECORD_INTEGRITY.md).

Five additional SQL cases cover verification defaults, category query translation for every category, normalized/unknown category text, omitted versus empty selections, and verification enforcement for explicit rope IDs. Browser checks cover actual selector callback ordering, empty selections, mode switches and pruning unverified selected ropes. See [filtering and selection notes](../reviews/FILTERING_AND_SELECTION.md).

Later structural coverage includes eleven SQL read cases and ten read-boundary/helper cases for SQL paging, deterministic ordering, whole-query choices, complete-series limits, cancellation and late-result protection; eleven category-policy/chart cases; and twenty-six pure-calculator/adapter cases. See [read evidence](../reviews/ASYNC_READS_AND_PAGING.md), [category/chart evidence](../reviews/SHARED_CATEGORY_RULES_AND_CHART_STATE.md) and [calculator evidence](../reviews/PURE_CALCULATOR.md). Older per-stage counts in those documents are historical checkpoints. See [the handover](../HANDOVER.md) for the current next stage and release limits.

Five [async-write regressions](../reviews/ASYNC_WRITES.md) cover async command I/O, authorization/validation, no-op edits and rollback after SQL save on failure/cancellation. Existing HTTP write cases now execute the async command path.

Ten [rate-limit cases](../reviews/API_RATE_LIMITING.md) cover settings, peer normalization/spoof resistance, policy isolation/shared budgets, pre-handler rejection, concurrency cancellation/recovery, non-API exclusion and SQL-backed rejected submission behavior. The generated client also tests 429 retry guidance without automatic replay.


## Shareable comparison URLs

ComparisonUrlTests covers versioned view-state round trips, empty versus omitted selection, malformed/oversized input, independent history entries and grouped table predicates. The 15 October checkpoint passed all 284 cases with SQL opted in (234 unit / 50 SQL). See [browser evidence and URL contract](../reviews/SHAREABLE_URLS.md).

### Browser checks

Run the local app with both SQL connections explicitly pointing to RopeParison_Local. Use the imported dataset with IDs 1192 and 1193, one name containing Core, and at least one unverified rope. The browser suite only reads data. With Node, Playwright (tested with 1.62.1) and Edge available, run from the repository root:

    node RopeParison.Tests/comparisons.cjs

Set NODE_PATH to the parent node_modules directory if Playwright is installed outside the project. ROPEPARISON_URL defaults to http://localhost:5169 and only accepts a loopback HTTP origin with a port. BROWSER_CHANNEL defaults to msedge. The suite checks the real browser clipboard in an isolated headless context, simulates clipboard failure, opens a fresh context, navigates across views, clears filters, uses history and reset, checks publication and malformed input, then tests controls at 390 × 844. It exits nonzero on failed assertions or uncaught page errors. This is a local suite, separate from the C# test run and hosted CI.

### Mobile UI browser checks

`mobile.cjs` checks the Angular UI at two phone sizes and one desktop size, using the same variables and dataset as above. [Build the mobile UI](../RopeParison.Mobile/README.md) before the .NET solution. Set SCREENSHOTS to a folder to keep an image of each screen. Run it separately from `comparisons.cjs`, because running both at once can cause timeouts.

    node RopeParison.Tests/mobile.cjs

## Pending-edit limits

SqlPendingEditLimitTests seeds backlogs at and above the 5,000-change limit in disposable databases, and runs an approval against an open read. SqlPendingEditCapTests covers the limit of 50 waiting submissions per rope. See [the evidence](../reviews/PENDING_EDIT_LIMITS.md).

## Rope history

SqlHistoryTests covers what each action records, entries outliving their rope, paging, and no entry after a failed change. The release scripts, including `Add-RopeHistory.sql`, are exercised by SqlComputedMeasurementsTests. See [the notes](../reviews/ROPE_HISTORY.md).

## Computed measurements

SqlComputedMeasurementsTests exercises the checked-in release and legacy-table removal scripts on disposable SQL databases. The Edge comparison suite expects the [local migration](../deployment/COMPUTED_MEASUREMENTS.md) and sample rope 1035 with estimated thickness 0.88 mm.

Use UTF-8 or Unicode escapes for unit symbols in C# tests. The area label test uses an explicit escape for the superscript so Linux and Windows runners compare the same text.
