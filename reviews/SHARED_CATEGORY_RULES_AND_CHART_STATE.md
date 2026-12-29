# Shared category rules and separate chart state

Implemented locally on 12 October 2026, on `major-update`.

## Category policy

`CategoryRules` in Protocol is the pure, authoritative applicability policy for the eleven category-dependent measurements. Single, Half and Twin rating combinations determine the existing requirements, including the shared one-strand static elongation for Single and Half. Half-and-Twin has both ratings; Triple has all three. Missing/unknown categories enable no measurements and invalid categories still fail validation.

Validation extensions and form-facing `CategoryService` delegate to that policy. Drop-count validation now uses the same checks as the other measurements. Existing write normalization consumes those service checks, so changing applicability has one owner. `CategoryDto.ApplicableMeasurements` exposes a read-only field list derived from the policy for future client metadata; labels and standard metadata remain unchanged.

The unused database-facing category service and its registration have been removed. Enumerating category metadata no longer requires a database factory. Existing convenience methods and the `GetAllCategorys` spelling remain to avoid unrelated caller changes.

## Chart projection

`RopeDto` now contains rope data without plotting coordinates, formatted axis values, tooltip text or the reflection indexer. Chart projection and property-path reading live in the Blazor project. Immutable `ChartPoint` snapshots have no reference to the source rope, so plotting the same record in another chart cannot overwrite its state. Nested values and nullable measurements remain supported, and integers retain integer formatting.

Scatter and bubble series consume those points. Line charts also project each selected measurement into a separate point series, rather than placing tooltip/view fields on shared ropes. Tooltip data is structured JSON and its mapping is explicit on scatter/bubble series.

The three chart pages rebuild their local series synchronously and change a Blazor component key when the data, axes or display options change. This preserves the chart recreation workaround while removing `async void`, forced renders and timed removal/recreation from those pages. Attribute/display callbacks return awaited tasks where asynchronous callbacks are needed. See Microsoft's [component-key guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/element-component-model-relationships?view=aspnetcore-10.0).

## Verification

- Release application build: zero errors; existing nullable/component warnings remain.
- **142 tests passed, zero failures, zero skips**, with SQLExpress regressions enabled. Eleven new cases cover the independent five-category requirement matrix across metadata/form checks/validation/normalization, missing or invalid categories, immutable chart snapshots, nested and integer values, null measurements, JSON tooltip text and the rope serialization contract.
- Existing SQL tests continue to verify category-change submission/approval, normalization, concurrency tokens, authorization, transactional behavior and paged reads after the contract change.
- Browser checks against `RopeParison_Local` cover scatter/bubble/line rendering, string and numeric X axes, nested calculated values, integer bubble sizes, data-label toggles, point tooltip values/units, category-dependent form controls and table rendering. Line series retain the full filtered 99-row selection.
- Browser verification performs no application database writes. No migration, infrastructure change or deployment is required.

```powershell
dotnet build RopeParison/RopeParison.csproj --configuration Release --no-restore
$env:ROPEPARISON_SQL_TESTS='1'
dotnet test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release --no-restore
```

## Remaining resolution plan

This completes the category applicability and chart-projection portions of F16/F17, plus the chart/attribute/display callback portion of F14. It does not complete every item in those findings.

1. Pure calculator extraction was completed on 13 October 2026; see [calculator evidence](PURE_CALCULATOR.md). Move application-facing persistence ports away from their implementation assembly next, preserving the transactional command regressions.
2. Move column visibility/formatting ownership out of application services. `RopePropertyInformationDto` still carries visibility state; separate durable API metadata from client display settings when defining HTTP contracts.
3. Split the large moderation form into operation-specific components. The column-visibility component still has an `async void` callback, and the toast still has its earlier delay; these are remaining UI cleanup work.
4. Define distinct API read/request/moderator contracts and expose versioned endpoints before starting the Angular pilot. The current `RopeDto` is cleaner but is still a shared read/write/moderation model, not a finalized public API contract.

The policy describes the application's existing category rules; it does not introduce new climbing-standard requirements or change stored measurements.
