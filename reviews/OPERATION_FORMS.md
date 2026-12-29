# Operation-specific rope forms and callbacks

Completed locally on 13 October 2026 on `major-update`.

## Structure and retained behavior

The former 1,451-line `RopeAdd.razor` is now a small add-route wrapper. Edit suggestion, verification, deletion and moderation have separate route wrappers that retain the existing URL patterns and positive operation-marker behavior. They pass an explicit `RopeOperation` to a shared loading/command host, avoiding persistent overlapping route flags.

`RopeParison/Forms` contains focused `AddRopeForm`, `SuggestRopeEditForm`, `VerifyRopeForm`, `DeleteRopeForm` and `ModerateRopeEdits` components. Identity and numeric measurement fields are reusable typed components. Field expressions point at the actual form model, so existing FluentValidation rules still produce field messages and validation summaries. Category changes trigger the parent form to refresh sibling measurement controls through an awaited binding callback. Shared `CategoryRules` determines the applicable measurements.

Current values are shown in a read-only details table. Edit suggestions have a separate proposed model and clearly labelled proposed fields; changing the proposal cannot mutate current values or rowversions. Pending submissions are displayed as grouped current/proposed tables, including legacy single-field suggestions. Moderator approval/rejection remains one action per complete group. The public edit view uses the same table without moderator actions. Obsolete per-field suggestion/separator components were removed.

`RopeOperationPage` retains cancellable/latest-result loading, selector modes, missing-record handling, explicit expected versions and service calls. The operation-specific EditForms retain validation, including the previous validation-before-verify/delete behavior. A selection is required before those forms appear. Add and public edit submissions remain password-free; moderator credentials still pass to the protected backend service operations. Shared-password authentication is retained, not redesigned.

The selector stays mounted and is disabled while data loads. Instance-specific dropdown IDs prevent stale popup-ID collisions when switching routes/records. Model keys recreate the operation form when a new model is loaded/reset. The password control uses labelled native input and an explicit show/hide button rather than asynchronous icon creation and dynamic CSS. Credentials reset on route changes. A busy guard disables controls and prevents repeated command callbacks while a write/refresh is in progress.

Toast calls pass a complete `ToastModel` directly to `SfToast.ShowAsync`. There is no timed delay or mutable toast-message/render race. Source inspection finds no remaining `async void` or `Task.Delay` in application C#/Razor files. Errors retain password, validation, integrity and generic-failure messages; backend validation/authorization/transactions remain authoritative.

No backend algorithms, persistence contracts, schemas, authentication policies or stored measurements changed. Existing measurement-label inconsistencies (including sheath-slippage units and the two-strand drop-count unit) remain; the details view uses the existing shared metadata. Unit/domain reconciliation is still separate from this structural extraction.

## Verification

- Final Release application build: zero errors, 58 warnings. No new warnings originate in the extracted form components. The app was rebuilt and restarted hidden at `http://localhost:5169` with both connection strings explicitly pointing to local SQLExpress / `RopeParison_Local`. Verification PID: 36528; inspect the live listener before restarting.
- **197 cases passed, zero failures/skips**, including 37 SQL cases. Nine new helper cases cover deep proposal independence (including rowversion, nested objects and suggestion groups), each category's details, missing values, current/proposed identity values and category changes that do not alter current details. Existing backend validation, grouped writes/approval/rejection, rollback, concurrency, authorization, calculation and read tests passed.
- Browser: blank-add validation summary and field messages; Triple measurement controls; numeric diameter/weight binding and cleared errors; selected rope initialization; changing a Single proposal to Twin with required-field validation while current details stay Single; unchanged edit submission resetting selection and showing the success toast; switching selected records; direct missing-ID route displaying a friendly error; password show/hide; unverified-only verification choices; empty-password verification denial; pending-only moderator choice and legacy submission table; empty-password approval denial with the suggestion retained; delete view initialization/read-only details.
- Browser ID checks after repeated selection/route changes found no duplicate form/dropdown IDs; the existing duplicate navigation `Header2` is outside this stage. The final identity-ID change was rechecked with category-dependent field validation.
- Browser checks did not perform successful protected writes or delete local records. Successful writes/transactions are covered by isolated SQL integration cases. The browser's successful public submission was an unchanged proposal, which creates no suggestions. Grouped multi-field submissions are covered by SQL tests; the local browser fixture only had a legacy single-field pending suggestion.
- Git whitespace checks passed. No push, migration, production SQL change, infrastructure change or deployment occurred.

## Next stage

Define separate versioned HTTP read, public-submission and moderator contracts, plus client metadata and their validation/error/concurrency semantics. Keep backend shared-password enforcement until the deferred sign-in stage. Then expose/test the HTTP boundary and generate client types before an Angular pilot. Durable moderation history, synchronous writes, production release preparation and domain/data repair remain open work.

## Validation upgrade after the December release

The four forms now share ValidatedRopeForm and an EditContext message store. FluentValidation 12.2.0 is referenced directly by the app and Logic. Protocol no longer carries a validation dependency. The archived Blazored adapter was removed. The existing command validators still run independently of the UI.

Field changes check individual properties until the first submit. Subsequent edits recheck the form so category-dependent messages follow visible fields. Pending name checks are cancelled on replacement, submit and disposal. A failed lookup blocks submission with a generic retry message.

Release build succeeded. All 318 tests passed with local SQL enabled. Edge verified an empty submission, duplicate-name feedback and correction, duplicate detection on Edit and rendering of Verify and Delete with appropriate local records. No moderation writes were made. Restore identified a separate transitive PKCS dependency advisory through SQL Client.
