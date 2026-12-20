# Google Play integration

Use [the relaunch guide](relaunch/PGS_SETUP_GUIDE.md) for the new application and its 36+6 mapping. The full SDK Guest builds contain no live IDs.

The regular APK has no Play SDK. The separate Android Guest APK runs the same game with the official [PGS 2.3.0 package](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0) and [Unity IAP 5.6.2](https://packages.unity.com/com.unity.purchasing). The SDKs are packaged for compatibility checks. Play login, account adoption, cloud writes and live ordering are disabled in this artifact.

## Internal 3 • two license testers only

Use the isolated host command below with `--upload`, numeric `GB_INTERNAL_PGS_ID` and `GB_TEST_CHECKOUT=1`. Only use the Internal Testing track. Verify the signed file with `bash Tools/PlayIntegration/verify-internal.sh "$BUNDLE" "$GB_INTERNAL_PGS_ID" 3`. Never promote this artifact. Code 2 remains read-only.

1. Install code 3 from Play. Open Shop → Play prices → Google Play Games → Open test wallet → Check Play prices. Record starting test balances, never account identifiers.
2. Check the account shown **in the Play purchase sheet**. PGS identity alone cannot establish billing identity. Cancel unless the intended license tester and a Google Play test card are visible. Never use a real payment method. See [Google test guidance](https://developer.android.com/google/play/billing/test).
3. Cancel a trial, then use a declining test card. Neither should credit anything. With an approving test card, try 100 coins and one ticket on account A, 500 coins and five tickets on B. Verify exact deltas and confirmed status. Relaunch and query again to check persistence and no second grant. For deferred tests, expect no credit until Play returns a completed purchase.
4. Fully close between profiles. Recheck A after B. Stop if the same PGS profile or wrong Play account remains selected. The test wallet uses a separate profile per PGS player. Guest gameplay should remain unchanged.

The local SDK checks bind a returned token, product and obfuscated player ID to an isolated journal. They do not establish whether payment was simulated. Test-card selection is a mandatory manual check. No backend verification, automatic refund detection or real-money fulfillment.

### Switching the test profile on Xiaomi

Play Store billing and the Play Games player can differ. Internal 3 reuses an authenticated player. Changing the store alone does not rebind the wallet. In [Play Games sign-in settings](https://support.google.com/googleplay/answer/14754238), change only this game under the per-game section. Keep global defaults unchanged. On the tested Xiaomi the settings screen is available through this action in Google Play services.

```sh
adb -d shell am start -a com.google.android.gms.games.ui.settings.LAUNCH_GAMES_SETTINGS_V2 -p com.google.android.gms
```

If unavailable, use Android Settings → Google → All services → Settings for Google apps → Play Games → Sign in account. After saving, cold start com.midflow.ghostbubble. Check the selected profile and wallet before attempting checkout. Stop on unexpected balances. Do not clear storage or uninstall to simulate isolation.

## Guest APK
Set UNITY_EDITOR to Unity 6000.3.28f1. Restore the local art and run the existing host command below with a second argument `--guest-apk`. The first output line is HOST. In HOST/Library/Bee/Android/Prj/IL2CPP/Gradle, use Unity's JDK and Gradle to write `:launcher:dependencies --configuration debugRuntimeClasspath` to HOST/graph.txt. From the repository run

```sh
python3 Tools/PlayIntegration/AuditGuest.py "$HOST/guest.apk" "$ANDROID_HOME/build-tools/36.0.0" "$HOST"
```

The plugin's unconfigured androidlib lacks a namespace. Guest.gradle supplies a QA library namespace. GuestBuild removes PlayGamesInitProvider in the high-priority launcher manifest since a library-only directive left the provider in the merged manifest. Reject a Games app ID or Games auto-initialization. Only the AdMob demo app ID is allowed in Guest. This isolated build does not change Player Settings or the offline manifest.

Collection → Profile shows six local records and pages through 36 milestones. PlayPublishing consumes the same score array. Guest can request localized prices for four consumables on demand. No checkout is offered. A separate configured build must replace the guest overlay with the official setup, supply the checked IDs and initialize the SDK only after linkage is verified. ConfigurePlay is a code boundary, not a runtime credentials reader. SignIn can identify the current account and PlayPublishing can retry from durable achievements and bests. Current Progress initializes guest only. A bound profile selector, cancellation and switching UI, reloading the correct account on resume, and Saved Games conflict resolution are still required. No credential or resource export belongs in QA evidence.

## PRODUCT-18/19 isolated integration
Use a restored checkout and run `bash Tools/PlayIntegration/CheckPlay.sh /absolute/path/GooglePlayGamesPlugin-2.3.0.unitypackage` with UNITY_EDITOR set. The isolated host uses [v2.3.0](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0) at 2d6ccb6f, Games v2 22.1.0, UnityWebRequestTexture and Unity IAP 5.6.2 (Billing 9.0.0 dependency declaration). No SDK binary, test ID or payment permission enters the offline build. Checkout requires the explicit Internal 3 variant.

PlayServices uses explicit authentication, account checks around callbacks and an offline result on cloud reads/writes. Never attach guest progress to a Play user implicitly. Consent, account-specific profile selection, resource mapping, retries and a conflict UI are required before enabling live use. See [Google setup](https://developer.android.com/games/pgs/unity/unity-start). PlayCatalog queries localized prices and pending orders. It needs an account-bound trusted verifier and durable write callback. See [Unity purchases](https://docs.unity.com/en-us/iap/purchases), [restore](https://docs.unity.com/en-us/iap/restore-purchases), [validation](https://docs.unity.com/en-us/iap/receipt-validation) and [Billing support](https://developer.android.com/google/play/billing/deprecation-faq). Resolve dependency versions again against the final Gradle tree. No production readiness follows from C# compilation.

### Isolated delivery tests
PlayPublishing consumes a signed-in profile, a liveness check for that same session and two arrays of real resource IDs. Map 36 achievements in Profile.RefreshAchievements bit order. Six high-score boards in order use campaign best, Rounded, Rescue, Boss, Survival and Precision. For Rescue, Boss and Precision take the maximum of each mode's score slots. Survival uses survivalScore, distinct from finite Wave Run. Do not bind guest history automatically. The profile supplies the offline backlog. Retry Flush on the next explicit sync. Within one instance, successful unlocks and unchanged scores are skipped. Restart can repeat a high score or unlock. Use only idempotent achievements and higher-is-better leaderboards.

PlayWallet binds an exact non-guest profile reference and disk store. Invalidate the session before switching accounts. Pending callbacks need separate trusted verification of the account and purchase. Confirmation requires a durable grant, matching SKU and quantity, and the same active session. The local tests use fabricated transaction IDs and MemoryPlatform. The default build excludes checkout. Live resource mapping, cloud sync and trusted receipt verification remain separate work. Offline builds include none of these SDK adapters.

### Private QA resource mapping
Use the [Android XML export](https://developer.android.com/games/pgs/unity/unity-start) for the QA package. Run the following in a private directory outside the checkout with REPO pointing at its root.

```sh
python3 "$REPO/Tools/PlayIntegration/CheckResources.py" --template > slots.json
# Edit the values in slots.json to match the Android resource names in games.xml.
python3 "$REPO/Tools/PlayIntegration/CheckResources.py" --xml games.xml --mapping slots.json --private-output ids.json
```

Keep the three files private. Never paste OAuth credentials into them. The output has the two ordered arrays for PlayPublishing. Omit --private-output for validation only. This checks names, types, uniqueness, app number format and current QA package. Confirm the project number, meaning of each slot and signing certificate separately in Console. A different package requires a new export and updated validation after the identity decision. The offline APK never reads this file.

### Android client and order recovery
Run `python3 Tools/PlayIntegration/CheckClient.py QA.apk "$ANDROID_HOME/build-tools/36.0.0" --previous OLD.apk --client-sha1-file PRIVATE_FILE` with JAVA_HOME set. Use a private file containing only the expected test client SHA-1. Omit --previous when comparing different distribution channels. The signer of the installed package matters. Equality across two local builds alone cannot prove OAuth linkage.

The isolated PlayCatalog processes fetched ConfirmedOrders through the same account-bound trusted verifier contract as pending orders. Recovery closes an existing durable grant only. It cannot regrant a consumable or restore a missing purchase record. Unknown keys, account changes, mismatched SKU or quantity, and failed verification require review. Missing history alone is not refund evidence. The offline test uses simulated orders. No checkout or network verification was enabled.

## Guest ad checks

Use Shop → Test ads to opt in on the dedicated QA device. The banner belongs only to this page. Every third eligible return home from a mode result may use a ready interstitial. Video is a separate explicit choice in the shop or eligible relief prompt. These use [Google sample units](https://developers.google.com/admob/android/test-ads) with [Mobile Ads](https://developers.google.com/admob/android/quick-start) 25.6.0. No production IDs, automatic ad prompt or ad ID permission. Guest adds foreground service and wake lock declarations. Check the merged manifest and DEX with AuditGuest.py. The offline APK has no ad bridge.

Before commercial use, review consent, age treatment, network disclosures, service declarations and frequency limits. Test online load, skip, background, timeout, duplicate callback, lost connectivity and account changes. Use an isolated profile. Demo tickets are local test data. Provider-side verification remains outstanding.

## Physical Guest QA

Build through CheckPlay.sh in the disposable host. IntegrationChecks explicitly selects Google Play for Android and emits BillingMode.json there. Without this file Unity Purchasing 5.6.2 can select FakeStore. A previous device run displayed its $0.01 metadata for all four SKUs. Reject all prices without GooglePlay provenance. Check the GB_STORE provider and product response separately. Store connection alone does not establish catalog access. Never purchase on this build.

On a dedicated QA phone, verify the package and certificate first. Update in place, record unlocked Rescue stage and balances. In Shop → Test ads, enable sample units. Check the banner, then use Full screen and Video. Video on that page tests the SDK callback twice against a disposable ledger. It must never touch the saved balance. Do not tap ad destinations. Turn samples off afterwards. The separate Shop video uses the saved guest profile. Check Collection → Profile for the unconfigured Games fallback. Never include raw logcat, device IDs, accounts, personal save files or signing information in evidence.

### Read-only sandbox preflight

From the private directory used for mapping, set JAVA_HOME and ANDROID_HOME. Use the certificate of the installed test package. Supply the linked Games project number as plain digits and the tester's actual Play country. The example uses VN. Use an existing authorized export of the [one-time product list](https://developers.google.com/android-publisher/api-ref/rest/v3/monetization.onetimeproducts/list) outside Git. If paginated, combine the oneTimeProducts arrays from all pages first. Keep API tokens out of these files.

```sh
python3 "$REPO/Tools/PlayIntegration/CheckSandbox.py" guest.apk "$ANDROID_HOME/build-tools/36.0.0" \
  --client-sha1-file client.txt --project-number-file number.txt --xml games.xml \
  --mapping slots.json --products products.json --region VN
```

Missing inputs block their respective checks. The tool compares the four consumables in the build sources with [active buy options and regional availability](https://developers.google.com/android-publisher/api-ref/rest/v3/monetization.onetimeproducts). Multi-quantity must be off because the ledger supports one unit per order. The check cannot establish tester enrollment, correct currency conversion, account access or live prices. It never configures the APK. Guest explicitly omits Games auto-init and the application ID. A separate privately configured test build and test account remain necessary.

### Measuring sample ads

Capture each format separately with `python3 Tools/PlayIntegration/MeasureGuestMemory.py banner.csv --seconds 12` starting just before the tap. Repeat with unique output names for Full screen, Video and return. This samples the foreground game PID about once per second. Maxima are observed samples, not instantaneous peaks. Report TOTAL PSS as emitted by Android, without adding swap or browser subprocesses. Compare equivalent flows at the same render size. The ordered session check requires one banner release before one interstitial request, no automatic reload and a single isolated reward.
