# Platform roadmap
IPlatformService and IPurchaseService have an offline provider with explicit unavailable results. No SDK selection, authentication, network requests or cloud writes in this sprint. Before device integration pin supported official versions after checking current Unity and Android compatibility. Verify the chosen identity and signing certificate before OAuth configuration.

After Save 2.0, offer optional PGS v2 authentication and Saved Games. Keep play local on cancel, failure or disconnect. Bind requests to account and revision. Discard late callbacks after sign-out or switching. Reject cross-profile snapshots. On conflict merge monotonic campaign progress and best scores by maximum and owned collection IDs by union. Reconcile spends, purchases and rewards through their ledger. If ambiguous keep both snapshots for explicit recovery, never sum balances or lives.

Propose 36 achievements across campaign, precision, rescues, collections and streaks. Six boards cover campaign score, Orbit, Rescue, Boss, Endless and Precision. Queue idempotent unlocks offline. Verify event support separately. Client scores are untrusted and cloud saves cannot verify receipts.

S07 prototype implements MemoryPlatform and ProfileSync for offline, stale-write and account-conflict fixtures. Production SDK, cloud download and live achievement submission remain disconnected. Use the [official Unity setup](https://developer.android.com/games/pgs/unity/unity-start) for the selected identity once test credentials are available.

Candidate reviewed against the [official plugin release](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0). v2.3.0 references play-services-games-v2 22.1.0. No dependency installed or compatibility claim made. Test with the selected Android identity and test certificate in a separate integration build before pinning.

## PRODUCT-18/19 isolated integration
Use a restored checkout and run `bash Tools/PlayIntegration/CheckPlay.sh /absolute/path/GooglePlayGamesPlugin-2.3.0.unitypackage` with UNITY_EDITOR set. The isolated host uses [v2.3.0](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0) at 2d6ccb6f, Games v2 22.1.0, UnityWebRequestTexture and Unity IAP 5.6.2 (Billing 9.0.0 dependency declaration). No SDK binary, test ID or payment permission enters the offline build. No live checkout in these adapters.

PlayServices uses explicit authentication, account checks around callbacks and an offline result on cloud reads/writes. Never attach guest progress to a Play user implicitly. Consent, account-specific profile selection, resource mapping, retries and a conflict UI are required before enabling live use. See [Google setup](https://developer.android.com/games/pgs/unity/unity-start). PlayCatalog queries localized prices and pending orders. It needs an account-bound trusted verifier and durable write callback. See [Unity purchases](https://docs.unity.com/en-us/iap/purchases), [restore](https://docs.unity.com/en-us/iap/restore-purchases), [validation](https://docs.unity.com/en-us/iap/receipt-validation) and [Billing support](https://developer.android.com/google/play/billing/deprecation-faq). Resolve dependency versions again against the final Gradle tree. No production readiness follows from C# compilation.

### Isolated delivery tests
PlayPublishing consumes a signed-in profile, a liveness check for that same session and two arrays of real resource IDs. Map 36 achievements in Profile.RefreshAchievements bit order. Six high-score boards in order use campaign best, Rounded, Rescue, Boss, Survival and Precision. For Rescue, Boss and Precision take the maximum of each mode's score slots. Survival uses survivalScore, distinct from finite Wave Run. Do not bind guest history automatically. The profile supplies the offline backlog. Retry Flush on the next explicit sync. Within one instance, successful unlocks and unchanged scores are skipped. Restart can repeat a high score or unlock. Use only idempotent achievements and higher-is-better leaderboards.

PlayWallet binds an exact non-guest profile reference and disk store. Invalidate the session before switching accounts. Pending callbacks need separate trusted verification of the account and purchase. Confirmation requires a durable grant, matching SKU and quantity, and the same active session. The local tests use fabricated transaction IDs and MemoryPlatform. The integration project has no checkout, live resource mapping, cloud sync or trusted receipt service. Offline builds include none of these SDK adapters.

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
