# Play sandbox • one owner handoff

Use a test track and test accounts only. Leave Production and signing unchanged. Keep exports outside Git and the evidence ZIP. Never send a password, private key, keystore, OAuth secret, payment details or purchase token.

| Screen | Confirm privately or provide a sanitized export |
| --- | --- |
| Play Console → Test and release → App integrity | Compare the installed APK certificate SHA-1 with the Android OAuth client for its exact package. A Play-installed build uses the Play signing certificate. Check the local QA certificate separately. Do not substitute the upload key. |
| Play Games Services → Setup and management → Configuration | Confirm the numeric games project ID, linked project, Android client, package and certificate pairing. A mismatch with com.midflow.ghostbubblehalloween blocks this build. |
| Play Games Services → Achievements and Leaderboards | Export the Android resources XML and match all 36 + 6 slots to the actual resource names. Generate the slot list with python3 Tools/PlayIntegration/CheckResources.py --template. Template names alone are insufficient. |
| Play Games Services → Testers and Publishing | Confirm tester access for both accounts, linked track and configuration state without publishing. Check Guest fallback, switch accounts, queue ownership, conflicts and sign-out on test profiles. |
| Monetize → Products → One-time products | Check gb.coins.100, gb.coins.500, gb.continue.1 and gb.continue.5 as consumables. Verify active purchase options, tester country, currency and availability. Supply a complete sanitized oneTimeProducts list and two-letter country. |
| Settings → License testing and Testing → Internal testing | Check opted-in licensed tester, selected Play account, version code, installation source and matching signature. Use only test instruments. Never proceed if the test label is absent. |
| AdMob → Privacy & messaging | Verify the test app and message configuration, consent eligibility, privacy options and denial behavior. Do not use live inventory for QA. |

Run Tools/PlayIntegration/CheckSandbox.py APK BUILD_TOOLS with --client-sha1-file, --project-number-file, --xml, --mapping, --products and --region. Validate the installed track build separately. The offline AAB excludes the store. Never upload a Guest debug build as a release.

Require four real localized quotes before testing orders. Exercise pending, cancel, decline, offline reconnect, process death before and after grant, duplicate delivery, consumption, acknowledgement and refund reconciliation. Require one durable grant per verified transaction. Keep checkout disabled until trusted verification is available. A consumed item cannot be recovered from purchase history alone.

References include [Play Billing tests](https://developer.android.com/google/play/billing/test), [Play Games access](https://developer.android.com/games/pgs/console/publish) and [UMP](https://developers.google.com/admob/android/privacy).
