# .NET 10 upgrade — 17 September 2026

Implemented on `major-update`. All six projects, including tests, target `net10.0`. The app retains its existing Blazor Server hosting model; this does not introduce WebAssembly, Angular, or new render modes.

## Current checkpoint — 13 October 2026

The upgrade verification below is the historical 17 September baseline, not current failing-test status. All original failing cases have since been fixed and their exclusions removed from CI. The latest full local suite passes **168 cases including 37 SQL integration cases**, and the Release application build passes with zero errors and 98 existing warnings. Terraform adoption and protected automation are now implemented; production hosting remains a coordinated release task. See [current handover](../HANDOVER.md) and [test instructions](../RopeParison.Tests/README.md).

## Versions

| Component | Version |
| --- | --- |
| SDK (`global.json`, latest patch roll-forward) | 10.0.401 |
| Local ASP.NET Core/.NET runtime | 10.0.12 |
| EF Core and SQL Server provider/tools | 10.0.12 |
| Syncfusion.Blazor | 33.2.15 |
| Serilog.AspNetCore / Settings.Configuration | 10.0.0 / 10.0.1 |
| Blazored.FluentValidation / FluentValidation | 2.2.0 / 11.12.0 |
| Microsoft.NET.Test.Sdk | 18.10.1 |
| xUnit / Visual Studio runner | 2.9.3 / 4.0.0 |

The Blazored adapter is archived. FluentValidation remains on the compatible 11.x line for this bounded upgrade; replace the adapter and move to FluentValidation 12 in a separate change with form tests. Syncfusion's supported .NET 10 versions start at 31.2.10. Confirm the registered license covers the upgraded version before production deployment; no new license or entitlement was obtained here.

## Local use

The SDK was installed side by side at `%USERPROFILE%\.dotnet`; the system installation and PATH were not changed. In PowerShell, from the repository root:

```powershell
$dotnet10 = "$env:USERPROFILE\.dotnet\dotnet.exe"
& $dotnet10 build RopeParison.sln -c Release
& $dotnet10 test RopeParison.Tests/RopeParison.Tests.csproj -c Release
# For the complete local SQL suite, set ROPEPARISON_SQL_TESTS=1 as described in the test README.

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__dataConnection = 'Server=localhost\SQLEXPRESS;Database=RopeParison_Local;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:ConnectionStrings__securityConnection = $env:ConnectionStrings__dataConnection
& $dotnet10 run --project RopeParison/RopeParison.csproj -c Release --no-launch-profile --urls http://localhost:5169
```

The existing local instance must be stopped before starting another instance on port 5169. On another machine, install the SDK specified in `global.json` and use its `dotnet` executable. Use an IDE version that supports that SDK; the previously installed Visual Studio 2022 is not the build environment verified here.

## Historical upgrade verification — 17 September 2026

- Release build: passed, 115 warnings, zero errors. Existing nullability, async and component-parameter warnings remain; they were not suppressed.
- Release publish of the web project: passed. The passing-only test command separately passed all 15 cases.
- Full tests: 15 passed, 11 known-defect cases failed, zero skipped. Compared failed test names with the original .NET 7 TRX: exactly the same failures.
- NuGet vulnerability audit, including transitive dependencies across all six projects: no known vulnerable packages reported at the time of the audit. This is not a general security clearance.
- Browser check against `RopeParison_Local`: rope grid loads; next-page interaction changes rows and page number; empty add-form submission displays required-field errors. No successful write was submitted.
- Database schema and data repairs are outside this change. No migration was applied.
- Read-only EF check: no pending model changes, no pending migrations, 164 ropes in the local database.

At the upgrade checkpoint, the GitHub workflow read `global.json`, ran the passing baseline, published only the web project, and used v4 artifact actions and the v3 Azure deploy action. It excluded known-defect tests at that checkpoint; those exclusions have since been removed. No workflow was dispatched and nothing was deployed to Azure. Confirm the App Service .NET 10 stack and Syncfusion license before deployment. Terraform adoption has since been completed; authenticated workflow verification and the coordinated production release remain pending.

## References

- [Microsoft .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [EF Core 8 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/breaking-changes)
- [EF Core 9 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-9.0/breaking-changes)
- [EF Core 10 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/breaking-changes)
- [Syncfusion version compatibility](https://blazor.syncfusion.com/documentation/common/how-to/version-compatibility)
- [Blazored.FluentValidation maintenance notice](https://github.com/Blazored/FluentValidation)

## Local dependency cleanup after the December release

FluentValidation 12.2.0 replaced the 11.x dependency and archived adapter. See [form checks](OPERATION_FORMS.md). Restore flagged System.Security.Cryptography.Pkcs 9.0.11 through SQL Client. Updating the EF Core packages together to 10.0.16 resolved Microsoft.Data.SqlClient 6.1.8 and System.Security.Cryptography.Pkcs 10.0.13. No runtime installation, schema change or deployment was performed.

The solution built with 28 warnings and no errors. The deployment Inspector built cleanly. NuGet reported no known vulnerable packages including transitive dependencies in the solution and Inspector. All 318 SQL-enabled tests passed, including the EF model check. Local Edge checks passed for all four form routes and the API returned the expected calculated thickness for rope 1035.
