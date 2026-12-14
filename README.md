# Ghost Bubble Halloween 2.0
Offline Unity bubble puzzle in development. Start with [status](docs/PROJECT_STATUS.md), [Master Plan v1.3](docs/MASTER_PLAN.md), [rules](docs/GAMEPLAY_RULES.md) and [architecture](docs/TECHNICAL_ARCHITECTURE.md).

## Run locally
Use Unity 6000.3.28f1 with Android Build Support, bundled SDK, NDK and OpenJDK. Open the repository root and start Assets/SweetHalloween/Scenes/menu.unity. Select a map marker, play, dismiss the hint, aim above the launcher and release. Tap the reserve to swap. In development builds inspect SHOT lines for replay inputs.

## Local acceptance
On macOS or a verified self-hosted environment use Bash, Python 3, PowerShell 7, shasum and a licensed Editor. Close other Editors using this project. Run from a clean checkout in an isolated test profile.

```bash
export UNITY_EDITOR="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity"
bash Tools/Run-QA.sh
```

Set PWSH to a portable executable if needed. Builds contains timestamped logs, exit codes, layout captures, digest and development APK. See [test strategy](docs/TEST_STRATEGY.md) for individual commands and emulator checks. Read [release boundaries](docs/RELEASE_STRATEGY.md) before platform work. No production distribution from this branch.

### Village internal QA
Close Unity. Run `python3 Tools/InstallArt.py "$HOME/Downloads/GhostBubble_VisualPack_v0.2.zip"` before opening this checkout or running QA. Then run `python3 Tools/InstallGlyphs.py "$HOME/Downloads/GhostBubble_VisualPack_v0.3_Glyphs.zip"` for the 34 local overlay sprites. The v0.2 installer verifies all 25 original local PNGs against the manifest and restores stable .meta files. The public branch omits these PNGs. Without them the Village layer stays off and art validation will fail. Use only for internal evaluation. After package resolution install the Editor's own essentials using **Window → TextMeshPro → Import TMP Essential Resources** or close the Editor and run `python3 Tools/ImportTMP.py` from the project root. No external package is required. If needed, pass the bundled unitypackage path explicitly. Set ANDROID_BUILD_TOOLS to the Android SDK build-tools directory if it differs from 36.0.0. Reopen the menu scene. **Play** opens campaign, **Modes** opens four QA challenges. Tap one or both earned slots before shooting. Use Pause → Save & exit at a settled turn. See [campaign tooling](docs/CAMPAIGN_AUDIT.md) and [pending art](docs/ASSET_REQUESTS.md).
