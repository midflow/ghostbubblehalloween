# Internal commerce QA · next checks

Internal 7 is live for existing testers. Version 5 was last observed on Xiaomi. Keep the Play install intact. Retain the QA wallet at 70 coins / 1 ticket. No further spend needed. Skip 6. Do not upload code 7 again. Reserve a higher version code before building the next update. See [results](PROJECT_STATUS.md) and [owner actions](OWNER_ACTIONS.md). Deep RAM optimization is paused. Check wallet changes on Play delivery only when available. Build with the verified SDK host from Internal 3, the private numeric GB_INTERNAL_PGS_ID and approved art. Use `GB_COMMERCE_QA=1 bash Tools/PlayIntegration/PlayerPreview.sh Builds/R03/fresh "$PWD/Builds/commerce-new"`. Leave the flag unset for preview 4. Both paths stop before signing.

1. Prior checks passed for automatic price display, exchange and persistence. Use existing credits only. Sandbox tickets stay in the sandbox. The Play payment sheet can expose a real payment method. Cancel if anything except an explicit no-charge test card appears.
2. Optional private operator check using [ProductPurchaseV2](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2/getproductpurchasev2). Run `python3 -B Tools/PlayIntegration/InspectOrder.py` in a private terminal with a short-lived authorized Publisher token, original purchase token and matching PGS player ID. Only the SKU is echoed. Never send credentials in chat or commit them. Journal hashes cannot restore a token. Missing data means unavailable. The default command makes one GET, never grants, consumes, acknowledges or initiates a refund. A test consumption result alone cannot establish delivery.
3. Before real sales, bind an authenticated commerce account to the actual game profile, implement trusted token uniqueness and durable entitlements across devices, verify refunds and voids, and complete consent, ads and Play declarations. The SDK test binding correlates callbacks only. No commercial authorization follows from these checks.

# Internal player preview · next checks

Keep the sandbox records private. Do not repeat successful coin grants. Internal 4 is a local candidate for gameplay checks with Google Play Games sign-in and device-local records. It intentionally excludes ads and billing. Keep the commercial integration branch available for later verification.

1. In a dedicated test environment, save a Survival run and select Time Attack. Back must preserve the shot queue and score. Resume must restore Survival. Select a new stage explicitly and verify the replacement after a cold start. Repeat in reverse with Clear All and check that Wave Run remains independent.
2. Check both record pages in English and Vietnamese, including long labels and large scores. Confirm that sign-in cancellation keeps guest progress and the shop offers ticket help without QA controls.
3. Measure native-resolution gameplay and restarts for 20 minutes on Xiaomi when authorized against 300 MiB gameplay PSS, 350 MiB with ads and 60 FPS. Record frame pacing. Measure monetization overhead separately when the shipping SDK set exists.
4. Outstanding release gates include account-safe publishing, commercial transaction reconciliation, consent, store declarations, content acceptance and final Android regression. No public release authorized.

To reproduce from a clean checkout install approved art per README. Set GB_INTERNAL_PGS_ID privately and run `bash Tools/PlayIntegration/PlayerPreview.sh Builds/R03/fresh "$PWD/Builds/preview-new"` using an existing verified Play host for the plugin and templates. Gradle requires a warm offline cache including transitive AndroidX dependencies. The script stops at an unsigned, verified bundle. See [signing](relaunch/SIGNING_GUIDE.md) for the separate upload key process.

## Internal 5 verification tools

Use the single USB test phone. Before installing, run `python3 -B Tools/PlayIntegration/WalletSnapshot.py --version 3` for the two existing test wallets. After updating through the Play listing run with `--version 5`. After exchanging exactly 30 test coins for one ticket, add `--exchanged 100` or `--exchanged 500` according to the original pack. Repeat the read after relaunch. A failure requires investigation before any further spend. The check compares local balances, distinct confirmed orders, generations, owner binding, file hashes and installer. It does not authenticate the Google billing identity.

For the native symbols warning, use `python3 -B Tools/PlayIntegration/NativeSymbols.py Builds/R05/run/upload/GhostBubble-Upload-Signed.aab Builds/R05/native-debug-symbols.zip` on the original build host. The output must be new. Rebuilding can change build IDs. Keep the resulting archive private and associate it only with version 5. Use the matching Bee libunity, Gradle IL2CPP and Release libmain artifacts. See [Android native symbols](https://developer.android.com/build/include-native-symbols).

### Repeat R06 only if the affected inputs change

Use the dedicated GBQA emulator-5582, API 35 ARM64 720×1600 at 320 dpi, English, immersive prompt dismissed, with ANDROID_HOME configured. Install the universal test APK derived from the matching AAB. In Tools/PlayIntegration run these commands with fresh output paths. Scripts restart the test app. Never target a personal device.

```bash
python3 -B AdIsolation.py /tmp/r06-control control --version 5
python3 -B AdIsolation.py /tmp/r06-banner banner --version 5
# Upgrade the emulator to Internal 6 with the same test signature
python3 -B AdIsolation.py /tmp/r06-candidate banner --version 6
python3 -B ReviewAdIsolation.py /tmp/r06-control /tmp/r06-banner --candidate /tmp/r06-candidate
python3 -B PreviewAdDemand.py /tmp/r06-preview
```

Keep raw dumps local. Samples use KiB, with process ownership from service records. A repeated load can be an automatic refresh. Check requests and releases, timing, PID stability, renderer footprint and repeated off checkpoints. Display checks stop at the shown callback before closing the process, with no ad taps or saved reward.
