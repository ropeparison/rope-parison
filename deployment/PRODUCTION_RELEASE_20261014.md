# Production release — 14 October 2026

The user explicitly approved the two migrations, runtime upgrade and application deployment. Application checkpoint `bae57b9` is now deployed on the existing RopeParison site using the operator Azure sign-in. No push, merge, workflow enablement or paid dev resources were required.

- Final preflight: ten older Data migrations, 164 ropes, no invalid or duplicate normalized names; SQL Online with a reported restore window starting 7 October.
- Stopped RopeParison and applied the reviewed checksum-locked script. Postflight confirms all twelve migrations, 164 ropes retained, no invalid/duplicate names, and RowVersion/NormalizedName/SubmissionId present. No thickness repair or unrelated tables changed.
- Applied the saved Terraform plan: **0 added, 1 changed, 0 destroyed**, only RopeParison dotnet_version 7.0 to 10.0. Live runtime guard passed against actual Azure DOTNETCORE|10.0. Existing F1/Basic tiers retained.
- SCM reports successful, complete, active deployment `29701148-48b0-4cfb-8d04-e4fef8722fd1`, completed `2026-10-14T07:46:01.0488538Z`. Started the site afterwards. Azure Running/availability Normal.
- Azure CLI continued waiting after SCM and live checks proved success. Stopped only its verified local tracking process; the wrapper consequently returned nonzero. This is not the deployment result: the authoritative SCM status and live application/API checks above passed. No retry upload or site stop occurred.
- OpenAPI HTTPS 200, version 3.1.0, thirteen paths. Public options and query report 162 published ropes; default query page has fifty items. Unknown API route returns 404.
- Browser smoke: rope table renders; visible Half filter changes 99 items to 109; scatter chart renders; empty Add Rope form displays required/numeric validation. No test data created. First browser request timed out during cold startup, then succeeded. Initial browser warning/error check was empty.

Artifact SHA-256: `33bd8b6d7e7d71eae8a69383f3beb92bcd62b395c9e0ac6b6d648aa53b83eb9d`.
SQL SHA-256: `5dba04c40b690d6bc5ba531788ed052aa5d53219e369a90bfef541e9cc980605`.
Terraform plan SHA-256: `b22398101bc909707a7a9ca81eb60a9cc21532e747083e14ddb3bb000ebea0e4`.


Prior production ZIP remains private/integrity checked; reverting it also requires .NET 7 and old-app schema compatibility remains untested. SQL restore was not needed/rehearsed. Any future database restore must coordinate SimpleBugTracker's writes because the database is shared. Its application and tables were unchanged.

Authenticated moderation, production load and trusted-proxy IP separation were not exercised. OIDC deployment remains untested; operator deployment succeeded. Individual authentication, durable history, stored thickness repair and Angular remain future work. Community License eligibility/open-source registration remain the owner's responsibility. All artifacts, executor, plans and tokens are excluded from committed documentation.
