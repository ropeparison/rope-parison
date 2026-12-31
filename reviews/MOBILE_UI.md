# Mobile-first UI, first version

30 December 2026. The owner asked for a mobile-first Angular UI that can use the existing Azure app, and then for it to be the default site. This replaces the earlier decision to defer Angular. The Blazor site stays as the alternative, called the classic site.

## Addresses

- Angular has `/`, `/rope/1035`, `/rope/1035/edit`, `/add`, `/compare` and `/chart`. The list is in `RopeParison/Api/MobileUi.cs` and must match `app.routes.ts`.
- Blazor has every other page address, unchanged. Its table is at `/ropes`, which was already its main link.
- The Blazor table was also the home page, so older shared comparisons can start with `/?v=1`. Those redirect to `/ropes` with their settings.
- The new site links to the classic site in its header, and the classic site's menu links back.

## What it does

- **Ropes** (`/`): search, category buttons, filters for brand and any measurement, and sorting by any measurement.
- **Rope** (`/rope/1035`): every recorded measurement. Tests that don't apply are left out.
- **Compare** (`/compare?ropes=1192,1193`): up to four picked ropes side by side, with their names always in view. The address can be shared, and the picks are remembered in the browser.
- **Chart** (`/chart`): any measurement against any other. Tap a point to see its ropes. The values are also available as a table.

- **Add a rope** (`/add`) and **suggest an edit** (`/rope/1035/edit`): see below.

Unverified ropes are never shown.

## Adding and editing

Added on 30 December 2026, after the first version. Both forms send to the existing public API, so the server's rules are unchanged: a moderator checks everything, a rope can have 50 edits waiting, and an unchanged edit says "Nothing has changed" and saves nothing.

- The form asks only for the tests that apply to the chosen category. It gets those rules from `GET /api/v1/metadata` instead of copying them.
- An edit loads the rope again when the form opens. If the rope changes before the edit is sent, the form says so and offers the latest values.
- Mistakes are shown beside each field, and the first one gets focus. What was typed is kept after any refusal or lost connection.
- The edit form lists edits already waiting for the rope, so people don't send the same correction twice. They come from `GET /api/v1/ropes/{id}/submissions`, which needs no password because the classic edit page already shows them to everyone. Numbers appear as they were sent, because rounding could hide a small correction.
- Moderation stays on the classic site.

## Filtering by any measurement

Added on 30 December 2026, after feedback that the chart's filters only covered diameter and weight.

- The list and chart share one set of filters. The list offers diameter and weight first. The chart offers its two chosen axes first. "Filter by another measurement" adds any other, so the panel stays short on a phone.
- **Tests stay separate.** Impact force, drops and elongation have one range for each test weight and number of strands, because their results can't be compared.
- **Ropes without the figure are hidden** once a range is set, because they can't be shown to meet it. The panel says how many ropes have the figure.
- A range still applies after the chart's axes change. The count on the Filters button shows it, and the panel lists it.
- Calculated values match as they are shown, so 0.884 mm matches limits of 0.88. Empty boxes show the lowest and highest recorded values, and the arrows step from those instead of from zero. Each measurement has its own step, such as 0.1 mm for diameter and 1 g/m for weight.
- A limit that has been set is bold in a blue box. Suggested numbers are paler, after feedback that the two looked alike.
- List cards also show each measurement that has a range.
- Correcting a decimal used to move the cursor, so changing 9.5 to 9.7 could give 79. The boxes are no longer rewritten during typing.

## Shareable links

Added on 30 December 2026. Before this, only comparisons and rope pages could be shared.

- The list and chart addresses follow the search, category, brand, ranges, order and axes. For example, `/?category=single&diameter=9-9.5&sort=weight-desc` or `/chart?category=half&y=impact-80`. Settings left at their defaults are omitted.
- A range is `from-to`, and either end can be empty: `diameter=-9.5` means up to 9.5 mm.
- The names match the classic site's links and are listed in `link.ts`. Saved links depend on them, so add names but don't change them. The new site's links have no `v`, because `/?v=1` goes to the classic site.
- Anything unrecognised in a link is ignored. Unlike the classic site, there is no notice.
- **Share** in the header opens the share menu on phones and tablets, and copies the address on computers. It works on every page.
- Changes replace the current address instead of adding to the browser's history, so Back leaves the page rather than undoing one filter at a time. The address is written at most about three times a second, because Safari refuses more than 100 changes in 30 seconds. It waits while another page is opening, because writing then would cancel it.
- An address with settings replaces the visitor's own. An address without any keeps them, so "All ropes" returns to the filtered list.
- A list link doesn't include the picked ropes. A comparison link always does, and a chart link does while "Only my picks" is on.

