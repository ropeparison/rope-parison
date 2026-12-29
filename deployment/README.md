# Production release preparation

[29 December production release](PRODUCTION_RELEASE_20261229.md) completed through GitHub Actions. The deployment switch is off.

## GitHub application release

The owner has applied [migration 13](COMPUTED_MEASUREMENTS.md) in production. Review the PR into main and require the application build and infrastructure checks to pass. SQL integration tests run separately on local SQL Express. Keep the production switch off during review.

Before deploying, verify the .NET 10 rollback package and set the Azure App Service setting `Syncfusion__LicenseKey` securely. Supply the same environment variable for local licensed runs. Never paste the key into GitHub or source. The app skips registration when the setting is absent.

After merge, with release approval, set the repository variable `ROPEPARISON_PRODUCTION_DEPLOYMENT_ENABLED` to `true`, dispatch the app workflow on main and review the Production environment approval. Confirm the selected SHA. Return the variable to false after the run. Verify the [live comparisons](../reviews/SHAREABLE_URLS.md) and [measurements](COMPUTED_MEASUREMENTS.md). Follow the reconciliation steps there before reverting the app.

## Recovery checklist

- For an application regression, pause rope writes, check the target version and package checksum and follow [legacy reconciliation](COMPUTED_MEASUREMENTS.md) before starting an older reader. Keep deployment packages private. Verify the grid, API and moderation queue before resuming writes.
- For data loss, record the incident time in UTC. Verify the live earliest restore point and retention policy. The December housekeeping check found the shared database online with seven days of short-term retention and zone-redundant backup storage. This check did not rehearse a restore.
- Coordinate with SimpleBugTracker before any shared database recovery. With cost approval, use [Azure SQL point-in-time restore](https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups?view=azuresql) to a separately named database. Keep both apps on the original while inspecting the copy. Verify migration history, rope counts, pending submissions and the other application's records. Reconcile changes since the chosen time before a targeted repair or coordinated cutover.
- For a rehearsal, record elapsed time and validation results, then remove the temporary database with owner approval. Follow the [state recovery guide](../infra/STATE_OPERATIONS.md) separately for Terraform state.

## Historical preparation notes

**Released 14 October 2026:** see [production release record](PRODUCTION_RELEASE_20261014.md). Preparation statements below retain their checkpoint dates; live hosting is now .NET 10 and both reviewed migrations are applied.

Prepared 13 October 2026 for `major-update`. The user accepts downtime and does not want a paid dev environment. Use the existing site for a coordinated maintenance-window release; no Azure dev resources are required. This document does not authorize production writes.

## Verified position

