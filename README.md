# Ghost Bubble Halloween 2.0
Offline Unity bubble puzzle in development. Start with [status](docs/PROJECT_STATUS.md), [Master Plan v1.2](docs/MASTER_PLAN.md), [rules](docs/GAMEPLAY_RULES.md) and [architecture](docs/TECHNICAL_ARCHITECTURE.md).

## Run locally
Use Unity 6000.3.28f1 with Android Build Support, bundled SDK, NDK and OpenJDK. Open the repository root and start Assets/SweetHalloween/Scenes/menu.unity. Select a map marker, play, dismiss the hint, aim above the launcher and release. Tap the reserve to swap. In development builds inspect SHOT lines for replay inputs.

## Local acceptance
On macOS or a verified self-hosted environment use Bash, Python 3, PowerShell 7, shasum and a licensed Editor. Close other Editors using this project. Run from a clean checkout in an isolated test profile.

```bash
export UNITY_EDITOR="$HOME/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity"
bash Tools/Run-QA.sh
```

Set PWSH to a portable executable if needed. Builds contains timestamped logs, exit codes, layout captures, digest and development APK. See [test strategy](docs/TEST_STRATEGY.md) for individual commands and emulator checks. Read [release boundaries](docs/RELEASE_STRATEGY.md) before platform work. No production distribution from this branch.
