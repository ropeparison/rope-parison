# RopeParison major-update handover

## Start here

Continue in this checkout on **`codex/validation-cleanup`**. Check `git status --short --branch` and `git log -6 --oneline`. The latest tested code is the no-change edit message. The branch is under review in a pull request to main. Until it merges, main does not contain this work.

- **Live** — PR #17, `eefa9f8` on remote main. The production database has migration 14. The local main branch is older. Do not merge or publish the earlier private development history.
- **Local** — release and infrastructure records (`d52bcd2`, `2ca55e9`), shared form validation (`c7537ca`), EF patch (`1ca88c5`), UI cleanup (`0f1723f`), [pending-edit limits](reviews/PENDING_EDIT_LIMITS.md) [async-only data access](reviews/SYNC_PATHS_AND_RATE_LIMITS.md) and [legacy table removal](reviews/LEGACY_CALCULATION_TABLE.md). The last full Release build had zero warnings and errors. All 340 tests passed with SQL enabled, along with local Edge checks. Earlier counts below and in reviews are historical.
- **Next** — the database and performance stages below are complete locally. Individual accounts and durable moderation history come next. Keep the Blazor site working as the alternative.
- **Mobile-first UI** — a first read-only Angular version is on `codex/angular-mobile`. The same app serves it as the default site at `/`, with Blazor starting at `/ropes`. It is not merged or deployed. See [design, checks and open points](reviews/MOBILE_UI.md).

## Database and performance plan

1. **Pending edits are bounded (done).** Every read that returns pending edits rejects more than 5,000 changes before loading them. See [behaviour, evidence and open points](reviews/PENDING_EDIT_LIMITS.md). Each rope accepts at most 50 submissions awaiting review.
2. **Synchronous database paths are removed (done).** Rate limits now apply per visitor on App Service through an app change, which takes effect at the next release. See [evidence and the live check to run](reviews/SYNC_PATHS_AND_RATE_LIMITS.md). Avoid live load tests without approval.
3. **Legacy calculation table removed (done).** Migration 14 is applied in production and `RopeParison_Local`. See [the removal](reviews/LEGACY_CALCULATION_TABLE.md).
4. Next, revisit [individual authorization](reviews/BACKEND_AUTHORIZATION.md) and [durable decision history](reviews/GROUPED_EDIT_SUBMISSIONS.md). No identity provider has been selected.

## Intent and working agreement

- Keep Blazor Server and the existing HTTP API. The owner has since asked for a mobile-first Angular UI as the default site, with Blazor as the alternative. Prioritize comparison usability and correctness.
- Always fix forward. The owner does not need rollback support.
- Validate, document and commit locally after every stage. Further deployments require authorization.
- Individual sign-in is a required later improvement, explicitly deferred by the user. Google accounts are a possible provider, not a chosen implementation. Retain backend shared-password enforcement in the meantime.
- The December release is live. Do not infer authorization to push, merge, enable production workflows, change hosting, migrate production SQL or deploy from authorization to continue local development.
- The user allows updates to the existing untracked `CLAUDE.md`. Keep it uncommitted. Do not include private inputs, state, plans, credentials or logs in commits.

## Completed work and evidence

**Shareable comparisons, deployed.** Readable v1 links, shared sidebar selection, independent display settings, a single responsive navigation header, readable grid columns, mobile cards, charts that resize with the sidebar, reset, clipboard fallback and history restoration are implemented. See [browser and test evidence](reviews/SHAREABLE_URLS.md).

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
| Calculations | SQL derives six measurements on read. The C# calculator validates inputs and results before persistence. Migration 14 removes the legacy table. | [Calculator stage](reviews/PURE_CALCULATOR.md) |
| Terraform | Nine existing application/shared-SQL resources adopted; protected remote state; scoped federation identities; protected GitHub environments; private reviewed saved plans; credential-free CI. | [Infrastructure setup](infra/README.md), [automation](reviews/GITHUB_AZURE_AUTOMATION.md) |

[Async writes](reviews/ASYNC_WRITES.md) and [HTTP rate limits](reviews/API_RATE_LIMITING.md) are live. The [application workflow](deployment/PRODUCTION_RELEASE_20261229.md) and [Terraform plan](infra/README.md) both authenticated successfully. Terraform apply was skipped.

## Local run and test setup

The user SDK is `%USERPROFILE%\.dotnet\dotnet.exe`; the machine's system SDK/PATH was not changed. From the source repository:

```powershell
$dotnet10 = "$env:USERPROFILE\.dotnet\dotnet.exe"
& $dotnet10 build RopeParison.sln --configuration Release --no-incremental
$env:ROPEPARISON_SQL_TESTS = '1'
& $dotnet10 test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release --no-restore
Remove-Item Env:ROPEPARISON_SQL_TESTS
```

Build the [mobile UI](RopeParison.Mobile/README.md) first if you need the home page or want to publish. Restore dependencies first in a fresh checkout. [Test instructions](RopeParison.Tests/README.md) describe the isolation contract. SQL tests create/drop only `RopeParison_Tests_<GUID>` databases on `localhost\SQLEXPRESS`; they do not use the app, audit database or Azure. Run the complete suite when changing persistence boundaries or transactions.

The application database is `RopeParison_Local` on `localhost\SQLEXPRESS`, using Windows integrated authentication. It has **164 ropes** and all fourteen migrations through 20261229174500_RemoveLegacyCalculations. The separate `RopeParison_Review_20260917` is the original audit import; preserve it as a read-only snapshot. Source BACPAC: `%USERPROFILE%\Downloads\ropeparisondata260917.bacpac`.

For browser checks, start the current build on a free local port. Set `ROPEPARISON_URL` to that origin for `node RopeParison.Tests/comparisons.cjs`. Port 5183 was used for cleanup and 5169 is the suite default. Verify which build is running. Use explicit local overrides for both connection strings as described in [the upgrade notes](reviews/DOTNET10_UPGRADE.md). Verify the listener and exact process command before restarting an instance. Do not allow a local launch or EF command to fall back to an Azure connection from configuration.

## Release position

The previous 14 October application release deployed bae57b9 on .NET 10 with the validated Syncfusion key and twelve Data migrations. Verification retained 164 ropes, including 162 published. Read [the release record](deployment/PRODUCTION_RELEASE_20261014.md) for evidence, recovery constraints and OIDC limitations. Older preparation notes describe historical work.

The [29 December release](deployment/PRODUCTION_RELEASE_20261229.md) is live with migration 13. The original local development history contains a license key and must stay private. No push, merge, deployment or workflow enablement is authorized by this handover.

Blazor calls services directly. API limits are process-local and apply to HTTP routes. The [v1 reference](api/v1/README.md) covers the generated client. Account sign-in remains deferred.

## Remaining limits and release work

- Account sign-in/authorization policies and durable submission/decision history remain outstanding. Approval/rejection removes suggestion rows; grouping is not an audit log.
- All rope and brand database operations use async I/O. Read pages cap at 200; chart/full-series/selector/choice limits are 5,000 and explicitly reject oversized results. All suggestion-inclusive reads count and bound child changes. Production load/concurrency budgets have not been established.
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

> Read HANDOVER.md in the existing checkout on `codex/validation-cleanup`. The database and performance stages are complete. Start with the open decisions in the plan above. Use local SQL only. Run the full SQL-enabled suite and relevant browser checks, update documentation and commit locally after each stage. Keep CLAUDE.md untracked and private artifacts untouched. No push, merge, deployment or cloud changes.
