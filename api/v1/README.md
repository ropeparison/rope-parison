# RopeParison HTTP v1 contract

The v1 routes run in the existing ASP.NET Core host. C# types live in `RopeParison.Protocol/Http/V1`, adapters in `RopeParison.Logic/Http/V1`, and handlers/schema generation in `RopeParison/Api`. The existing Blazor UI still calls application services directly. See [endpoint verification](../../reviews/HTTP_V1_ENDPOINTS.md). Deployed to production on 14 October 2026; see [release evidence](../../deployment/PRODUCTION_RELEASE_20261014.md).

## Resource paths

These routes are registered. `GET /api/v1/openapi.json` exports OpenAPI 3.1 from the registered operation metadata and JSON contracts. Unknown API paths return a JSON 404 rather than the Blazor HTML fallback.

| Method and path | Request / response | Semantics |
| --- | --- | --- |
| `GET /api/v1/metadata` | `ApiMetadataResponse` | Category codes, applicable/required fields, units, sort keys and limits. |
| `GET /api/v1/brands` | Array of `BrandResponse` | Bounded existing brand choices. |
| `GET /api/v1/ropes/{id}?includeUnverified=false` | `RopeResponse` | Public single record; unverified records are excluded unless explicitly requested. |
| `POST /api/v1/ropes/query` | `RopePageRequest` / `RopePageResponse` | Read-only selection, ordered page and full filtered count. |
| `POST /api/v1/ropes/series` | `RopeSeriesRequest` / `RopeSeriesResponse` | Complete bounded selection for charts; never truncate silently. |
| `GET /api/v1/ropes/options?includeUnverified=false` | Array of `RopeOptionResponse` | Lightweight bounded public choices. |
| `POST /api/v1/ropes/submissions` | `CreateRopeSubmissionRequest` / `SubmissionAcceptedResponse` | Public creation; always unverified, pending moderation. |
| `GET /api/v1/ropes/{id}/submissions` | Array of `SubmissionResponse` | Public list of the edits waiting for a published rope; an unverified or missing rope is 404. |
| `POST /api/v1/ropes/{id}/submissions` | `EditRopeSubmissionRequest` / `SubmissionAcceptedResponse` | Public complete proposed values; one atomic grouped submission. |
| `POST /api/v1/moderation/query` | `ModerationQueryRequest` / `ModerationPageResponse` | Password-protected page of ropes with complete pending groups. |
| `POST /api/v1/moderation/ropes/{id}/verify` | `VerifyRopeRequest` | Verify password and expected rope version; success 204. |
| `POST /api/v1/moderation/ropes/{id}/delete` | `DeleteRopeRequest` | Delete password and expected rope version; success 204. |
| `POST /api/v1/moderation/submissions/{id}/approve` | `ApproveSubmissionRequest` | Approve-edit password and expected rope version; atomic group approval; success 204. |
| `POST /api/v1/moderation/submissions/{id}/reject` | `RejectSubmissionRequest` | Approve-edit password; remove the complete group; success 204. |

Read-only query POSTs allow typed arrays and selection objects without depending on a grid library's URL syntax. They do not change state. Normal reads return 200. Public submissions return 202 after persistence succeeds, indicating that moderation is still pending; `changed:false` reports an unchanged edit without creating a group. The response has no receipt. The server keeps a [history](../../reviews/ROPE_HISTORY.md), which has no HTTP route.

## JSON and write ownership

Use camelCase properties, JSON numeric values, explicit nulls and the category codes `single`, `half`, `twin`, `halfTwin`, `triple`. Category ordinals and unknown codes are rejected. `ApiJson.ReadRequest<T>` uses strict request options: unknown members, missing required values, null non-nullable values, quoted numbers and root null are invalid. Do not use default Web JSON options for inbound v1 requests. Future clients should tolerate additive response fields.

Create and edit bodies contain `values`: name, brand ID, category, diameter in mm, mass per metre in grams, and the existing optional measurements. Edit requests also require `expectedVersion`; the rope ID comes only from the path. These are full proposed values, not patches. Omitted nullable measurements mean null/clear; callers must send every existing optional value they want to retain. Optional category-dependent values may be null in JSON but the existing backend validator requires the applicable measurements and drop counts. JSON shape checks do not replace backend finite-number, category, uniqueness or measurement validation.

Client bodies cannot set record IDs, verification flags, calculated parameters, rowversions, suggestion lists or public credentials. Brand labels and category metadata are resolved by the server; the input brand ID must match a real resolved brand. Mapping creates a fresh internal DTO and leaves derived values for the existing calculator/write service. The edit mapper checks the client version against the loaded current record before preparing a candidate, including unchanged edits; it does not mutate the current record.

