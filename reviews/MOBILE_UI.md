# Mobile-first UI, first version

30 December 2026. The owner asked for a mobile-first Angular UI that can use the existing Azure app, and then for it to be the default site. This replaces the earlier decision to defer Angular. The Blazor site stays as the alternative, called the classic site.

## Addresses

- Angular has `/`, `/rope/1035`, `/compare` and `/chart`. The list is in `RopeParison/Api/MobileUi.cs` and must match `app.routes.ts`.
- Blazor has every other page address, unchanged. Its table is at `/ropes`, which was already its main link.
- The Blazor table was also the home page, so older shared comparisons can start with `/?v=1`. Those redirect to `/ropes` with their settings.
- The new site links to the classic site in its header, and the classic site's menu links back.

## What it does

- **Ropes** (`/`): search, category buttons, filters for diameter, weight and brand, and sorting by any measurement.
- **Rope** (`/rope/1035`): every recorded measurement. Tests that don't apply are left out.
- **Compare** (`/compare?ropes=1192,1193`): up to four ropes side by side, with their names always in view. The address can be shared, and the choice is remembered in the browser.
- **Chart** (`/chart`): any measurement against any other. Tap a point to see its ropes. The values are also available as a table.

It only reads data. Adding and editing link to the existing Blazor pages. Unverified ropes are never shown.

## Decisions

- **Hosting:** the build is static files in `wwwroot/app`, so it deploys inside the existing app. It needs no Azure resource, setting, database change or cross-origin rule.
- **One request:** the app loads all published ropes once through `POST /api/v1/ropes/series`, then searches and filters in memory. That is 141 KB of JSON for 162 ropes, or 36 KB compressed. The API refuses more than 5,000 ropes, so revisit this long before then.
- **Compression:** only `/app` and the rope series response are compressed. They hold public data and no secrets.
- **Caching:** scripts and styles have hashed names and are cached for a year. The page itself is always checked, so a release shows up on the next visit.
- **Angular 21**, not 22. Angular 22 needs Node 24.15 and this computer has 24.13.1.
- **Chart colour:** one colour for all ropes and a second for ropes being compared. Five category colours can't be told apart reliably on a scatter chart, so category is a filter instead.
- **Units:** density is shown in g/cm³. Sheath slippage has no unit because the source data disagrees about it.
- **Client:** browsers reject `fetch` when it is called as another object's method, which the generated client does by default. The app passes a small wrapper instead.

## Checks

- 14 Angular unit tests and 13 new .NET hosting tests. All 353 .NET tests passed with SQL enabled.
- `RopeParison.Tests/mobile.cjs` passed in Edge at 390 × 844, 320 × 640 dark and 1280 × 800. It checks every screen, sideways scrolling, 44-pixel touch targets, browser errors, and moving between the two sites.
- The existing Blazor browser suite, `comparisons.cjs`, passed on the same build.

It has not been tried on a physical phone, in Safari, or on Azure. The changed GitHub workflow has not run.

## Open points

- Adding and editing ropes, line and bubble charts, and unverified ropes are only on the Blazor site.
