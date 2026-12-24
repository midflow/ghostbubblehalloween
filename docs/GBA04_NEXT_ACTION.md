# GBA-04 QA continuation

Use draft PR #3 against codex/gba-art-01. Keep QA builds off Play and off production phones. Review the private offline comparison before changing layout. Reproduce the pre-fix gem display by earning a reward in Classic 1, returning home and relaunching directly to the menu. The map initializes the legacy static counter later. Verify 5 shown on cold menu and 0 retained when 0 is stored. Do not write currency on display.

## Restore from private delivery

Use a fresh clone at the build commit recorded in BUILD_INFO.json. Extract the QA ZIP outside Assets. In the extracted folder run `shasum -a 256 -c SHA256SUMS.txt`. Set HANDOFF to its absolute path. In the repository root use Python 3.9+ with Pillow and PyYAML. Use Unity 6000.3.28f1 Android, the matching embedded JDK and Gradle, and Android SDK with Build Tools 36.0.0. The offline Gradle task requires the existing dependency cache. On a fresh machine resolve the pinned dependencies through the standard approved repositories first. Supply the private QA Games numeric ID via GB_INTERNAL_PGS_ID. Do not store it in source.

```bash
python3 Tools/GBA04/restore.py "$HANDOFF"
bash Tools/GBA04/qa.sh stage "$HANDOFF/05_ARTWORK/GhostBubbleAdventure_GBA_ART_03_Unified_v1.0.zip"
python3 Tools/GBA04/verify.py
bash Tools/GBA04/qa.sh check
bash Tools/GBA04/replay.sh
bash Tools/GBA04/casts.sh
bash Tools/GBA04/review.sh
bash Tools/GBA04/qa.sh build
```

Use a new output directory on repeat export. Stage only once per clean checkout. Stage includes ignored TMP resources and approved legacy PNGs restored with their metadata. The importer checks the pinned ZIP, case and hashes, semantic paths, metadata conflicts, and GUID collisions. import.csv records the resulting bindings. The catalog resolves the selected theme, Classic, shared and then the existing VillageArt fallback. Optional per-group Sprite Atlas V2 prebuild uses GB_ART_ATLAS=1 in a separate clean host. Keep that comparison isolated because enabled atlases persist in the host and may increase residency. Measure before adoption.

## Next gates

1. Compare the new gallery and ticket views against the private mockups. The 27 controlled casts, Rescue 4 Flame, Precision bank failure and Survival pressure are now covered in Unity. Keep actual store outcomes separate from the five Editor status previews. Check entry through progression and assisted play on a permitted QA device.
2. Check actual haptic intensity, audio mixing, low-end GPU memory and ads with an authorized physical QA session. Do not exercise test checkout with production payment methods.
3. Review candidates 100–150 separately before changing release availability. The build stages their data only in Builds/G04/sdk. No production promotion through this workflow.

Rollback by leaving this branch and using the existing isolated QA baseline. Never replace or uninstall the owner's Play build. Reuse previous QA outputs until the new archive has passed verification. Run Tools/GBA04/cleanup.py without arguments to preview, then --apply with the verified archive to remove disposable exports only.