- The local branch targets .NET 10. Latest application evidence: 264 C# cases (including 50 isolated SQL cases), six client cases, TypeScript checks and browser validation passed. See [handover](../HANDOVER.md).
- Read-only Azure inspection on 13 October found the existing Linux F1 plan, `DOTNETCORE|7.0` hosting, and an online Basic 5-DTU `RopeParisonData` database without an elastic pool. Another ordinary Basic database would be billed separately. Keep existing tiers.
- Azure reports seven-day short-term SQL retention and earliest restore time `2026-10-06T13:17:11.216556+00:00`. This proves reported backup availability, **not a successful restore rehearsal**. Recheck immediately before release.
- SQL is shared with SimpleBugTracker. A database restore affects both applications and may lose writes from both since the selected restore point.
- Terraform still declares .NET 7. The existing deployment runtime guard correctly blocks a .NET 10 artifact until both declared and live hosting match.
- Production SELECT-only preflight passed: 164 ropes, zero invalid names, zero duplicate normalized-name groups, and exactly ten Data migrations through `20240206094359_Mig10`. Neither new migration is applied. The query inspects the shared history table; it does not independently identify a separate Security migration history.
- Framework-dependent publish succeeded with the existing warnings. All 15 infrastructure/deployment helper checks passed. The Inspector builds with zero errors. Generated SQL was rehearsed from an empty ten-migration baseline into all twelve migrations and repeated successfully on a disposable local GUID database, then that database was dropped. This is a schema rehearsal, not an Azure restore or a production-data clone.
- Rehearsal caught sqlcmd's default `QUOTED_IDENTIFIER` incompatibility with the computed-column index. The generator now emits all required index session options explicitly. Reviewed script touches only Ropes/RopeEditSuggestions schema and migration history, with no data repair or unrelated table changes.
- Follow-up configuration inspection confirms both named SQLAzure connection overrides and all three `Security__Password__Verify/ApproveEdit/Delete` settings exist and are nonempty. Values were never printed or exported. SQLAzure overrides map to .NET connection strings; they do not need duplicate `ConnectionStrings__...` app settings. Authentication connectivity at startup remains a deployment smoke check.
- Production deployment history reports active successful deployment `72489b69-2b85-439f-8ed1-95816022f94f`, completed 5 November 2024. This ID identifies the current deployment but is not a recoverable artifact or source commit.
- `Protect-PublishedConfiguration.ps1` removes ConnectionStrings and Security.Password from every top-level published appsettings file, preserves other configuration and requires a published runtimeconfig marker. Local output was sanitized and checked; CI now performs the same step before artifact upload. The repository source settings were not changed. The archive still contains the compiled licensing key and must remain private.
- A proposed SCM download of the current deployed directory was rejected by automatic approval review because it could export production secrets/licensing keys. No download occurred. Explicit user approval is required for this sensitive rollback export; alternatively obtain a verified sanitized artifact from the original deployment build. Do not retry via another route without authorization.
- The user subsequently explicitly approved the sensitive export. The SCM download succeeded: `deployment/private/production-rollback.zip`, 32,018,045 bytes, 283 entries, SHA-256 `8dbcd30c40af3be95344fb266754a169ac6ab8ec5f64bf931e4fa938f57f66a2`. ZIP integrity passed, RopeParison.dll is present and runtime metadata specifies net7.0 / .NET and ASP.NET Core 7.0.0. Metadata is saved privately alongside it. The archive is not committed, extracted or executed. Redeployment and compatibility with the expanded schema remain untested. The snapshot excludes App Service environment settings, so those existing settings must be retained.
- The user confirms the free Syncfusion licence. [Community License](https://www.syncfusion.com/products/communitylicense) includes Blazor; [key generation documentation](https://blazor.syncfusion.com/documentation/getting-started/license-key/how-to-generate) requires the correct version/platform key. This establishes the reported licence type, not validation of the existing registered key for 33.2.15. Obtain or verify the matching key through the user's account before release; no purchase or account change is required by this preparation stage.

## Inspection and script generation

`Inspector` references Data only and never loads the application's configuration. It has no migration-apply command. Build with the repository .NET SDK:

```powershell
dotnet build deployment/Inspector/Inspector.csproj -c Release
$script = dotnet deployment/Inspector/bin/Release/net10.0/Inspector.dll script 20240206094359_Mig10
if ($LASTEXITCODE -ne 0) { throw 'Generation failed; preserve the previous reviewed script.' }
$script | Set-Content deployment/private/data-migrations.sql
```

An optional final migration ID limits the target for baseline rehearsals. Backward migration generation is rejected. Preserve generated scripts privately and review/checksum them before any execution. `inspect-production RopeParisonData` executes the fixed [SELECT-only preflight](Preflight.sql) against the named existing Azure database with an explicit `ROPEPARISON_RELEASE_SQL_TOKEN` in memory. Obtain the token using the existing Azure sign-in for `https://database.windows.net/`; never print/store it, and remove the environment variable afterwards. ApplicationIntent is an additional routing hint, not an authorization boundary: the fixed query is what prevents writes. Failed access does not trigger firewall or permission changes.

## Required evidence before changing production

1. Record the production Data and Security migration histories using read-only access. Do not assume the September local import represents current production. Compare against committed migrations; generate and review an idempotent SQL script from that exact baseline. Migration tooling requires an explicit `ROPEPARISON_MIGRATION_CONNECTION`; never use source defaults implicitly.
2. Check names for null/blank values, lengths exceeding 150 characters and duplicates under the migration's trimmed `Latin1_General_100_CI_AS` comparison. The uniqueness migration deliberately fails on incompatible data. Agree any correction separately. Do not include the pending thickness backfill in this release.
3. Retain a known working production artifact, runtime configuration and private settings for rollback. Verify access to the restore operation, destination naming and connection switch; a point-in-time restore creates a separate database and can incur charges. Do not perform a billable rehearsal without agreeing its cost.
4. Confirm Syncfusion production licensing; the registered source key does not establish entitlement for version 33.2.15. Production keys have passed presence/nonempty checks without printing values. Publish artifacts must run `Protect-PublishedConfiguration.ps1` before upload; verify explicit Azure overrides before startup.
5. Review a saved Terraform plan changing only the site's runtime to .NET 10. Preserve F1, SQL, firewall, credentials and telemetry settings. Keep both workflow write opt-ins false during preparation. Verify the replacement OIDC deployment path and preserve existing recovery credentials until it works.
6. Verify App Service proxy/client-IP behavior before relying on per-IP API budgets. Never trust arbitrary forwarding headers. Existing limits are process-local and do not cover Blazor service calls.

## Maintenance-window sequence

1. Record release commit, artifact checksum, current runtime, exact migration histories and a UTC restore point. Coordinate the shared-database rollback implications with SimpleBugTracker.
2. Stop RopeParison to freeze its submissions. If database restore is the fallback, arrange a write freeze for SimpleBugTracker too; stopping RopeParison alone does not freeze the shared database.
3. Apply only the reviewed schema changes. The two new Data migrations add name uniqueness/rowversion and grouped submission IDs. Leave unrelated tables, Security schema and stored calculation values unchanged unless the reviewed migration history explicitly requires otherwise.
4. Apply the saved runtime plan, deploy the reviewed .NET 10 artifact using the verified deployment path, verify configuration, then start the site. Do not merge or enable automatic production deployment merely to test federation.
5. Check homepage and `/ropes`, a representative table/filter/chart, `/api/v1/openapi.json`, publication filtering and browser validation. Exercise a clearly identified submission/moderation cycle only with release approval; record and remove test data through supported operations. Confirm safe API errors and logs without exposing secrets.
6. Reopen writes only after checks pass. Record observed results, migration IDs and the deployed artifact/commit. Disable temporary deployment opt-ins after the release if no ongoing automatic deployment policy has been agreed.

## Rollback decision

Before reopening writes, prefer reverting the application artifact and runtime together if the old application has been verified against the expanded schema. That compatibility is currently unverified. Do not blindly run migration `Down`: grouped submission IDs would be discarded, and dropping concurrency/uniqueness protections may change behavior.

If schema/data recovery is necessary, stop both consumers' writes, restore to the recorded point into a separate database, validate both consumers, and deliberately switch their connection settings. Retain the failed database for diagnosis. A restore can discard newer writes; obtain a concrete recovery decision before doing it. Never delete the shared server/database or weaken its protection as a rollback shortcut.

## Current release status

14 October candidate checkpoint: the supplied key is now registered in Program.cs and validates with Syncfusion.Licensing 33.2.15. Publish passed, both appsettings files were sanitized, and private release.zip passed ZIP/configuration checks. All 15 helper/deployment checks pass. Terraform's saved private runtime10.tfplan contains exactly one in-place update to azurerm_linux_web_app.ropeparison; comparing before/after confirms only site_config.application_stack.dotnet_version changes from 7.0 to 10.0. No plan was applied. F1, SQL, network and other settings are unchanged. Runtime guard passes against the **proposed** DOTNETCORE|10.0 value; this was a candidate check, not a live Azure runtime check. Checksums for artifact, SQL script and saved plan are in ignored deployment/private/release-checksums.json.

The candidate production action is a maintenance window on ropeparison: stop the site, recheck production preflight/restore window, apply the two reviewed Data migrations and the saved runtime plan, deploy the private sanitized ZIP with the existing operator Azure sign-in, start and run browser/API smoke checks. Keep workflow opt-ins false and do not push/merge merely for this direct release. This avoids claiming untested OIDC as the deployment route. Request approval of this concrete production write scope before executing it. SQL restore remains untested/billable; the captured net7.0 rollback archive requires reverting runtime too, and old-app compatibility with the expanded schema is not yet demonstrated. Coordinate SimpleBugTracker writes before any database restore.

14 October licensing check: the user-supplied key passed Syncfusion.Licensing 33.2.15.0's offline ValidateLicense(Platform.Blazor). The key differs from the currently registered source key; it was tested in memory, not installed, printed or committed. The matching key must be registered before release. Community License terms allow Blazor/commercial use while eligible (annual gross revenue below USD 1 million, at most five developers/ten employees, and outside capital never over USD 3 million). If this project is distributed as open source, Syncfusion's Community License FAQ additionally requires contacting them to register it. Account eligibility/open-source registration are not established by an offline key check.

Preparation only. Production Data migration history, name preflight and required configuration presence are verified; the approved rollback archive is captured and integrity checked. Redeployment/old-app schema compatibility, SQL restore rehearsal, upgraded Syncfusion key, startup connectivity and OIDC deployment remain unverified. No production schema, runtime, application, workflow opt-in or paid dev resource was changed. Downtime tolerance removes the need for a staging slot; it does not remove these data and recovery checks.

References: [Azure SQL billing](https://azure.microsoft.com/en-gb/pricing/details/azure-sql-database/single/), [point-in-time recovery](https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups?view=azuresql), [deployment runtime guard](../.github/scripts/Test-DeploymentRuntime.ps1).