See [create](examples/create.json), [edit](examples/edit.json) and [page](examples/page.json) examples. Example IDs/version tokens are illustrative; obtain actual IDs and versions from reads.

## Public reads and metadata

`RopeResponse` contains `id`, `version`, `brand` (ID/name), `verified`, `values` and `calculated`. It exposes no suggestion records, moderation credential or internal calculation-row ID. Numeric values remain numeric; nullable measurements remain null. Public values include category codes, rather than serialized internal category objects, enum IDs or UI settings.

The version is an opaque canonical base64 encoding of eight SQL rowversion bytes. Clients copy it unchanged. It is not a timestamp, authentication token or HTTP ETag. A malformed expected version is 400; a stale one is 409. Approval/verification/deletion must retain SQL's existing concurrency checks after the initial read so a race between read and write is still rejected. Rejection keeps its existing behavior: it removes suggestions, does not modify the rope and does not check a rope rowversion.

Wire measurement names state units where confirmed (`diameterMm`, `massPerMetreGrams`, `...Kn`, `...Percentage`, calculated `...Mm2`/`...Mm`). Percentages retain the stored 0�100 scale, not a 0�1 ratio. Sheath-slippage metadata and existing forms disagree about units, so `sheathSlippage` retains the raw value with metadata `unit:null` pending domain confirmation. Drop counts are integers with no percent unit, regardless of the legacy label. The mapper returns existing stored calculated values; it performs no read-time recalculation or legacy thickness repair. Radial thickness/cross-section assumptions and the existing data-repair plan must be resolved before production release.

Metadata distinguishes server-owned calculated fields, global requirements and requirements per category. It includes the authoritative applicability union for multi-rated ropes. `brandId` describes write/choice identity, while public reads put that ID at `brand.id`; its sort key is `brand` (brand name). Sort keys are explicitly listed. Metadata contains no visibility, number formats, chart coordinates or mutable client state.

## Reads, bounds and ordering

Public reads exclude unverified ropes by default, including explicitly selected IDs and single-record reads. `includeUnverified:true` is an intentional public opt-in, matching the current application.

For rope IDs and categories, omitted/null means unrestricted and an explicit empty list means no matches. Brand IDs retain the existing selector semantics: omitted/null/empty means unrestricted. Each ID list has at most 500 positive IDs; categories at most five entries. Range endpoints must be finite and minimum cannot exceed maximum. Page offsets are nonnegative; page sizes are 1�200, default 50. There are at most eight allowlisted sort fields; nested internal paths and arbitrary properties are rejected. Category sorting maps to the existing SQL display-label sort. Existing SQL adds the stable rope-ID tie-breaker.

Complete series and public choices have the current 5,000-row limit; oversized results fail with no partial success. Moderator pages use the same page-size limit and contain complete groups. A moderation response may contain at most 5,000 proposed field changes across all ropes; a single oversized rope also fails. Both the mapper and persistence layer enforce this budget. Moderator SQL reads page the parents, count matching children before materialization, and return complete groups under a serializable read transaction. An oversized page returns 422 without partial output.

## Moderation and errors

Moderator requests carry `credentials.password` in the HTTPS JSON body, never in a query string. Use the operation-specific existing backend checks, including approve-edit credentials for moderator reads. No new accounts, session cookies or authentication scheme are introduced. Never log request bodies, credentials or serialized moderator request objects. Credential `ToString()` is redacted, but serialization must retain the password to send it; redacted string formatting is not a general logging safeguard.

A moderation response combines a public rope snapshot with grouped changes. Each change has a stable v1 field name and typed JSON current/proposed value (brand IDs are numbers, categories are codes, a clear proposal is null). Submission `id` is the lowest existing suggestion-row ID and is the backend action anchor. `groupId` is the stored GUID, null for legacy single-field rows. IDs disappear when processed and are not durable audit identifiers. Approval resolves the anchor to its rope, checks the expected version and applies the entire group in the existing transaction. Never accept a client-supplied diff as the moderation candidate.

Failures use `application/problem+json` with `type`, `title`, `status`, stable `code`, safe `detail`, `traceId` and optional `errors` keyed by wire field names.

