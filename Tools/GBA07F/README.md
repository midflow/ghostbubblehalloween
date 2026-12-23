# Christmas pilot · disposable Android Guest only

Use the GBA-05 isolated clean SDK host and private local inputs from 06C and 07A/B. Copy Tools/GBA06D2/guest.sh and Tools/GBA07A, GBA07B, GBA07F from this branch to that checkout. Never use a release host. From the private input directory run python3 Tools/verify.py for the complete 07E delivery. The compact QA handoff supplies just Runtime and THEME_ASSET_MANIFEST.json for rebuilding.

From the disposable checkout with Unity 6000.3.28f1 and Android environment loaded, run:

    bash Tools/GBA07F/build.sh /absolute/path/to/pack d2winter01
    python3 -B Tools/GBA07F/check.py /absolute/path/to/pack Builds/G06/d2winter01/fixture/G07F

Use a fresh d2 name per run. The parent exporter moves Seasons out of Resources and restores Guest scripts on exit. No integration into the main Assets tree. Validate absence of new dependencies with git diff 93cd9e9 -- Assets Packages ProjectSettings. If the input is absent use the 07B exporter directly. Corrupt packs fail before player creation. The runtime marker guards against a missing staged directory, not post-install tampering.

Guest starts with its existing preference. Select Themes > Christmas, not the older QA preview. The new skin uses the Original UI path and no 06C SeasonSkin set. Cold-launch with --ez gba07f false to use 06C again. Choose Original to restore Pumpkin Village with 07A and 07B. Never use cycle, synthetic inventory or cupFixture on owner profiles. The cycle option alternates the two themes 30 times on a disposable emulator. Cup diagnostics report signed pixel offsets relative to the mouth on each frame. Evaluate lateral error only between adjacent samples bracketing zero vertical offset. The mouth is distinct from the final catch point.

No permission to publish the private inputs is implied.
