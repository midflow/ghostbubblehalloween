# GBA-08 candidate

Use Unity 6000.3.28f1 Android, the matching OpenJDK, NDK and SDK, local Gradle cache and an existing verified R11 SDK input. Restore TMP Essential Resources as in the root README. Python needs Pillow and PyYAML. No upload is part of these commands. Use a fresh output directory for every export. Keep 30 GiB free. The only copy of campaign levels 100–150 is generated in the host from the tracked Candidates.tsv. A working tree without the expansion remains at 99.

## Inputs

The private handoff includes the directory art. Its tree is relative to a Unity root. Pass that directory as ART without putting it in the public checkout. The manifest checks every supplied byte including metadata and the completion marker. The Editor composites the five approved assist masks from a separate immutable copy during export. Individual SHA-256 values are in artwork.json. The ordered digest of the 150 raw XML files is campaign.sha256.

To reconstruct art instead, restore the existing glossy packs first. Use the pinned 06C, 07A normals, 07B specials archives and the validated GBA07F_QA_cebc69bd.zip containing the 07E runtime set. The collector reads only approved images and metadata, never archive scripts.

```bash
python3 -B Tools/GBA08/artwork.py collect "$PWD/Builds/reconstructed" "$HOME/Downloads" "$G07F_ZIP"
```

## Build locally

SDK is an absolute read-only path to the prepared commercial Unity project from R11. Keep the numeric Play Games ID and local commercial JSON in the existing secure environment. Do not save them to Git or the handoff. Use the original upload identity. Do not install the live build for QA.

```bash
D="$PWD/Builds/RC-repro"
mkdir "$D"
bash Tools/GBA08/qa.sh "$SDK" "$D/qa" "$ART"
# GB_INTERNAL_PGS_ID must be exported in the private shell for this step.
bash Tools/PlayIntegration/ProductionCommerce.sh "$SDK" "$D/live" "$PRIVATE_CONFIG" "$ART"
U="$D/live/upload"
bash Tools/Signing/sign-upload.sh "$U" --keychain
python3 -B Tools/PlayIntegration/NativeSymbols.py "$U/GhostBubble-Upload-Signed.aab" "$D/native-debug-symbols.zip"
python3 -B Tools/GBA08/audit_player.py "$U/GhostBubble-Upload-Signed.aab" "$D/qa/GhostBubbleQA.apk"
```

Retain the signed AAB, launcher/build/outputs/mapping/release/mapping.txt from that export, and its build-ID matched symbols. Use the SDK graph and merged manifest to compare with R11. The app identity and upload certificate must match. QA uses the separate .qa suffix, sample inventory, no production Games ID and no live checkout. The Java name GuestAds is the historical shared bridge. Live configuration replaces the demo IDs before compilation. The player audit tests the emitted bytes, not the Java filename.

## Focused checks

Run IntegrationChecks.Run, CampaignSmokeCheck.Run and a separate CampaignSmokeCheck.Run -castMatrix in the QA host with -buildTarget Android -campaignSeed 1729. Only the first invocation uses -quit -nographics. Preserve exit codes. Run CheckCasts.py on the last log and Validate-Campaign.ps1 on the original repository. Do not start an Android Editor during a physical soak because it can restart ADB.

Only use the scripts below on disposable, read-only emulator instances with the matching APK already installed. They clear the emulator QA profile. Never change ANDROID_SERIAL to a phone. Reserve 5564 for pairs, parity and modes, 5568 for screenshots, and 5586 for the dedicated save tests. Initialize the immersive mode hint before running.

```bash
adb -s emulator-5564 shell wm size 720x1280
bash Tools/GBA08/android_pairs.sh --disposable-guest "$D/pairs" 11 12 13 14 15 16 22 23 24 25 26 33 34 35 36 44 45 46 55 56 66
bash Tools/GBA08/parity.sh "$D/parity"
bash Tools/GBA08/modes.sh "$D/modes"
bash Tools/GBA08/screens.sh "$D/screens"
python3 -B Tools/GBA08/verify_evidence.py "$D"
```

On 5586 switch EN to VI before first Map, restart and enter level 7 five times, force stopping between visits. Switch back to EN, confirm that level entry is denied and then run lives.py "$D/saves" wait before the 900 s deadline. Only after that run lives.py "$D/saves" upgrade. The latter injects a schema 2 guest snapshot with counters, progress and no remaining lives on a fresh AVD. It checks the schema and serializer against 813f8cd. It is not a test of a Play-signed in-place update.

The pair probe supplies inventory only on a seeded emulator. The shot, target change, decrement, pulse and cleanup run through the player. Cup fixtures are visual-only. The independent normal shot sequence is required for scoring parity. Inspect the screenshots for truncation, safe areas and correct modals. Neither an asset count nor the structural gate demonstrates difficulty or completion of every level.
