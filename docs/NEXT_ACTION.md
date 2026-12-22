# Production 11 · private build handoff

## GBA-06D1 · PARTIAL

Use the private Guest and approved 06C layers for D2. Verify covers, foreground depth, cutouts and interruptions, then run 20 minutes and 50 restarts on Xiaomi. Keep Production 11 intact. [Evidence](artwork/GBA06D1/REGRESSION.md)

Follow [owner actions](OWNER_ACTIONS.md). Use the monetized Android bundle, version code 11. Replace the version 10 draft bundle and use matching symbols. Keep internal code 8 isolated. Code 9 was a local free variant and must not be uploaded instead.

## Build inputs

Use the existing isolated Play SDK host with Google Play Games and Unity IAP 5.6.2, plus local art. Set GB_INTERNAL_PGS_ID privately. Store a private JSON document outside Git with these string fields.

- app — Android AdMob App ID for Ghost Bubble Adventure
- banner, interstitial, rewarded — respective units from [AdMob setup](relaunch/ADMOB_SETUP_GUIDE.md)
- license — Google Play Console → Ghost Bubble Adventure → Monetization setup → Licensing → Base64 public RSA key. Never use a signing key or service credential.

Run `bash Tools/PlayIntegration/ProductionCommerce.sh Builds/R03/fresh "$PWD/Builds/new-commercial" "$CONFIG"` with a fresh output path. Use `bash Tools/Signing/sign-upload.sh "$PWD/Builds/new-commercial/upload" --keychain` to sign locally. Use NativeSymbols.py with that AAB for matching symbols. Neither command deploys to Play.

## Commercial limits

Earned inventory stays offline. A signed-in player has a separate on-device paid wallet. Signature verification runs inside Unity IAP. [Google recommends server-side purchase processing](https://developer.android.com/google/play/billing/security). Do not treat the private sandbox tool as a live server. No automatic cross-device reconciliation or refund feed is deployed.

## Private sandbox review

Use a private terminal on a restricted host. Run `python3 -B Tools/PlayIntegration/PlayReconciliation.py sync-voids`, then the same command with `check-test` for an existing test order and `summary` for counts. Supply short-lived Android Publisher access and original order data only at prompts. Never commit the database, tokens or profile identifiers. The app journal cannot reconstruct a token. A missing order or gap in coverage requires review.

[ProductPurchaseV2](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2/getproductpurchasev2) binds a test purchase to the expected SKU and player. [Voided purchases](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.voidedpurchases/list) includes app-wide voids. Initial polling covers 29 days. Keep private SQLite records only through authorized review and remove them per retention policy. No grants, consumption, refunds or acknowledgement occur in this tool.
