# Release gate for a later sprint
- Confirm owner decision on identity and release path. Validate version, manifests, asset grants, privacy disclosures and dependency support. Remove legacy billing binaries and unused permissions together.
- Verify separate upload key custody, restore rehearsal, signing enrollment and certificate-specific service settings. Keep production credentials outside builds and source. Do not use the QA signature for release.
- Validate migration for in-place upgrades or explicitly communicate separate storage. Test offline, account changes, conflict recovery, interrupted writes and claim deduplication.
- Run the local gate and approved self-hosted checks. Inspect all evidence. Test a release-like candidate on low and mid-range Android, including pause, ANR, memory pressure, cold startup, long play and thermal stability.
- Confirm playable campaign, accessibility, localization, storefront, support and rollback plan. Complete internal testing before an owner-authorized launch. No production actions in this sprint.
