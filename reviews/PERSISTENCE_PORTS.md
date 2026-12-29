# Application persistence ports

Completed locally on 13 October 2026 on `major-update`.

## Dependency boundary

`IRopeDataService` and `IBrandDataService` now live in `RopeParison.Protocol/Persistence`. Logic and Data both reference Protocol; Logic no longer references Data or imports its entities/services. The host continues to register Data implementations against the shared interfaces, and the recording test double implements the same rope contract.

The existing Protocol assembly already owns the DTOs, read queries, limits and persistence errors used at this boundary. A separate contracts assembly would add another project without improving this stage's dependency direction. These are internal application persistence contracts, not finalized versioned HTTP contracts. Logic retains its Security reference because PasswordService still consumes the security implementation contract; authentication redesign remains deferred.

The brand port exposes only DTO-based reads/writes and uniqueness checking. Entity-to-DTO mapping and entity updates are held by an internal static `BrandMapping` in Data. Rope and suggestion mapping use it directly; their constructors no longer need a brand persistence service solely for mapping. Calculated-parameter and suggestion interfaces that expose entities stay in Data. EF contexts, models, migrations and queries stay in Data.

## Preserved behavior and verification

No query, transaction, concurrency, password or calculation algorithm changed. Rope signatures retain cancellation tokens, paging/choice/selector operations, expected versions, grouped writes and the approval preparation callback. Data still invokes preparation inside the approval transaction and owns atomic persistence and bounded reads.

- Release application build passed with zero errors and 91 warnings, using `-p:BaseOutputPath=bin/stage-validation/` because the running local app locks its normal output. The running app was left in place; it still uses the previous binary.
- All **168 cases passed, zero failures/skips**, including 37 SQLExpress cases, using the updated test constructors. Existing tests cover real brand/suggestion mapping, grouped transactions and rollback, uniqueness, concurrency, authorization, cancellation and paged reads. No additional behavior was introduced that required new cases.
- The first sandboxed SQL attempt failed under the sandbox login; the successful suite ran with the user's Windows login and isolated `RopeParison_Tests_<GUID>` databases.
- Source inspection confirms Logic has no Data or EF imports/project references; Git whitespace checks passed.

No migration, data repair, push, deployment or infrastructure change was performed.

## Next stage

Move column visibility and formatting ownership into the client, separating durable measurement metadata from display settings. Then split operation-specific forms and clean up remaining UI callbacks before versioned HTTP contracts and the Angular pilot.
