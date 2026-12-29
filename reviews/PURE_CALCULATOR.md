# Pure rope calculator

Implemented locally on 13 October 2026, on `major-update`.

## Ownership and behavior

`RopeParison.Logic/Calculations/RopeCalculator.cs` owns the six derived measurements. Its immutable input contains diameter in mm, mass per unit length in g/m, and optional sheath percentage. Its immutable output contains total, sheath and core areas in mm², core diameter and radial sheath thickness in mm, and density in g/mm³. The calculator has no DTO, database, password, Blazor or Syncfusion dependency. It stays in the existing Logic assembly; an additional project is not needed for this extraction.

The user accepts sheath mass percentage as an approximation of cross-sectional area percentage. Estimated radial thickness is half the difference between outer and core diameters. An absent sheath percentage produces null for all four sheath/core-dependent values while retaining total area and density. See the [computed measurement review](COMPUTED_MEASUREMENTS.md) for the proposed storage change.

`RopeService` adapts the rope measurements to the calculator and maps its result onto the existing calculated-parameter DTO. It preserves the target object and its record IDs, and creates a missing target after a successful calculation. Validation and category normalization still precede calculation in the write path. Authorization, persistence and transactions retain their existing owners.

Nonpositive or nonfinite diameter/mass, and nonfinite or out-of-range sheath percentage, are rejected. The supported sheath interval remains strictly between 0 and 100. Arithmetic that produces nonfinite derived values or a zero total area/density is also rejected. This is a floating-point representability guard, not a new physical upper limit on rope measurements. Results are calculated before mapping, so a failed calculation cannot partially overwrite the calculated-parameter DTO or reach persistence through the write service. Extreme finite inputs may be rejected when an intermediate calculation exceeds the supported numeric range.

## Verification

- Release application build succeeded with zero errors; 98 existing nullable/component warnings remain.
- **168 tests passed, zero failures, zero skips**, with SQLExpress integration tests enabled. The 26 additional cases cover independently known geometry and unit conversion, area/diameter scaling, cross-section partitioning, radial thickness, null handling, deterministic independent results, invalid inputs, arithmetic overflow/underflow, DTO identity preservation, missing-target creation and failure before persistence.
- Existing calculation, validation, category-change, authorization, concurrency, transaction and paged-read regressions passed unchanged.
- The local app restarted at `http://localhost:5169` against `RopeParison_Local`.
- No schema migration, data backfill, infrastructure change or deployment was performed. The earlier snapshot findings and reviewed production backfill remain separate work; this extraction does not repair previously stored values.

```powershell
dotnet build RopeParison/RopeParison.csproj --configuration Release --no-restore
$env:ROPEPARISON_SQL_TESTS='1'
dotnet test RopeParison.Tests/RopeParison.Tests.csproj --configuration Release --no-restore
```

## Remaining resolution plan

This completes the pure-calculator portion of F17. The shared category policy and client-owned chart snapshots were completed in the [previous structural stage](SHARED_CATEGORY_RULES_AND_CHART_STATE.md).

1. Move application-facing persistence interfaces away from their implementation assembly, preserving command/transaction regression coverage and avoiding circular project references.
2. Move column visibility and formatting ownership into the client, and distinguish durable measurement metadata from mutable display settings.
3. Split the large submission/moderation form by operation and remove the remaining untracked UI callbacks.
4. Define separate read, submission and moderator HTTP contracts, then expose versioned endpoints with generated client types before starting the Angular pilot.
