# Release engineering gate · closed to production

Identity approved for the new app, AI artwork approved. Refer to [current results](PROJECT_STATUS.md) for QA scope. Checkboxes below apply to the final Play-delivered artifact.


Engineering verification only. [Owner inputs](OWNER_ACTIONS.md) are centralized. Recheck policy at submission. Internal 8 includes symbols and mapping. No production waiver.

- [ ] Demonstrate trusted verification and durable entitlement reversal with Publisher data. Keep sandbox grants separate.
- [ ] Confirm regional UMP withdrawal and public bilingual policy URL, support contact and final Data safety declarations.

- [ ] Verify approved ID, higher version code, name, private upload-key custody, backup rehearsal, [Play App Signing](https://developer.android.com/studio/publish/app-signing), actual installed certificate and upgrade path. Reject debug or QA signatures for public delivery.
- [ ] Produce reproducible full-art and SDK IL2CPP ARM64 AAB with Development and Script Debugging off, native GLES3 quality and tested R8. Inspect merged manifest, exported components, providers, permissions, billing version, SDK Index warnings, dependencies, notices, symbols and mapping. Remove legacy payment integration before release. Verify [phone target API](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) ≥36 for new submissions and updates under the August 2026 rule.
- [ ] Validate bundletool generated splits, inspect every native library LOAD alignment, bundle page alignment and zipalign -c -P 16 -v 4 on delivered APKs. Exercise installation, SDK initialization and gameplay on [16 KB Android](https://developer.android.com/guide/practices/page-sizes) and 4 KB devices. A QA APK audit alone cannot certify delivered splits.
- [ ] Exercise the acceptance matrix on the actual candidate, including offline and interrupted upgrade, EN/VI phone and tall layouts, Back, accessibility, thermal and low-memory recovery. Archive signed build hashes, source, dependency versions and sanitized evidence.
- [ ] Verify PGS unpublished tester access, identity switching and conflict handling. Test [Billing](https://developer.android.com/google/play/billing/test) pending through grant, consume/ack, restart, refund and entitlement reconciliation. Check [library releases](https://developer.android.com/google/play/billing/release-notes). Reject checkout until real prices and trusted verification are ready. Verify test ads and UMP before considering live IDs.
- [ ] Reconcile [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en) and public Privacy Policy with actual SDK behavior, identifiers, purchase metadata, telemetry, sharing, encryption, retention and deletion. Review ads, IAP, content rating, target audience, child-directed restrictions and app access declarations. Provide reviewer access where needed.
- [ ] Inspect [listing assets](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en), rights, 512×512 icon, 1024×500 feature graphic, genuine screenshots, EN/VI title, short/full descriptions, support contacts and release notes. Avoid unsupported restore claims.
- [ ] Require internal testing and review pre-launch crashes, ANRs, security and usability findings. Check account-specific production access. [Personal accounts created after 13 Nov 2023](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) have a closed test requirement of 12 continuously opted-in testers for at least 14 days before application. Applicability here remains unconfirmed. Prior publication alone proves no exemption.
- [ ] Require reviewed PR, approved self-hosted checks, independent release signoff and rollback/monitoring plan. RC status alone cannot authorize publication.

### R06 • still open before public distribution

- [x] Play Console shows native symbols and ReTrace for versions 5 and 7. Internal 7 is active.
- [ ] Review crash reports, physical-device PSS including graphics and low-RAM resilience. Use ≤300 MiB app PSS for gameplay and ≤350 MiB with ads. No unresolved leaks, ANR or crashes.
- [ ] Validate [UMP](https://developers.google.com/admob/android/privacy) in applicable regions including no consent, options redisplay and activity destruction. Preserve opt-in rewarded, natural breaks and gameplay banner off. Remove internal checkout and sample surfaces before public distribution.
- [ ] Require [trusted verification](https://developer.android.com/google/play/billing/security) bound to account, package, token, SKU, quantity and state before durable unique grant and acknowledgement. Exercise retries, outage, account change, cross-device reconciliation and revocation. Connect verified voids to review and resolve prior grants. A local test tombstone cannot authorize production.
- [ ] Reconcile [voided purchases](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.voidedpurchases/list) with continuous coverage and durable cursors. An optional private `InspectOrder.py --voids` checks only a matched test token against up to ten pages in the default window, including partial refunds. A miss is inconclusive. Never grant or debit from this diagnostic.
