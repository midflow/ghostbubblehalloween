# Production free 9 · not published

The production free variant is a local handoff only. Use the signed AAB in the release ZIP, never the Internal 8 sandbox bundle. Use [free release privacy copy](relaunch/store/privacy-free.md) and review the actual Play Games audience, public contact and store declarations before distribution. Commerce steps below concern a separate future monetized version.

# Internal 8 · RC blocked

See [current delivery](PROJECT_STATUS.md) and [owner dependencies](OWNER_ACTIONS.md). Reserve a higher code for the next upload. Do not repeat prior purchases or spend tickets. The Play sheet can expose real payment methods. Cancel unless an explicit no-charge test method is shown.

## Private sandbox review

Use a private terminal on a restricted host. Run `python3 -B Tools/PlayIntegration/PlayReconciliation.py sync-voids`, then the same command with `check-test` for an existing test order and `summary` for counts. Supply short-lived Android Publisher access and original order data only at prompts. Never commit the database, tokens or profile identifiers. The app journal cannot reconstruct a token. A missing order or gap in coverage requires review.

[ProductPurchaseV2](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2/getproductpurchasev2) binds a test purchase to the expected SKU and player. [Voided purchases](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.voidedpurchases/list) includes app-wide voids. Initial polling covers 29 days. Keep private SQLite records only through authorized review and remove them per retention policy. No grants, consumption, refunds or acknowledgement occur in this tool.

For production implement [trusted purchase processing](https://developer.android.com/google/play/billing/security) with authenticated profiles, durable unique tokens, atomic grants before acknowledgement and verified reversals. Exercise [UMP](https://developers.google.com/admob/android/privacy) on a configured test device. Keep real commerce closed.
