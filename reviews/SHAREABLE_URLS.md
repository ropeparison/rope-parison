# Shareable comparisons

Completed locally on 15 October 2026, branch `codex/shareable-urls`. The user chose this stage instead of starting Angular and approved keeping URLs updated as controls change, plus Copy link.

## Behaviour

- `/`, `/ropes`, `/scatter`, `/line` and `/bubble` use a common comparison shell. The path identifies the view; versioned query parameters restore its settings.
- Rope state includes filter/explicit-selection mode, selected IDs, category/brand selections, diameter/weight/sheath ranges and Include Unverified. Explicitly empty IDs still mean no ropes. Available IDs are reconciled against the publication-aware selector; missing/deleted/unavailable selections show a notice while retaining available ropes.
- Scatter/bubble restore X/Y, bubble size and data labels. Line restores all four numeric attribute slots, including empty slots. Blank slots do not create empty series.
- Table links restore sidebar column groups, explicit visible fields from the column chooser, multi-column sort, supported Excel column predicates and advanced-options visibility. Multiple values within a column retain their OR grouping; separate columns combine with AND. Table pages, widths, column order, scroll position and responsive sidebar position are not persisted; a restored selection starts at page one.
- User changes push browser history entries without a full reload. Back/Forward restore the complete view through a fresh child-component instance, rather than retaining stale picker/grid state. Initial data/control loading does not manufacture history entries.
- Copy link first canonicalizes the current state and writes that URL to the clipboard. Success is announced with a status message. If clipboard access fails, a labelled read-only link field provides manual copy. Oversized/unsupported state displays a warning and does not claim to copy an older URL.
- Links always query current data. They are not saved records or historical snapshots. No new SQL, API endpoint, authentication capability or URL-shortening service is introduced.

## Format and input handling

Public v1 links use stable names. The original local v1 links containing a JSON filter remain readable. Copying converts them to the new format.

    /ropes?v=1&ropes=1192,1193
    /scatter?v=1&category=single,half&diameter=9-10&x=diameter&y=weight
    /bubble?v=1&x=diameter&y=weight&size=sheath
    /line?v=1&lines=diameter,weight,,
    /ropes?v=1&columns=name,brand,weight&sort=weight-desc

Omitted filter settings mean Single, 6.5–11.5 mm, 30–90 g/m and no sheath restriction. Use ropes=none or category=none for an explicitly empty selection. Direct rope selection excludes range, brand and category parameters. The unverified=1 flag works in both modes. Brand IDs use brand=12,15. Labels default on and advanced options default off. The toggle list identifies sidebar groups changed from defaults. Only complex table predicates (where) need escaped JSON. ComparisonFields maps public names to chart and grid fields.

Axis/column/sort fields are allowlisted against existing metadata. Ranges must be finite, ordered pairs within the existing controls' bounds. Input is bounded to 6,000 query characters, JSON depth eight, 500 selected rope/brand IDs, 32 column predicates and 24 sorts. Unsupported versions, malformed JSON, duplicate query keys, unknown fields, invalid IDs/ranges and invalid numeric predicate values fall back to defaults with a visible notice. Values are rendered as text, never executable markup. Credentials are never part of view state.

`ComparisonUrl` and `ComparisonView` define the URL contract independently of Syncfusion. A comparison-scoped session coordinates child controls and the shell. The table adaptor applies the same persisted predicates in SQL, including its first read. Grid filter models are restored only after actual column UIDs exist; the vendor exposes these component classes as configuration objects. Narrow BL0005 suppressions document those supported model assignments. Filtering and ClearFiltering are separate grid events and both update the URL/SQL snapshot.

## Initial verification (15 October)

- **284 C# cases passed, zero failed/skipped**, including 50 isolated SQL cases and 20 new URL/grouping cases. Tests cover round trips, omitted versus empty selection, independent history entries, malformed/oversized input, field/type/range validation and OR-within-column grouping.
- Release application build passed with zero errors; only existing application warnings remain. No database migration or production configuration change was needed.
- Local browser checks: live filter changes update the URL; Back restores chart labels and prior table predicates; fresh bubble links restore selected ropes/axes/size/labels and warn about a missing ID; fresh table links restore visible columns and descending sort; explicit empty selection shows no rows; unsupported version shows a warning/defaults.
- Column-filter checks: Contains Core restores the one expected rope; clearing restores both and removes the predicate from the URL; Back restores the one-row view. Two equality predicates with OR restore both names; changing Excel checkboxes narrows to one, updates the URL and survives reload. Filter choices retain previously excluded values; hiding Brand through the column chooser updates both the table and URL.
- Copy link was verified against the clipboard in the current browser tab, including a fresh line comparison. Line chart visually renders the restored Diameter/Weight series and two empty picker slots. Background-tab clipboard observations are not used as proof of the current system clipboard.

Local checks use explicit RopeParison_Local SQLExpress overrides. Verify the listener and exact process before restarting.

## Refinement 1 - correctness

Missing versions, invalid field/operator combinations, fractional or overflowing integer values and ambiguous mixed connectors within one column are rejected. Distinct columns still combine with AND. A new interaction retires old copy results, manual links and warnings. Sorting or filtering alone leaves column visibility implicit. Release build and 27 focused tests passed.

## Refinement 2 - public parameters

