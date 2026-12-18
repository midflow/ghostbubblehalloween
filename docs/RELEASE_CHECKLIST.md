# Release gate for a later sprint
Require the [FINAL-06 acceptance matrix](QA_STATUS.md) and complete the [Play sandbox checklist](PLAY_CONSOLE_OWNER_CHECKLIST.md). Guest and offline packages are development-only. No release exception has been approved.

- Confirm owner decision on identity and release path. Validate version, manifests, asset grants, privacy disclosures and dependency support. Remove legacy billing binaries and unused permissions together.
- Verify separate upload key custody, restore rehearsal, signing enrollment and certificate-specific service settings. Keep production credentials outside builds and source. Do not use the QA signature for release.
- Validate migration for in-place upgrades or explicitly communicate separate storage. Test offline, account changes, conflict recovery, interrupted writes and claim deduplication.
- Run the local gate and approved self-hosted checks. Inspect all evidence. Test a release-like candidate on low and mid-range Android, including pause, ANR, memory pressure, cold startup, long play and thermal stability.
- Confirm playable campaign, accessibility, localization, storefront, support and rollback plan. Complete internal testing before an owner-authorized launch. No production actions in this sprint.

## PRODUCT-23 · Owner checklist for external dependencies
- [ ] Prioritize the existing listing. Confirm the store identity. For a legacy update, establish original key availability and verify the update path first. For a new app, confirm the identifier and isolated Android storage implications. No automatic save transfer.
- [ ] Confirm Play App Signing enrollment, upload key custody and recovery, next version code, Play app signing and test certificate fingerprints. Keep private material outside Git and QA.
- [ ] Provide test Play Games project linkage, Android OAuth registrations for the actual test package and certificates, game resource IDs, 36 achievement IDs and six leaderboard IDs. Run the [private mapping check](GOOGLE_PLAY_GAMES.md#private-qa-resource-mapping) and compare project number, Android package and actual installed certificate SHA-1 with the linked OAuth client. Add test accounts. Keep services unpublished until sign-off.
- [ ] Confirm test-only gb.coins.100, gb.coins.500, gb.continue.1 and gb.continue.5, quantities, territories, tax and pricing. Use the [sandbox preflight](GOOGLE_PLAY_GAMES.md#read-only-sandbox-preflight) to check the four regional buy options against the Guest build sources. Set up internal test access and license testers using the [Billing test guide](https://developer.android.com/google/play/billing/test). Approve a trusted verification and refund path before fulfillment. No paid infrastructure or live charges authorized.
- [ ] Confirm commercial rights for art, fonts and audio. Supply privacy and support URLs, audience, data safety, content rating, account policy and store disclosures matching the final SDK build.
- [ ] Arrange physical low and mid-range phones and a 16 KB runtime. Accept playtest evidence and review the final signed candidate separately before any publication.

Engineering must still verify real account switching, store pending/cancel/refund/relaunch, offline recovery, API and Billing deadlines, merged permissions, signing fingerprint, ARM64 zip/ELF alignment, data migration, ANR, frame times and memory. A local test result never closes a Play or hardware gate.

## Engineering release checks
Revalidate [target API policy](https://developer.android.com/google/play/requirements/target-sdk) and [16 KB support](https://developer.android.com/guide/practices/page-sizes). Test on an actual 16 KB image. Check delivered splits, version code, certificate, permissions and SDK behavior. Review the final SDK data inventory including player ID, scores, transaction metadata, crash diagnostics, retention, deletion and consent before Data Safety declarations. A QA permission list cannot establish actual data use.
