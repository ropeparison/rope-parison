# HTTP v1 endpoint checkpoint - 13 October 2026

The reserved v1 routes now run in the existing ASP.NET Core host. The stage also generates an OpenAPI 3.1 snapshot and TypeScript types/fetch client from registered operation metadata and the JSON serializer contracts. No Angular code, production migration, deployment or remote publication was performed.

## Boundary and backend behavior

- `RopeParison/Api/V1Endpoints.cs` registers the thirteen read/submission/moderator operations. JSON bodies are bounded at 65,536 bytes even without Content-Length; strict case/shape/null/number/category/duplicate-property checks precede commands. Unsupported media returns 415; oversize returns 413. Only the documented publication query is accepted. API fallback returns structured 404 rather than Blazor HTML.
- Individual reads use the same SQL publication-filtered page path as selection reads; options default to verified. An explicit ID cannot bypass publication defaults. Unverified records require explicit opt-in.
- Handlers resolve existing brands and submission anchors server-side, map complete replacement values and call existing backend validation/calculation/authorization. Submission `changed` comes from the normalized backend comparison result. Protected reads/approval resolve data only after the approve-edit password check. Verify/delete retain their separate credential checks.
- Missing submission/target mismatch now have typed persistence outcomes projected without inspecting messages. Approval still builds the candidate and consumes all group rows in the existing serializable transaction; versions/SQL uniqueness remain enforced. Rejection consumes the complete group without changing the rope.
- The moderator persistence page uses async untracked parent paging/counts, child-count preflight and complete child reads under a serializable read transaction. More than 5,000 changes returns 422 before child materialization. The neutral limit lives in Protocol; Data does not depend on HTTP contract types.
- Request-aborted cancellation reaches async backend reads; aborted operations are not translated into 500. Writes remain synchronous, with cancellation checked before invocation. Interrupted writes require refresh before retry because commit may already have occurred.
- Problems use safe details/trace IDs. Endpoint logging excludes request bodies, credential objects and exception details; unexpected errors log only type and trace. No new sign-in/session mechanism was added. Production keeps HTTPS; local tests use loopback HTTP.

## Generated artifacts

`GET /api/v1/openapi.json` exports the registered operation metadata and .NET JSON schemas. Request schemas preserve strictness; response schemas advertise numeric output and emitted nullable fields. Paging/selection/version/sort constraints supplement serializer shape. `api/v1/generate_client.py` writes deterministic schema/types/client files and supports live/offline `--check`. The committed snapshot is copied into the C# test output and compared to a real HTTP schema response. Generated client methods support AbortSignal and structured ApiError, do not retain credentials or retry commands, and do not provide runtime response validation.

The client package pins TypeScript 5.9.3; pnpm lockfile preserves dependency integrity. CI additions perform offline generation drift, compilation and mock transport checks. The schema describes all thirteen operations; OpenAPI export itself is an auxiliary route. No Swagger UI is included. See [commands and semantics](../api/v1/README.md).

## Verification

- Full Release C# suite with SQL opted in: **249 passed, zero failures/skips** (204 unit / 45 SQL). Nine new cases are network-level Kestrel/HttpClient tests; successful HTTP writes run only in `RopeParison_Tests_<GUID>` databases which are removed afterward. All prior transaction/rollback tests also pass.
- Strict TypeScript compilation passes. **Five Node tests pass**, including the opt-in live local client case. Live read results: **162 published / 164 total ropes**; hidden records return 404 by default and are available through explicit unverified opt-in. The live case reads only.
- Release application build passes: zero errors, 64 existing warnings including dependency-project warnings; no warnings in API code. Earlier counts omitted warnings from unchanged dependency outputs.
- Live/offline generator drift checks pass against the final local host. Hosted GitHub execution is not claimed; workflow changes remain local.
- Browser smoke checks after reload of the final build: verified grid rows render; Edit Rope selector loads `Alpine 9.5` with current and proposed fields. No browser command was submitted. The tab observed expected connection errors during the deliberate host restart before reload; the subsequent form loaded normally.

The application database remains unchanged at this checkpoint. The local host uses `RopeParison_Local` / Windows SQLExpress authentication and runs at `http://localhost:5169`; recorded PID 32940 is informational and must be revalidated before stopping it. No production configuration/license/credential values were changed.

## Remaining work

Start a read-only Angular rope-list pilot alongside Blazor using the generated client. Individual authorization, durable moderation history, async writes, production load budgets, legacy suggestion-inclusive child limits, stored thickness repair/domain interpretation and coordinated .NET 10/runtime/schema release remain separate work. The shared-password boundary is not an account identity/audit solution. OpenAPI and TypeScript generation should be regenerated and checked whenever HTTP contracts change.