## Table for wide screens

Added on 30 December 2026, because the classic table was the main reason to go back to the classic site on a computer.

- Every screen starts with cards. From 900 pixels wide, buttons switch to a table with one row for each rope, and the browser remembers the choice.
- On narrower screens, a small link at the bottom of the list shows the table, and a button above the table returns to cards. That choice is remembered separately, so choosing the table on a wide window doesn't change a narrow one.
- **Columns:** at first, every recorded figure that ropes in the chosen categories have. For single ropes that is 11 columns, which fit in 1280 pixels. "Columns" changes them and adds the calculated figures. A column used to sort or filter always shows.
- **Order:** choosing a heading sorts by it, choosing it again reverses, and a third time returns to the usual order by name. Unknown values stay last. The classic table can sort by several columns, but this one can't.
- **Links** carry chosen columns, such as `columns=brand,weight`. The names match the classic site's.
- **Scrolling:** the table scrolls inside its own box, so the headings and rope names stay in view. Back returns to the same place.
- The tick boxes pick ropes. See [picking ropes](#picking-ropes).
- Each column uses the same number of decimals throughout, so 9 mm is shown as 9.0.

## Rope end marks

Added on 30 December 2026. The site shows the marks printed on certified ropes: a circled 1 for single, a circled ½ for half and two linked rings in a circle for twin. A half and twin rope shows two marks and a triple rope shows all three.

- **Where:** list cards, the rope page, the comparison, the chart legend and the category buttons. Below 700 pixels the buttons show only the marks, so all five fit in one row. Their names stay for screen readers, and every card shows the name beside its marks.
- **Colour:** they match the chart, so half and twin is magenta and gold like its split dot, and all three triple marks are green like its triangle. In buttons they follow the text colour. The chart itself is unchanged. On list cards they replace the small chart mark.
- **Source:** the designs follow [Edelrid's summary of EN 892](https://avs.edelrid.com/images/attribut/EN_892.pdf), which lists them as required markings. The full standard is sold, so it was not checked. The shapes in `rope-symbols.ts` were drawn for this site.
- **Permission:** [UIAA 101](https://www.theuiaa.org/documents/safety-standards/UIAA_101-DynamicRopes-2025.pdf) reserves the UIAA name mark and mountain logo for approved equipment. It sets no rule for these three marks. Don't add the UIAA logo or the CE mark.

## Decisions

- **Hosting:** the build is static files in `wwwroot/app`, so it deploys inside the existing app. It needs no Azure resource, setting, database change or cross-origin rule.
- **One request:** the app loads all published ropes once through `POST /api/v1/ropes/series`, then searches and filters in memory. That is 141 KB of JSON for 162 ropes, or 36 KB compressed. The API refuses more than 5,000 ropes, so revisit this long before then.
- **Compression:** only `/app` and the rope series response are compressed. They hold public data and no secrets.
- **Caching:** scripts and styles have hashed names and are cached for a year. The page itself is always checked, so a release shows up on the next visit.
- **Angular 21**, not 22. Angular 22 needs Node 24.15 and this computer has 24.13.1.
- **Chart colour:** single is blue, half magenta and twin gold. A rope certified as both half and twin is a dot split between those two colours. Triple covers all three uses, so it is a green triangle, which stands out by shape as well as colour. A triangle split into three colours was tried, but it broke into slivers where ropes overlap on a phone. Every pair passed a colour-blindness and contrast check in the light and dark themes. The classic scatter and bubble charts use the same colours and marks, from one shared file, `RopeParison/wwwroot/css/category-colours.css`. Bubbles are always round, so triple is a green circle on the bubble chart. Picked ropes have a dark outline instead of a colour. Rarer categories are drawn on top. Ropes with exactly the same values share one dot, and choosing it lists each rope with its category.
- **Units:** density is shown in g/cm³. Sheath slippage has no unit because the source data disagrees about it.
- **Client:** browsers reject `fetch` when it is called as another object's method, which the generated client does by default. The app passes a small wrapper instead.

## Checks

- 14 Angular unit tests and 13 new .NET hosting tests. All 353 .NET tests passed with SQL enabled.
- `RopeParison.Tests/mobile.cjs` passed in Edge at 390 × 844, 320 × 640 dark and 1280 × 800. It checks every screen, sideways scrolling, 44-pixel touch targets, browser errors, and moving between the two sites.
- The existing Blazor browser suite, `comparisons.cjs`, passed on the same build.

These are the checks from the first version. It has been live since 30 December 2026.

The forms add four Angular tests (18 in total) and four hosting cases. `mobile.cjs` now also opens both forms at each size, sends an unchanged edit and checks the category rules. A separate Edge check sent a real edit and a new rope to [a throwaway database](ROPE_HISTORY.md), and confirmed that a duplicate name is refused with the form kept.

The measurement ranges add four Angular tests (22 in total). `mobile.cjs` also adds, empties and clears ranges on the list and chart, uses the arrows by keyboard and mouse, and corrects a decimal key by key. It passed at all three sizes. The test server had no Syncfusion key, so that run used a temporary copy of the script that removed the licence banner covering the classic site's menu. No C# code changed, so the .NET tests were not run again.

The rope end marks add one Angular test (23 in total). `mobile.cjs` also checks the marks for each category, that the buttons keep their names, and that they fit without scrolling. It passed at all three sizes. 
With the filters, chart colours, classic chart changes and rope end marks combined, all 366 .NET tests passed with SQL enabled, along with the 23 Angular tests, `mobile.cjs` at all three sizes and `comparisons.cjs`. `mobile.cjs` now also checks that the marks use the chart's colours.

Shareable links add five Angular tests (28 in total). `mobile.cjs` also shares a list and a chart at each size, opens each link as a new visitor, and checks that the same ropes appear in the same order. The share menu and clipboard are replaced with stand-ins there. It passed at all three sizes. No C# code changed, so the .NET tests were not run again.

The table adds four Angular tests, and the rope opening fix adds one (33 in total). `mobile.cjs` now also sorts the table, chooses columns, scrolls, uses Back, ticks ropes and shares a link at 1280 × 800, and checks that phones keep the cards. It passed three times in a row at all three sizes. A separate Edge check with slowed page code opened a rope straight after a search: 0 of 6 times before the fix and 6 of 6 after. No C# code changed, so the .NET tests were not run again.

The waiting edits add two Angular tests (35 in total) and one SQL test. All 367 .NET tests passed with SQL enabled. `mobile.cjs` also opens the edit form for rope 1060, which has an edit waiting in the imported dataset, and passed at all three sizes.

The picks add one Angular test (36 in total). `mobile.cjs` also picks a fifth rope, brings it into the comparison, charts only the picks and reloads that chart, and ticks six ropes in the table. It passed at all three sizes. This part changes no C# code.

After Holly's first look, "Only my picks" moved onto the same line as the rope count, a third choice of a table heading removes the order, and the table and cards leave the same gap under the layout buttons. `mobile.cjs` checks all three and passed at all three sizes, along with the 36 Angular tests.

The table link for small screens came next. `mobile.cjs` uses it at both phone sizes, checks that the names leave room for the figures, and reloads to check that the choice is remembered.

Cards then became the starting view on wide screens too, at Holly's request. The same checks passed again.

## Picking ropes

Added on 30 December 2026. Before this, only the four ropes being compared could be chosen, and the chart could only outline them.

- One set of picks, up to 100, feeds the comparison and the chart. Pick from the cards, the table, a rope's page or a point on the chart. Existing comparisons became picks.
- **Compare** shows the first four picks. The rest are listed above the table, and **Show** moves one to the front. **Clear picks** starts again.
- **Only my picks** on the chart plots just those ropes and fits the axes to them. The filters still apply, and the chart says how many picks they hide.
- While that is on, the address carries the picks, such as `/chart?ropes=1192,1193`. Opening a chart or comparison link that carries picks replaces the visitor's own.
- The limit of 100 keeps those links short.

## Open points

- Moderation, line and bubble charts, and unverified ropes are only on the Blazor site.
