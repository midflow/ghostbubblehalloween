# Christmas pilot · disposable Android Guest only

Use the GBA-05 isolated clean SDK host and private local inputs from 06C and 07A/B. Copy Tools/GBA06D2/guest.sh and Tools/GBA07A, GBA07B, GBA07F from this branch to that checkout. Never use a release host. From the private input directory run python3 Tools/verify.py for the complete 07E delivery. The compact QA handoff supplies just Runtime and THEME_ASSET_MANIFEST.json for rebuilding.

From the disposable checkout with Unity 6000.3.28f1 and Android environment loaded, run:

    bash Tools/GBA07F/build.sh /absolute/path/to/pack d2winter01
    python3 -B Tools/GBA07F/check.py /absolute/path/to/pack Builds/G06/d2winter01/fixture/G07F

Use a fresh d2 name per run. The parent exporter moves Seasons out of Resources and restores Guest scripts on exit. No integration into the main Assets tree. Validate absence of new dependencies with git diff 93cd9e9 -- Assets Packages ProjectSettings. If the input is absent use the 07B exporter directly. Corrupt packs fail before player creation. The runtime marker guards against a missing staged directory, not post-install tampering.

Guest starts with its existing preference. Select Themes > Christmas, not the older QA preview. The new skin uses the Original UI path and no 06C SeasonSkin set. Cold-launch with --ez gba07f false to use 06C again. Choose Original to restore Pumpkin Village with 07A and 07B. Never use cycle, synthetic inventory or cupFixture on owner profiles. The cycle option alternates the two themes 30 times on a disposable emulator. Cup diagnostics report signed pixel offsets relative to the mouth on each frame. Evaluate lateral error only between adjacent samples bracketing zero vertical offset. The mouth is distinct from the final catch point.

No permission to publish the private inputs is implied.

## Guest follow-up · first save and Android combo coverage

The Guest staging step seeds missing life and gem fields from legacy keys before a settings-only save. A pre-map snapshot can use first-launch defaults only when the legacy launch, life, gem and deadline keys are all absent, Language exists and there is no deadline, balance, score, clear or checkpoint. Never force an already stored zero to five. Existing 0/5 saves with a running timer must refill normally.

Use a **new disposable** Android 35 16 KiB emulator on port 5586 in read-only mode, with the Guest APK installed and Android immersive guidance dismissed. The test resets this temporary Guest app between batches. Never use a personal AVD. From the checkout run

    bash Tools/GBA07F/android_pairs.sh --disposable-guest Builds/PairResults 11 12 13 14 15 16 22 23 24 25 26 33 34 35 36 44 45 46 55 56 66
    python3 -B Tools/GBA07F/check_pairs.py Builds/PairResults

Pairs are the two numeric SpecialKind IDs. The fixture requires the explicit replay flag, stage 7 and an SDK emulator model. It grants two empty test slots and selects both. An Android swipe launches the shot. The probe observes the resolved IDs, exactly one turn, attachment, changed board, consumed inventory and the appearance and end of the pulse. Scores in matrix.csv precede later accounting and victory presentation. This is not proof of distinct effects on every layout, audio or haptics.

To verify persistence, switch language before the first map, force-stop, reopen and inspect the map. Also test a genuine depleted balance and upgrade from the previous Guest at the pre-map save. No test mutates production settings or uses a real account.
