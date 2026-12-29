# Async write checkpoint - 13 October 2026

HTTP v1 and the Blazor operation forms now await asynchronous rope commands from validation through persistence. No SQL migration or HTTP contract change was required.

The Protocol persistence port adds async add/update/submit/approve/reject/verify/delete and name-uniqueness operations. Data uses async context creation, queries, saves, transaction begin/commit/disposal and passes cancellation throughout. Approval still prepares the complete server-derived candidate inside its serializable transaction. Grouped submissions/rejections and version/uniqueness errors retain their prior semantics. Sync methods remained as compatibility paths until [their later removal](SYNC_PATHS_AND_RATE_LIMITS.md); runtime rope forms and API handlers use async methods. Brand/calculation maintenance helpers outside these flows are not converted.

Logic shares editable-change comparison between sync and async paths. The validator supports asynchronous uniqueness checks without changing field/category rules; async commands and form validators use that mode. Blazor forms explicitly await adapter validation on submit and guard duplicate validation/submission. The operation host cancels pending writes on disposal and suppresses notifications for disposed components.

Cancellation before commit rolls back transactional commands through async disposal. Cancellation after commit or during an uncertain network interruption cannot undo a completed write; clients must refresh before retry. No automatic command retries or idempotency keys were introduced.

Verification: **254 C# cases pass, zero failures/skips with SQL opted in** (205 unit / 49 SQL). Five new cases cover async authorization/validation/no-op/cancellation, a complete command lifecycle with a synchronous-SQL-reader guard, failure after SQL save, approval cancellation between save/commit with released locks, and grouped-submission cancellation without partial rows. Existing real HTTP cases now exercise async commands. Release application build passes with zero errors and 61 existing warnings in isolated output. Generated schema/client drift check passes unchanged.

Browser check on the final local build: Add Rope awaits duplicate-name validation for `Alpine 9.5` and displays `Name must be unique.` alongside missing required fields. No rope was saved. The app database remains unchanged; the current local PID is 10144 and must be revalidated before stopping it.

Next authorized stage: API rate limiting with separate read, public-submission and moderator budgets, structured 429/Retry-After responses and HTTP tests. Individual authentication remains deferred. No remote push, deployment, Azure change or production SQL operation was performed.