Release build and 45 focused tests passed. These cover every public field, original local links, invalid parameters and canonical read/write examples.

## Refinement 3 - comparison navigation

The view links carry the sidebar selection. Each view remembers its own display settings during comparison navigation. Column predicates only affect the table, as indicated above a filtered grid. Opening a fresh link restores only its destination. Reset comparison clears remembered settings and restores the current page defaults. Browser history remains available. Release build and 46 focused tests passed. An initial local Edge check carried both selected rows to Scatter.

## Refinement 4 - verification and release preparation

Rapid graph switching exposed delayed Syncfusion sidebar callbacks after disposal. The comparison shell now keeps one sidebar and one responsive breakpoint listener mounted. Each child supplies its controls through a Blazor section. The obsolete sidebar service was removed. Rope and brand pickers now show selected names in a scrollable area to avoid asynchronous overflow-count callbacks after switching views.

The [local Playwright suite](../RopeParison.Tests/comparisons.cjs) passed in headless Edge. It exercises navigation through all four views, chart label retention, Back/Forward, sorting, real and blocked clipboard access, reopening a copied URL in an isolated context, reset, clearing and restoring a grid filter, invalid and oversized links, empty selections, unavailable and unpublished IDs, and mobile navigation and sidebar controls. See [test setup](../RopeParison.Tests/README.md). The narrow viewport check does not establish compatibility with every mobile device.

All 310 C# cases passed with no skips, including 50 isolated SQL cases and 46 comparison cases. The final isolated Release build reported 55 warnings and zero errors. Local publish succeeded. The publish guard removed connection and password defaults from both output configuration files, verified by rereading those files. The build output stays local and ignored. Keep all compiled artifacts private.

### Before a separately authorized application release

1. Confirm the intended commit, previous .NET 10 application rollback package, existing hosting overrides and deployment authorization. See the [production record](../deployment/PRODUCTION_RELEASE_20261014.md). The old .NET 7 backup is not a tested rollback for this release.
2. Produce a fresh Release publish from that commit, sanitize with deployment/Protect-PublishedConfiguration.ps1, verify configuration and record the package hash. The subsequent measurement change requires [migration 13 before app deployment](../deployment/COMPUTED_MEASUREMENTS.md).
3. After deployment verify a public table, a shared chart, copied link in a new tab, Reset, Back and a malformed link on the live origin. Use current public IDs and read-only checks. Record results. If checks fail, restore the previous .NET 10 application package and verify again.

No cloud changes, push, merge or deployment were performed.

## Single comparison header

The layout provides one header. Comparison pages supply the view links and actions through Blazor sections. The active view is underlined on desktop. At 700 CSS pixels and below the active view becomes a picker, with Options and Reset in Menu. Copy link stays visible. Menu also holds the contribution, moderation, About and GitHub links. The site name returns to the default table. Native popovers support dismissal with Escape and outside clicks. The previous duplicate menu state has been removed.

Header verification passed the Release build (25 warnings), 46 focused C# tests and two consecutive standalone Edge runs, including mobile Menu, About and return to the table. One earlier run timed out waiting for the grid during concurrent screenshot capture. Header height measured 58 pixels at 1240, 390 and 320 pixels wide.

## Rope selection controls

A single 28px button beside Rope Selection shows the available action. Pick ropes (checklist) opens manual selection and Filters (funnel) returns to filtering. Switching within a view retains the previous manual selection. Links encode only the active mode. Release build and desktop and mobile Edge checks passed, including keyboard activation, selection retention and heading height in both modes.

## Comparison layout and regression checks

Table columns have explicit widths so measurement headings wrap at words. Wider tables scroll within the grid. Small screens offer Cards and Table beside the title. Cards wrap long labels. The view choice is local to the current grid. Advanced opens column filtering and the chooser. The sidebar spaces out controls and uses percentage points for the sheath slider to match the URL and database query. The Name and brand checkbox describes the two columns it controls.

The sidebar pushes a persistent content wrapper. Only its child changes on history or view navigation. A ResizeObserver on each chart requests a Syncfusion resize when the plotted width differs from its container. Plot labels show rope names, with diameter available in the tooltip.

The Release build passed with 25 warnings and zero errors. All 310 C# cases passed, including 50 isolated SQL tests. The generated client matched 30 schemas and 13 operations, TypeScript compiled and all six Node tests passed including local reads. Edge checked sharing, filters, history, chart width after opening and closing Options, selection retention, sheath URL values, mobile horizontal scrolling and card label wrapping. Desktop and phone viewport checks used local data. No live writes or deployment.

## Local cleanup after the December deployment

Removed the unused RopeGrid component and the /testAdd demo. The active Ropes grid and RopeGridAdaptor remain. The separate /ropeList page uses native details and summary for column visibility. Its dropdown was the last use of Bootstrap 4 JavaScript. The host no longer requests that script, jQuery or Popper. Bootstrap 5 CSS and Syncfusion assets remain. LibMan now requests only the Bootstrap stylesheets and their maps.

The non-incremental Release build reported zero warnings and errors. All 318 tests passed with SQL enabled. Edge verified comparisons, mobile navigation and forms. The comparison suite now also checks paging, keyboard access to column visibility, the absence of the legacy script tags and the missing demo route. No production changes.
