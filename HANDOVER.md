# RopeParison major-update handover

Start here when continuing the shareable comparison branch.

## Intent and working agreement

- Keep Blazor Server and the existing HTTP API. Angular is deferred. Prioritize comparison usability and correctness.
- The December release is on main. Use the latest reviewed main as the base for new application work. Validate, document and commit locally after every stage; further deployments require authorization.
- Individual sign-in is a required later improvement, explicitly deferred by the user. Google accounts are a possible provider, not a chosen implementation. Retain backend shared-password enforcement in the meantime.
- The December release is live. Do not infer authorization to push, merge, enable production workflows, change hosting, migrate production SQL or deploy from authorization to continue local development.
- The user allows updates to the existing untracked `CLAUDE.md`. Keep it uncommitted. Do not include private inputs, state, plans, credentials or logs in commits.

## Repository and chat locations

PR #17 merged into main. Keep the original local development branches private. Remote: `https://github.com/ropeparison/rope-parison`.

Infrastructure housekeeping and local dependency and code cleanup are complete. Next review database and performance, then individual sign-in and durable moderation history. See [the comparison contract and release checklist](reviews/SHAREABLE_URLS.md). Verify Git status before editing.

## Completed work and evidence

**Shareable comparisons, deployed.** Readable v1 links, shared sidebar selection, independent display settings, a single responsive navigation header, readable grid columns, mobile cards, charts that resize with the sidebar, reset, clipboard fallback and history restoration are implemented. All 310 C# cases and the local Edge regression suite passed. Production runs eefa9f8. See [browser and test evidence](reviews/SHAREABLE_URLS.md).

| Area | Current outcome | Evidence |
| --- | --- | --- |
| Runtime | All six projects target .NET 10; SDK 10.0.401, local runtime 10.0.12, EF Core 10.0.16, Syncfusion 33.2.15. Existing Blazor Server hosting retained. | [Upgrade notes](reviews/DOTNET10_UPGRADE.md) |
| Correctness | Validation at application write boundaries; category normalization; verified mapping; radial thickness; atomic approval/recalculation; equivalent/no-op edits. | [Defect fixes](reviews/DEFECT_FIXES.md) |
| Authorization | Protected write operations enforce operation-specific passwords in the backend, including direct service calls. Public submissions remain supported. | [Backend authorization](reviews/BACKEND_AUTHORIZATION.md) |
| Integrity/moderation | Missing-record handling, SQL name uniqueness, rowversion checks, atomic grouped edit submissions/approvals. Durable moderation history is still pending. | [Integrity](reviews/RECORD_INTEGRITY.md), [grouped submissions](reviews/GROUPED_EDIT_SUBMISSIONS.md) |
| Filters/reads | Category and publication semantics fixed. Async/untracked/cancellable reads; SQL table paging with stable ordering; full-query distinct filter choices; lightweight selectors. | [Filtering](reviews/FILTERING_AND_SELECTION.md), [read stage](reviews/ASYNC_READS_AND_PAGING.md) |
| Category/chart structure | One pure applicability policy drives metadata, form checks, validation and normalization. Immutable client chart snapshots replace plotting state on `RopeDto`; chart recreation/callbacks were cleaned up. | [Category/chart stage](reviews/SHARED_CATEGORY_RULES_AND_CHART_STATE.md) |
| Persistence boundary | DTO-based rope/brand ports in Protocol; Logic no longer references Data; entity mapping stays inside Data. | [Persistence ports](reviews/PERSISTENCE_PORTS.md) |
| Client display | Immutable shared metadata; client column snapshots, visibility settings and formatting; awaited binding callbacks. | [Client column display](reviews/CLIENT_COLUMN_DISPLAY.md) |
| Operation forms | Separate operation components, typed shared fields, read-only/current-proposed views, stable loading selectors and direct toast models. | [Operation forms](reviews/OPERATION_FORMS.md) |
| HTTP v1 boundary | Registered routes, strict bounded binding, safe problems, publication filtering, protected moderator paging, server-derived writes and generated OpenAPI/TypeScript client. | [v1 reference](api/v1/README.md), [endpoint evidence](reviews/HTTP_V1_ENDPOINTS.md) |
| Calculations | Pure immutable measurement input/result with explicit units; service maps results and preserves calculation-record identity; invalid/unrepresentable numeric results fail before persistence. | [Calculator stage](reviews/PURE_CALCULATOR.md) |
| Terraform | Nine existing application/shared-SQL resources adopted; protected remote state; scoped federation identities; protected GitHub environments; private reviewed saved plans; credential-free CI. | [Infrastructure setup](infra/README.md), [automation](reviews/GITHUB_AZURE_AUTOMATION.md) |