| Status | Codes / use |
| --- | --- |
| 400 | `invalid_request` for JSON/shape/query/version errors; `validation_failed` for backend field rules. |
| 403 | `forbidden` for missing/incorrect moderator credentials; no password echo. |
| 404 | `not_found` for unavailable records, including hidden unverified single-record reads. |
| 409 | `stale_version`, `duplicate_name` (SQL uniqueness race), `pending_edit_limit` (50 submissions already await review for this rope), or `submission_target_mismatch`. Pre-save duplicate-name validation uses 400 `validation_failed`. |
| 413 | `body_too_large`; body exceeds 65,536 bytes, including chunked requests. |
| 415 | `unsupported_media_type`; use UTF-8 `application/json`. |
| 422 | `read_limit_exceeded`; narrow selection, no partial result. |
| 429 | `rate_limit_exceeded`; respect the positive Retry-After seconds header. |
| 500 | `internal_error` with a generic detail; no SQL/configuration/stack details. |

`V1ErrorMapper` projects typed missing/mismatched submission outcomes and safe JSON/validation details. Body binding rejects unknown/duplicate properties, wrong case, integer category codes, quoted numbers, missing required fields and invalid nulls. Only the documented `includeUnverified` query is accepted on single-record/options reads; other operations reject query parameters. Request cancellation propagates through async reads and aborts are not converted to 500. Rope writes and uniqueness validation now use async SQL I/O with request cancellation, including transaction commits. Clients must refresh after an interrupted write because it may already have committed. See [async evidence](../../reviews/ASYNC_WRITES.md).

## Rate limits

Default per-peer budgets share a 60-second fixed window: 120 reads, 10 public submissions and 10 moderator requests, with separate policy counters across their related routes. Failed/invalid requests consume the relevant budget. OpenAPI and unknown API paths use the read budget. A separate process-wide cap permits 64 concurrent API requests. There are no queues.

Configure `Api:RateLimits` (`WindowSeconds`, `ReadPermits`, `SubmissionPermits`, `ModerationPermits`, `ConcurrentRequests`), or environment names such as `Api__RateLimits__ReadPermits`. Positive bounded settings are required; restart to apply changes. Client partitions use the normalized connection peer; untrusted forwarding headers cannot reset a budget. Trusted proxy/client-address behavior must be verified before deployment. Counters are per process/in memory, and these defaults are not production load measurements. Blazor service calls are outside the API limiter. See [rate-limit evidence/configuration](../../reviews/API_RATE_LIMITING.md).

429 problems include `Retry-After`. The generated client exposes `ApiError.retryAfterSeconds` and performs no automatic replay; Angular should display retry guidance. Concurrency rejection suggests one second; actual availability may take longer.

## Integration gates and compatibility

The HTTP gates are implemented and tested: strict bounded bodies, safe problems, public visibility, backend operation-specific authorization, protected moderator reads, server-side brand/anchor resolution, explicit submission outcomes and grouped/versioned writes. Moderator request bodies/credentials are not logged; unexpected errors log only exception type and trace ID. HTTPS remains the production transport; plain HTTP is used only by the local development/test hosts.

The [OpenAPI snapshot](openapi.json), [TypeScript types](client/types.ts) and [fetch client](client/client.ts) are generated from the live local schema. Regenerate after contract/endpoint changes:

```powershell
python api/v1/generate_client.py --url http://localhost:5169/api/v1/openapi.json
python api/v1/generate_client.py --url http://localhost:5169/api/v1/openapi.json --check
pnpm --dir api/v1/client install --frozen-lockfile --ignore-scripts
pnpm --dir api/v1/client check
$env:ROPEPARISON_HTTP_URL = 'http://localhost:5169'
pnpm --dir api/v1/client test
Remove-Item Env:ROPEPARISON_HTTP_URL
```

Python 3, Node 22 or later, and pnpm 11.25.0 are the generation/test tools; TypeScript 5.9.3 is locked in the client package. Omit `--url` for offline generation/check against the snapshot. C# HTTP tests compare the live in-process Kestrel schema with the copied snapshot; CI also checks deterministic TypeScript generation, compilation and mock transport tests. Five Node cases use mock transport, including 429/retry guidance; the sixth live Node case is explicitly skipped unless its local URL is supplied. It performs reads only; successful writes are tested through real HTTP against disposable SQL databases. Client methods accept `AbortSignal`, project structured failures to `ApiError`, do not retry writes and do not retain credentials. They provide compile-time shapes, not runtime response validation.

Next: build an Angular read-only rope-list pilot alongside Blazor using the generated client. Start with publication defaults, selection semantics, paging/sorting and visible request/error/loading behavior before expanding into editing or moderation.

Compatible optional response additions can stay in v1. Renaming/removing fields, changing units/null/full-replacement semantics, changing existing category codes or request requirements needs a new version once published. These local contracts may still be refined before the coordinated major release. Angular follows endpoint and generated-client verification; shared-password sign-in replacement remains separate deferred work.
