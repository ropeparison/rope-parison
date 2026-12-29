# Production release 29 December 2026

[PR 17](https://github.com/ropeparison/rope-parison/pull/17) merged into main at eefa9f893cc1afe7c2167bfee83c725ecb6d56f2. The owner confirmed migration 13 committed with 164 ropes, 105 thickness estimates and 59 missing sheath percentages. All 314 tests passed locally with isolated SQL enabled.

The October .NET 10 release ZIP matched the recorded SHA-256 and all entries were readable. Azure App Service now supplies Syncfusion__LicenseKey. Existing settings were verified unchanged. The automatic main build passed with deployment skipped. The [manual Actions run](https://github.com/ropeparison/rope-parison/actions/runs/52510343715) passed build, Production approval, Azure federated login, runtime validation and deployment. The production deployment variable was restored to false and verified.

Live read-only checks found 13 OpenAPI paths and about 0.876894 mm for rope 1035, displayed as 0.88 mm. Edge verified a shared scatter chart copied and opened in a fresh context, Back, reset, sheath filtering and malformed-link feedback. No license warning was visible on the checked page. Moderation writes and rollback were not exercised in production.

For rollback pause writers and follow [legacy reconciliation](COMPUTED_MEASUREMENTS.md) before restoring the October .NET 10 application. Keep private packages and pre-release local history out of GitHub.
