# Synchronous paths and rate-limit coverage - 29 December 2026

## Synchronous database methods removed

Only tests called the synchronous rope commands. The synchronous brand writes and single edit-suggestion helpers had no callers at all. Both sets are gone from the persistence ports, services and data layer. The rope validator now has only its asynchronous uniqueness rule, so callers must use `ValidateAsync`.

Tests that used the synchronous copies now exercise the commands that HTTP and Blazor run, with the same assertions. A new test checks that the rope and brand interfaces expose only asynchronous, cancellable operations.

Left in place:

- `PasswordSecurityService` has synchronous database lookups but is not registered. The app reads passwords from configuration. It belongs with the sign-in work.
- `GetRopes_AllAsync`, `GetRopes_VerifiedAsync` and the two suggestion-inclusive lists have no application callers. They are asynchronous and bounded.

Verification: isolated Release build with zero warnings and errors. **327 tests pass with SQL enabled**, none skipped (256 unit, 71 SQL). In Edge, the comparison suite, pending-edit checks and duplicate-name check on the Add form pass.

## Rate limits behind Azure's proxy

Limits are counted per connection address. Production is a [Linux App Service](../infra/main.tf), where a proxy makes the connection. ASP.NET Core [does not read forwarded addresses there by default](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0), and neither the code nor the Terraform configuration enables it. Live visitors therefore probably share budgets: 120 reads, 10 submissions and 10 moderation requests per minute between them. The live address was not checked.

A local comparison used a two-read budget and `X-Forwarded-For` to represent visitors A, B and C:

| Setting | A, A, A, then B | C three times, each with a different spoofed prefix |
| --- | --- | --- |
| Current | 200, 200, 429, **429** | 429, 429, 429 |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` | 200, 200, 429, **200** | 200, 200, 429 |

With the setting on, each visitor has a separate budget. Only the last address in the header counts, so a client cannot gain budget by adding earlier entries.

The setting accepts the header from any direct peer, so it relies on App Service being the only route to the app. Microsoft describes that as a tradeoff and suggests trusting the exact proxy address where possible. App Service has no fixed proxy address.

### Fix, ready for the next release

`AppServiceClientAddress` now does this in the app, so no Azure setting changes. It runs only where App Service sets `WEBSITE_SITE_NAME`. Elsewhere the header is still ignored. It reads only the visitor address, not the forwarded scheme or host, and only the last entry. If `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is ever set, the app leaves the work to that switch, because reading a second entry would trust one supplied by the caller.

It accepts the header from any direct peer, with the tradeoff described above. Revisit this if another proxy, such as a CDN, is placed in front of App Service. Visitors would then share the CDN's addresses.

Nine new test cases cover address and port parsing, spoofed entries, missing and invalid headers, the platform switch and separate visitor budgets. The running app gave the results in the second row of the table with `WEBSITE_SITE_NAME` set.

After deployment, confirm it on the live site: use up the read limit from one connection, then check that a second connection, such as a phone on mobile data, still gets a response. This has not been done, because the fix is not live.

## HTTP-only coverage

Blazor pages call services directly, so edit submissions, password attempts and large reads through the site are not rate limited. Forwarded addresses would not change this. Limits belong with individual sign-in, or in a shared service-level limiter if abuse appears first.
