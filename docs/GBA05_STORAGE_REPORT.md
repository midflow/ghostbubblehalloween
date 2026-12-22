# GBA-05 storage
Opening workspace 98,008,000 KiB. Disk available 212 GiB at opening and 212, 209, 206 GiB at build checkpoints. Reserve 30 GB maintained. Pre-pack available 203 GiB.
Keep verified G05 and latest G04, rollback APK, released builds, symbols, mapping, signing inputs, artwork originals and shared caches. Rotation follows archive extraction and digest checks. Post-pack measurements and actual deletion record belong to the PR after ZIP verification.

## Verified rotation
The dry run matched apply. The older 2cb39e6e ZIP was already absent at dry run and is excluded from recovery figures. Removed the copied input archive and two intermediate probe exports only. Logical bytes 5,241,085,589. Free bytes 219,937,124,352 to 224,159,870,976, observed gain 4,222,746,624 (3.93 GiB). Disk close 209 GiB free. Workspace 107,224,948 to 102,079,628 KiB. See qa/storage_cleanup_manifest.json for the three entries. Both G04 b1ad2b5d and G05 bcb6bf5a archives verified and retained.

Xiaomi evidence refresh. Verified replacement 0747 and prior 0726 archive, checked coverage and unchanged payloads, dry-run then removed only the superseded 0726 archive. Observed free space change 280,903,680 bytes, 208 to 209 GiB displayed. Retained 0747 and previous G04, no changes to release artifacts.

After run 4, dry run and apply reverified both archives and coverage. Removed only superseded 0747 ZIP (311027927 bytes). Observed free-space delta 322629632 bytes, 208 to 209 GiB displayed. Retained 0831 and G04 with rollback and all release artifacts.

Retry 49bcee9a. Verified current and baseline run 4 archives and duplicate APK. Dry run then applied only Retry1/probe. Removed 2381220091 logical bytes, net gain 1751310336 bytes. Disk 206 to 208 GiB. Retain two G05 sets, stable G04 rollback and protected release materials.
