# Client column visibility and formatting

Completed locally on 13 October 2026 on `major-update`.

## Ownership and behavior

`RopeParison/Display` owns mutable `ColumnVisibilitySettings`, immutable `RopeColumns`/`RopeColumn` snapshots, header labels, grid formats and chart tooltip formats. A new snapshot is created for each settings change; changing settings cannot mutate another view or the shared measurement metadata. Both the main table and reusable `RopeGrid` consume these client types.

Protocol retains read-only measurement metadata (logical paths, names, units, numeric types and axis dimensions). Metadata no longer carries `Visible`, `VisibleColCount`, `SetVisible` or a stored formatted `NameUnit`. The immutable catalog exposes the existing ordered picker list, including nested calculation fields. Attribute pickers and moderation labels read this catalog directly rather than going through `IRopeService`.

Logic no longer accepts column settings or supplies display metadata. The extraction removes the old visibility helper chain and its commented-out predecessors from `RopeService`. Column applicability uses the union of `CategoryRules.GetApplicableMeasurements` for the selected ratings. Group hiding overrides applicability; Single and Half retain their shared one-strand static elongation. An empty rating selection hides all category-dependent measurements while retaining enabled general/calculated groups. The visible count is derived from the snapshot rather than maintained by increments.

Existing defaults, header text and numerical precision are preserved. The checkbox labelled Rope Id still controls Name/Brand; the numeric ID and sheath-slippage columns remain hidden. Existing density formatting can round small g/mm³ values to zero, and the legacy two-strand drop-count metadata still labels its unit as percent. These pre-existing presentation defects are not changed by this structural stage. No formulas or stored measurements changed.

`RP_ColumnVisibility` returns an awaited Task and invokes its callback after the component binding updates, using `@bind-Selected:after` and `@bind-Checked:after`. This avoids depending on native onchange ordering. The initial callback is awaited by the component lifecycle.

The tests explicitly reference Data for SQL fixtures; they no longer rely on a removed transitive Logic-to-Data reference. Dependency restore was rerun to validate the updated project graph. Client display helpers are linked into tests using the existing approach for chart/read helpers.

## Verification

- Release application build: zero errors, 86 warnings on the final rebuild. Standard output was rebuilt after verifying and stopping the local listener; temporary isolated build output was used initially.
- **188 cases passed, zero failures and zero skips**, including 37 SQL integration cases. Twenty new display cases cover all eight rating selections, every group-hide toggle, immutable snapshot independence, the metadata serialization boundary, ordered/numeric picker choices, unit labels and existing grid/tooltip precision.
- Browser checks against the rebuilt app and `RopeParison_Local`: default Single columns; combined Single/Half; Half/Twin with shared elongation; hidden impact-force group; extra columns with rounded values and missing cells; empty rating selection; scatter picker contents, changing X to Diameter and rendered axis unit labels.
- The local app was restarted hidden on `http://localhost:5169` with both SQL connections explicitly overridden to local SQLExpress. It now runs this stage's Release binary. Process at verification: 33764; inspect the live listener before any future restart.
- Source inspection confirms no display settings/visibility/formatting in Logic or Protocol. Git whitespace checks passed.

No production SQL changes, schema migrations, data backfill, infrastructure changes, push or deployment occurred.

## Next stage

Split the large add/edit/submission/moderation form by operation and reusable measurement controls, then clean up remaining UI callbacks and toast timing. Preserve backend authorization, category normalization and grouped submission/approval transactions. Versioned HTTP contracts and an Angular pilot follow those prerequisites.
