# API rate-limiting checkpoint - 13 October 2026

The existing host applies ASP.NET Core rate-limiting middleware after routing and before v1 handlers. The user authorized this after async writes; individual authentication remains deferred. No SQL migration or new identity mechanism was required.

## Limits and configuration

Defaults are fixed windows of 60 seconds per connection-peer address, shared across endpoints in each policy:

| Policy | Default permits per window | Operations |
| --- | ---: | --- |
| Read | 120 | Metadata/OpenAPI, brands, individual/options reads, page queries, complete series, unknown API routes |
| Submission | 10 | Public create and edit submissions combined |
| Moderation | 10 | Moderator queries, verify/delete, approve/reject combined, including failed credentials/invalid requests |

A separate process-wide concurrency cap permits 64 simultaneous API requests. All queues are zero: excess requests fail promptly instead of accumulating work. Requests rejected by the global concurrency cap do not execute the handler; permits release after completion or cancellation. Non-API routes, static assets and Blazor circuits are outside these limits.

Configure through the standard ASP.NET configuration section, for example:

```json
{
  "Api": {
    "RateLimits": {
      "WindowSeconds": 60,
      "ReadPermits": 120,
      "SubmissionPermits": 10,
      "ModerationPermits": 10,
      "ConcurrentRequests": 64
    }
  }
}
```

Environment overrides use names such as `Api__RateLimits__SubmissionPermits`. Values must be positive and bounded; invalid settings fail startup. Configuration is captured when registering the limiter and requires restart to change. Defaults are starting budgets, not measured production capacity.

Partitions use normalized `HttpContext.Connection.RemoteIpAddress`, with an unknown-peer fallback. The limiter does not read raw X-Forwarded-For/Forwarded headers or credentials. Before deployment behind Azure/proxies, verify the observed address and configure ASP.NET forwarded headers only for explicitly trusted proxies/networks. Otherwise proxy-shared addresses share budgets. This stage does not enable unrestricted forwarding trust or change hosting configuration.

## HTTP and client behavior

Rejections return 429 `application/problem+json`, code `rate_limit_exceeded`, safe detail/trace ID, `Cache-Control: no-store` and a positive integer `Retry-After`. Window limits use the limiter's retry metadata; concurrency rejections suggest one second, which is guidance rather than a guarantee of available capacity.

OpenAPI describes 429 and Retry-After plus each operation's policy name. The regenerated TypeScript client exposes `ApiError.retryAfterSeconds` and does not automatically retry reads or writes. The committed snapshot, types and client remain deterministic and verified against the live local schema.

## Verification

- Complete Release C# suite with SQL opted in: **264 cases passed, zero failures/skips** (214 unit / 50 SQL).
- Ten new cases cover invalid settings, normalized/trusted peer selection, separate/shared policy budgets, OpenAPI/read accounting, rejection before handler resolution, spoofed forwarding headers, non-API exclusion, concurrency saturation/cancellation recovery, and SQL-backed submission rejection without creating a second record. Existing HTTP hosts use high explicit budgets so boundary regressions are not accidentally replaced by throttling failures.
- Strict TypeScript compilation and **six Node cases pass**, including live local reads and a new 429 retry-guidance/no-replay case. Publication remains 162 published / 164 total ropes.
- Release application build passes with zero errors and 61 existing warnings in isolated output; no new API warnings. Live and offline generator drift checks pass.
- Live default-budget check sent eleven `{}` submission bodies: ten 400 invalid-request responses followed by 429 `rate_limit_exceeded` with Retry-After 60. No valid write body was sent. Successful write tests use disposable SQL databases only.
- Browser smoke check after final restart: Add Rope still awaits duplicate-name validation and reports `Name must be unique.` for Alpine 9.5. No rope was saved.

Local host: `http://localhost:5169`, Windows SQLExpress `RopeParison_Local`, recorded PID 40556 (revalidate before stopping). Documentation and changes are committed locally; no push, deployment, Azure modification or production SQL operation was performed. Hosted workflow execution remains unverified.

## Boundaries and next stage

Counters are in memory per application instance; restarting or scaling instances resets/splits budgets. These are API limits, not account lockout or a distributed abuse-control system. Direct Blazor service commands do not pass through API limits. Individual sign-in/authorization and protections for those flows remain future work, as agreed.

Async API/Blazor rope commands were committed in `9f9cbc6`; see [async evidence](ASYNC_WRITES.md). Next: Angular read-only rope-list pilot using the generated client, including visible 429/retry guidance without automatic command retries. Durable history, legacy child-read bounds, production load testing and coordinated runtime/schema release remain outstanding.
