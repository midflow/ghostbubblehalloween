# Ghost Bubble Halloween 2.0

## Relaunch · com.midflow.ghostbubble 2.0.0 (1)
[Owner setup in Vietnamese](docs/relaunch/OWNER_SETUP_GUIDE_VI.md) · [current evidence](docs/relaunch/REPORT.md). Use fresh Unity hosts. Never transplant a Library directory. Restore the local packs and TMP per instructions below. Set UNITY_EDITOR to the 6000.3.28f1 Unity executable, JAVA_HOME to that Editor’s PlaybackEngines/AndroidPlayer/OpenJDK and ANDROID_HOME to the SDK with build-tools 36.0.0. From the repo root, set PGS_PACKAGE to the [official plugin](https://github.com/playgameservices/play-games-plugin-for-unity/releases/tag/v2.3.0) unitypackage path. The script checks its SHA-256. Gradle uses the warmed local cache offline.

```bash
bash Tools/PlayIntegration/CheckPlay.sh "$PGS_PACKAGE" --probe
bash Tools/PlayIntegration/CheckPlay.sh "$PGS_PACKAGE" --upload
```

Each command prints its own isolated host. Probe produces a QA-signed Release APK with GB_RELEASE_PROBE diagnostics. Launch with -qaMemory only for authorized deterministic tests. Upload produces a distinct unsigned Internal Guest bundle under upload/launcher/build/outputs/bundle/release. Use the [interactive signing guide](docs/relaunch/SIGNING_GUIDE.md). No private signing data belongs in Unity settings, repository, logs or ZIP.

Offline Unity bubble puzzle in development. Start with [status](docs/PROJECT_STATUS.md), [Master Plan v1.3](docs/MASTER_PLAN.md), [rules](docs/GAMEPLAY_RULES.md) and [architecture](docs/TECHNICAL_ARCHITECTURE.md).

## Run locally
Use Unity 6000.3.28f1 with Android Build Support, bundled SDK, NDK and OpenJDK. Open the repository root and start Assets/SweetHalloween/Scenes/menu.unity. Select a map marker, play, aim above the launcher and release while the tip fades. Tap the reserve to swap. Choose Modes for Rescue, Precision, Boss or Endless. Tap ! in the top row to read the live objective without covering the board. In development builds inspect SHOT lines for replay inputs.

## Local acceptance
On macOS or a verified self-hosted environment use Bash, Python 3, PowerShell 7, shasum and a licensed Editor. Close other Editors using this project. Run from a clean checkout in an isolated test profile.

```bash
export UNITY_EDITOR="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity"
bash Tools/Run-QA.sh
```

Set PWSH to a portable executable if needed. Builds contains timestamped logs, exit codes, layout captures, digest and development APK. See [test strategy](docs/TEST_STRATEGY.md) for individual commands and emulator checks. Read [release boundaries](docs/RELEASE_STRATEGY.md) before platform work. No production distribution from this branch.

### Village internal QA
Close Unity. Run `python3 Tools/InstallArt.py "$HOME/Downloads/GhostBubble_Consolidated_Handoff_v0.4.zip"` from the repository root. This verifies the pinned ZIP, installs v0.2, v0.3 and v0.4 with stable metadata and rejects conflicting local edits. Reference sheets and audition audio stay outside Unity. AI art approved for the app. Keep original private packs outside Git. After package resolution install the Editor's own essentials using **Window → TextMeshPro → Import TMP Essential Resources** or close the Editor and run `python3 Tools/ImportTMP.py` from the project root. No external package is required. If needed, pass the bundled unitypackage path explicitly. Set ANDROID_BUILD_TOOLS to the Android SDK build-tools directory if it differs from 36.0.0. Reopen the menu scene. **Play** opens campaign, **Modes** opens the challenge catalogue. Tap one or both earned slots before shooting. Use Pause → Save & exit at a settled turn. See [campaign tooling](docs/CAMPAIGN_AUDIT.md) and [pending art](docs/ASSET_REQUESTS.md).
For the dedicated seven-board Unity replay gate run `bash Tools/ReplayParity.sh` with UNITY_EDITOR configured. See [physics-backed replay](docs/CAMPAIGN_AUDIT.md#physics-backed-replay) for scope and baseline handling.

Run `bash Tools/VerifyWins.sh` to verify the seven winning Unity traces separately from the original parity gate. See [search and verification](docs/CAMPAIGN_AUDIT.md#unity-winning-inputs).

For the fresh GBQA session, capture phone, phone-vi, tall-vi, tall in that order on the same UTC day, then run PracticeQA.sh. Use `python3 -B Tools/TestDeviceSession.py Builds/<run>` for shot continuity, challenge transition and currency delta checks. See [QA status](docs/QA_STATUS.md) for coverage.

Run the [same-step contact regression and cadence matrix](docs/CAMPAIGN_AUDIT.md#same-step-special-contacts) after changing projectile collisions, prediction or solver ranking.

For identical-input replay across simulated 30, 60 and 120 Hz, run `bash Tools/CrossCadence.sh Builds/CrossCadence` with a fresh output directory and UNITY_EDITOR set. No search is allowed during this gate. See [cadence fixtures](docs/CAMPAIGN_AUDIT.md#cross-cadence-replay).