Earlier API verification, 13 October: **264 C# cases passed, zero failures/skips with SQL opted in** (214 unit / 50 SQL), plus all **six Node client cases** including live local reads. Async rope command I/O and awaited Blazor form validation are complete (`9f9cbc6`); configurable API read/submission/moderator limits and a concurrency cap are complete in this checkpoint. Live throttling returned safe 429/Retry-After without valid writes; publication stays 162 published / 164 total. Release application build passes with zero errors and 61 existing warnings in isolated output. Browser duplicate-name validation passes after the final restart. These results predate the production release. See [async evidence](reviews/ASYNC_WRITES.md) and [rate-limit evidence](reviews/API_RATE_LIMITING.md).

The infrastructure checkpoint has a recorded successful [GitHub run](https://github.com/ropeparison/rope-parison/actions/runs/38280291954). Authenticated GitHub OIDC token exchange and the credentialed manual workflow remain unverified. A narrow read-only Azure release inspection was performed on 13 October; see deployment/README.md. GitHub settings and infrastructure ownership counts below retain their original verification dates.

## Local run and test setup

The user SDK is `%USERPROFILE%\.dotnet\dotnet.exe`; the machine's system SDK/PATH was not changed. From the source repository:

```powershell
$dotnet10 = "$env:USERPROFILE\.dotnet\dotnet.exe"
& $dotnet10 build RopeParison/RopeParison.csproj --configuration Release --no-restore
$env:ROPEPARISON_SQL_TESTS = '1'
& $dotnet10 test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release --no-restore
Remove-Item Env:ROPEPARISON_SQL_TESTS
```

Restore dependencies first in a fresh checkout. [Test instructions](RopeParison.Tests/README.md) describe the isolation contract. SQL tests create/drop only `RopeParison_Tests_<GUID>` databases on `localhost\SQLEXPRESS`; they do not use the app, audit database or Azure. Run the complete suite when changing persistence boundaries or transactions.

The application database is `RopeParison_Local` on `localhost\SQLEXPRESS`, using Windows integrated authentication. It has **164 ropes** and all thirteen migrations through 20261229103400_ComputedRopeMeasurements. The separate `RopeParison_Review_20260917` is the original audit import; preserve it as a read-only snapshot. Source BACPAC: `%USERPROFILE%\Downloads\ropeparisondata260917.bacpac`.

The local development URL normally uses http://localhost:5169. Use explicit local overrides for both connection strings as described in [the upgrade notes](reviews/DOTNET10_UPGRADE.md). Verify the listener and exact process command before restarting an instance. Do not allow a local launch or EF command to fall back to an Azure connection from configuration.

## Release position

The previous 14 October application release deployed bae57b9 on .NET 10 with the validated Syncfusion key and twelve Data migrations. Verification retained 164 ropes, including 162 published. Read [the release record](deployment/PRODUCTION_RELEASE_20261014.md) for evidence, recovery constraints and OIDC limitations. Older preparation notes describe historical work.

The [29 December release](deployment/PRODUCTION_RELEASE_20261229.md) is live with migration 13. Start future changes from current main. The original local development history contains a license key and must stay private. No push, merge, deployment or workflow enablement is authorized by this handover.

Blazor calls services directly. API limits are process-local and apply to HTTP routes. The [v1 reference](api/v1/README.md) covers the generated client. Angular and account sign-in remain deferred.

## Remaining limits and release work

- Account sign-in/authorization policies and durable submission/decision history remain outstanding. Approval/rejection removes suggestion rows; grouping is not an audit log.
- HTTP and Blazor rope commands/uniqueness checks now use async I/O; synchronous compatibility methods and maintenance helpers remain. Read pages cap at 200; chart/full-series/selector/choice limits are 5,000 and explicitly reject oversized results. The HTTP moderator page preflights/bounds child changes; legacy suggestion-inclusive Blazor reads still bound only parents. Production load/concurrency budgets have not been established.
- Column visibility/formatting and operation-specific forms are extracted; callbacks are awaited and timed toast/chart recreation is removed. The local Release build is warning-free. Legacy measurement labels still merit a consistency review. HTTP v1 routes are live. Integration tests and generated client types are in the repository.
- [Computed measurements](reviews/COMPUTED_MEASUREMENTS.md) are live. SQL derives all six values on read. The mass fraction approximation corrected 105 thickness estimates and left 59 unavailable. All 314 C# tests, the Edge suite and six client tests passed. The owner confirmed migration 13 committed in production (164 ropes, 105 estimates, 59 missing). The GitHub deployment passed live checks.
- The [validation upgrade](reviews/OPERATION_FORMS.md) is complete locally. The EF Core patch cleared the NuGet advisories. The unused grid, demo route and old browser scripts were removed locally. See [browser checks](reviews/SHAREABLE_URLS.md). Review Community License eligibility and open-source registration separately from key validity.
- GitHub application deployment succeeded. See [infrastructure checks](infra/README.md) and [recovery steps](deployment/README.md). A restore rehearsal remains outstanding.

## Infrastructure ownership and safe continuation

Subscription `RopeParisonSubscription`, resource group `RopeParison`. Shared SQL server `ropeparison` and database `RopeParisonData` serve **both RopeParison and SimpleBugTracker**. Future apps may reuse them; never import/manage the same resource from another state. SimpleBugTracker application resources and deploy-tester telemetry remain outside this configuration.

| Configuration | Authoritative state | Last verified managed resources |
| --- | --- | ---: |
| `infra/` | `strpstatead052b7b2015` / `tfproduction/production.tfstate` | 9 |
| `infra/state-bootstrap/` | Same account / `tfstate/bootstrap.tfstate` | 29 |

The old `tfstate/production.tfstate` is a retained historical copy. Bootstrap is owner-operated and excluded from automated applies. Read [state operations](infra/STATE_OPERATIONS.md) and [stable desired SQL inputs](infra/README.md) before any authenticated planning; do not regenerate desired settings from live Azure and silently accept drift. State/plan files can contain secrets; retain ignored private storage and protected access.

Terraform 1.16.5/AzureRM 4.81.0 locks include Windows and Linux. Credential-free checks use `infra/Test-Infrastructure.ps1`. Workflows are `.github/workflows/main_ropeparison.yml`, `infrastructure-checks.yml` and manual `infrastructure-production.yml`. The main application YAML was retained and updated, not deleted. Application deployment and the [plan-only verification](infra/README.md) succeeded on main. Terraform reported zero managed changes and skipped apply. The old app publishing profile was invalidated and its GitHub secret removed. Planning permits `main`/`major-update`; apply and app deployment require `main`, environment approval and their separate explicit write opt-ins. Do not merge solely to test the workflow without a release decision.

## Prompt for the next chat

> Read HANDOVER.md and confirm the latest branch and release record before starting the database and performance review. Verify Git status. Follow the user’s next request. Use explicit local SQL overrides, validate changes, update documentation and commit locally after each stage. No automatic deployment, push, merge or Angular pilot. Keep private artifacts untouched.
