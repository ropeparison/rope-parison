# HTTP v1 contract baseline

Completed locally on 13 October 2026 on `major-update`.

## Implemented boundary

[The v1 reference](../api/v1/README.md) records reserved paths, request/response semantics, examples, null/full-replacement behavior, limits, authentication, concurrency, errors and endpoint integration gates. These paths are not registered yet.

Protocol owns explicit v1 read, public-submission and moderator DTOs under `Http/V1`, separate from the mixed internal `RopeDto`. Create/edit requests accept complete editable measurements and brand/category identifiers. Read responses expose server-owned calculated values, publication state and an opaque version without suggestions, credentials or internal calculation-row IDs. Moderator responses project complete grouped proposals, including legacy rows, with typed JSON current/proposed values. Moderator credentials redact their string representation; endpoint logging must still exclude bodies/serialized credentials.

The existing shared Protocol assembly is sufficient for these DTOs; it has no new ASP.NET/EF/client dependency. Logic owns pure adapters to internal inputs, bounded query descriptors, public/moderator projections, wire metadata and safe problem bodies. No application service, database query or existing UI behavior was replaced. Domain validation/calculation and transactional writes stay behind the existing application services.

Requests use explicit category strings, strict members/required values/nullability, numeric JSON and opaque canonical eight-byte base64 versions. Root null and malformed JSON receive safe client errors. Input mapping requires the requested brand to match a server-resolved brand. Proposal mapping compares the client version before creating a candidate, including unchanged edits, and preserves the SQL version for the later write check. Category sorting maps to the SQL-supported display-label path. Query defaults preserve publication and existing omitted/empty selection behavior.

Metadata exposes applicable/required category measurements, wire field names, confirmed units and server-owned calculations without mutable display settings. Slippage units are left unspecified because existing metadata/forms disagree; drop counts have no percent unit. Existing stored calculated values are projected, not repaired/recalculated. The known domain/backfill work remains a release prerequisite.

Moderator projection rejects more than 5,000 changes per response rather than emitting partial groups; endpoint integration must add bounded database paging/child-count preflight. Other gates include strict HTTP binding/body limits, protected moderator reads, single-record publication checks, typed missing/mismatched submission outcomes, explicit application submission results, cancellation and generated OpenAPI/client types. See the reference for the exact remaining work; these contracts are not a claim that HTTP integration is complete.

## Verification

- Release application build passed: zero errors, 61 warnings, using `-p:BaseOutputPath=bin/contract-validation/` to avoid the running local app's locked output. No new HTTP-contract/adapter warnings were emitted.
- **240 tests passed, zero failures/skips**, including 39 SQL cases. This adds 41 unit cases and two SQL cases to the previous 197-case checkpoint.
- Unit cases cover category wire codes; rejection of server-owned/moderator fields at root/nested levels; required fields, null bodies and quoted numbers; canonical version tokens; safe public response shape; server calculation/validation; independent proposed DTOs; stale unchanged edits; resolved brand identity; null clearing; grouped typed moderation; default/filter/sort semantics; bounds and arbitrary-path rejection; metadata requirements/units; payload budgets; safe status/field error projection and credential string redaction.
- New SQL cases exercise translated v1 paging/category sorting/publication/empty selections and real grouped submission/approval with version advancement/stale detection. Existing validation, authorization, concurrency, rollback, calculations and reads still pass.
- No new browser checks or network-level HTTP checks were claimed: this stage adds contracts/adapters only, and the running app remains on the preceding operation-form build (PID at last verification 36528). Prior UI evidence is in [the form-stage notes](OPERATION_FORMS.md). True HTTP integration tests are required in the next stage.
- Git whitespace checks passed. SQL testing used only isolated `RopeParison_Tests_<GUID>` databases. No schema migration, local-app data change, production change, infrastructure change, push or deployment occurred.

## Next stage

Implement the documented HTTP routes in the existing web host, with strict binding, safe errors, existing backend password enforcement, publication filtering, rowversion/grouped-write semantics, bounded moderation reads and HTTP integration tests. Generate OpenAPI/client types from the live boundary before starting Angular. Keep all stages local on the coordinated `major-update` branch and commit after each validated stage.
