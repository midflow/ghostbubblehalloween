# Reproducible checks
Use Tools/Run-QA.sh for the local gate. Inspect the recorded source revision, working tree, each exit file and the corresponding log. Keep failed attempts. Do not run on hosted runners. A custom Editor batch harness uses the existing project assemblies without adding package dependencies.

1. Regenerate the GUID register with python3 Tools/AssetInventory.py. Require no diff and matching package manifest and lock versions. Audit third-party licensing separately.
2. Run Unity with -batchmode -projectPath "$PWD" -buildTarget Android and a fresh -logFile for each command below.
   - Edit Mode uses -executeMethod ProgramChecks.Run -campaignSeed 1729 -quit. Assert geometry, invalid input, duplicate prevention, exact match score, all-cell flood, anchors, detached singleton, ghost, sequence, rescue, seed independence, offline responses and all effective layouts.
   - Play Mode uses -executeMethod CampaignSmokeCheck.Run -campaignSeed 1729 -captureFullscreenLayout without -quit. Require result=0. This runner enters Play, exercises menu, map, controls, safe areas, swap, settings, scenes and shot fixtures, then restores its preference snapshot. Run in an isolated profile in case the process dies before cleanup.
   - APK uses -executeMethod CampaignAndroidBuild.BuildQaApk -campaignApkOutput "$PWD/Builds/new.apk" -quit. Choose a nonexistent path. Require a development APK with QA define and debug signature.
3. Run pwsh -NoProfile -File Tools/Validate-Campaign.ps1. Require XML, mode distribution, original and effective uniqueness, opening shots, anchor connectivity and map configuration. Actual marker IDs and route are verified in Play. Solvability, difficulty and retention require separate work.
4. Install baseline and QA in order with adb -s SERIAL install -r on an isolated emulator. Compare representative progress, stars, score, gems, lives and boosts before spending or regeneration. Verify airplane mode and no active network. Capture menu, map, both modes, settings, multiple shots, HOME and resume. Inspect logcat for Unity errors, crashes and ANRs. Use dumpsys meminfo per screen and am start -W only as diagnostics. Verify APK identity with aapt and signer with apksigner.

## Replay fixtures
Use the seed above, level 1, initial green, aim at square 37. Expect cell 49, score 450, hash 2494F510 → BCC2C14C. Level 2 aims at 146, blue → cell 158, score 210, A00F99BE → C023A277 and a rotating pivot. These are Editor framing expectations. Different world aims can produce equivalent removals. Last-shot fixtures force a one-shot budget and either a yellow miss or five credits before a valid match. The fall fixture cuts neighbors of cell 34. A bank shot compares the predicted contact and snapped cell to within one column pitch. Cases on 27, 56, 70 and legacy boosters cover long boards and special paths.

For the QA APK run `python3 Tools/AuditAndroid.py path/to/qa.apk "$ANDROID_HOME/build-tools/36.0.0"`. This checks app identity, permissions, DEX store markers, ARM64 ELF segments and ZIP alignment per [Android page-size guidance](https://developer.android.com/guide/practices/page-sizes). Also test a 16 KB runtime and the actual distribution artifact before release. The two palette captures temporarily bind all five sprite faces to existing board renderers and then restore them.

## Visual capture
Use only the isolated GBQA API 35 emulator on emulator-5582 with 720 px width and 320 dpi. Set ANDROID_HOME, install the development APK, dismiss the system immersive hint and enable airplane mode. Run `bash Tools/CaptureVisualQA.sh Builds/phone 1280`, then use a fresh folder with height 1600. The script plays real turns and spends a QA life. It asserts screenshot dimensions, one victory, three shots and the Pumpkin + Rainbow cast. Compare first clear against a repeat in the same profile. Inspect the rendered frames, including the star states, objective, reward deltas, panel crest, launcher, button edges and safe area. The script does not grade art. Unity batch checks cover the eight safe-area profiles and restore both campaign modes.

### Consolidated QA

Run Tools/CheckHandoff.py with the private v0.4 ZIP after installation. It checks deterministic reinstallation and audio file integrity. Use Tools/Run-QA.sh and the separate diagnostics described in CAMPAIGN_AUDIT. On a fresh isolated GBQA with English defaults, run Tools/CaptureVisualQA.sh with each output subdirectory and arguments below, in order. The switch action toggles the persisted language.

| Directory | Height | Language action | Final navigation |
| --- | --- | --- | --- |
| phone | 1280 | keep | orbit |
| phone-vi | 1280 | switch | orbit |
| tall-vi | 1600 | keep | orbit |
| tall | 1600 | switch | orbit |

Preserve each numeric exit code beside the directory with suffix .exit. Run Tools/PracticeQA.sh with a fresh practice directory. Inspect captures to verify the actual locale and mode before reporting. For a private handoff put sanitized report.md and handoff.txt in the evidence root. Run Tools/BundleQA.py with the root and the batch log stems from Builds/Program. Keep ZIPs outside Git.

### Replay regression

Run Tools/ReplayParity.sh as described in CAMPAIGN_AUDIT. The verifier reconstructs actual angles from the logged launch origin and aim, compares remaining shots against LMT in the original XML, and checks two fresh Editor logs against the pinned PhysicsBaseline. Run python3 -B Tools/TestPhysicsReplay.py on the resulting logs to test tamper detection without changing original evidence. Keep transient forecasts and log files in Builds. Preserve the seven input CSVs and both successful Editor runs before making any simulation changes.

## Mode balance and phone replays

Run Tools/ModeStudy.py with a fresh folder under Builds and policy flag 0 or 1. Use p0 and p1 below each study parent. Inputs are fixed across before and after. Full runs allow swapping and earned spells. Restricted runs use five-degree increments and neither action. Precision uses its repeatable seed. Other modes use 73, 139 and 283. The isolated sample host stops Endless at each boundary to test every layout independently. ProbeEndless separately requires 60 uninterrupted wins and actual scene changes. ModeBalance.py takes both study folders and the destination CSV. The archive retains original pre-tuning rows. Losses must exhaust the budget and remain in the denominator.

For the extended RunProductAndroid.sh gate, create mode-study below the evidence root before starting it. PhoneModes.py requests 720×1280 in the disposable Editor copy. ModeWins.py converts those angles to touch coordinates from the measured launcher position, checks board hashes per shot, captures the last two Rescue shots and verifies the next stage. A default Editor angle by itself is not a portable route across different playfield heights. Video is restricted to the isolated emulator.

## Immutable ammunition replay (PRODUCT-17 onward)

Use `python3 -B Tools/VerifyStable.py Builds/new-campaign Campaign` and `python3 -B Tools/VerifyStable.py Builds/new-pressure Pressure` with fresh paths, restored art and UNITY_EDITOR. These consume StableCampaign.csv (default layouts plus isolated candidates) and StablePressure.csv, without replanning. StablePressure.py discovers and independently verifies new pressure routes. CampaignJourney.py discovers campaign routes. Keep losses. FinishJourney.py can check later attempts separately on a complete discovery tree. ExportStableRoutes.py exports the consolidated run with all recorded gates.

The historical JourneyInputs and PressureInputs.csv contain draws consumed by the pre-17 palette refresh. For those archives only, pass `--historical-ammo` at the end of VerifyJourney.py or PressureReplay.py. The isolated copy runs the old draw rule without reading expected colors. RescueContact.py uses the same decoder for the 2026 contact fixture. Never count historical replay successes as current runtime wins. Do not change current input or budgets to fit an old trace.

Run Android after Editor processes finish because Editor shutdown may restart ADB. In a dedicated offline GBQA profile with seed 1729, use FlameTouch.py and PressureTouch.py Survival-flood with the touch input fixtures. PressureResume.py tests restart and slot continuity. Use BuildQaBundle.py for a private development bundle only.

For Rescue touch QA generate matching geometry with `python3 -B Tools/PhoneModes.py "$run/phone-flame" --flame` before booting the GBQA emulator. Run `python3 -B Tools/FlameTouch.py "$run"` at 720×1280. An optional stage 2–4 argument selects an already unlocked tile through the UI to resume the test. Preserve the earlier stages' evidence. Desktop practice used launcher y −3.3871 and rail 6.1500, while the phone uses −3.8570 and 6.5904. Never infer cross-layout parity from the same angle. CheckAmmo.py validates each no-swap launch, cursor and reserve against the filtered Android log.

Run the isolated restart gate with `bash Tools/RunProductAndroid.sh "$run" --rescue-restart` after Run-QA, using a fresh output folder, UNITY_EDITOR and ANDROID_HOME. Keep Editor and ADB work serial. Requires the local API 35 arm64 image and a free emulator-5582 port. It earns Rescue unlocks by touch, force-stops between cases, checks both menu and launched board, tests the earned coin/ticket path and then Survival. The filter retains profile revision, progress and wallet counts only on Development builds. Recheck captured balances separately with `python3 -B Tools/CheckRescueRestart.py "$run"`. Retain failures separately. Do not use an existing player profile.

For physical memory sampling keep only the target USB device connected, foreground the game on a stable screen and run `python3 -B Tools/SampleAndroidMemory.py` with ANDROID_HOME set. It aborts if the process or foreground application changes. PSS is in KiB in dumpsys. Keep build flavor, scene, page size and resolution alongside measurements. Never commit user save contents, device identifiers or unrelated screen captures. Use an isolated emulator for actions that spend balances or replace checkpoints.

### Focused Android regressions

Run `python3 -B Tools/CheckSurvivalFlood.py Survival-flood.txt` on the complete no-swap, no-aid test from an empty history. Check each dry counter, two consecutive 11-cell roof insertions per completed dry pair, recovery gap, wave and terminal descent. A line crossing can stop the second step. The flood touch driver runs this check on the process log. Keep the cold resume fixture separate.

Use `python3 -B Tools/CompareRestarts.py BEFORE AFTER` with two MeasureAndroidPlay capture directories, same geometry and seed. Each needs at least three full active minutes driven by RescueSoak. Check per-turn hashes, frame timestamps, 12 periodic PSS samples and the count above 50 ms. Run `python3 -B Tools/CheckRestartSequence.py TRACE` on a continuous Unity trace filtered to GB_TAP, GB_RESTART, GB_BRIEF, GB_END and SHOT lines without log prefixes. This checks all six confirmed restarts including the tail outside the sampling window. Review the 20-minute gate independently with ReviewRescueSoak. Apply the inclusive 300 MiB app PSS ceiling only in regular gameplay. Compare unrounded KiB samples, track the median and flag any peak over budget. Keep renderer PSS separate. Old 250 MiB counts are historical only. Simulator checks cannot establish device compliance.

Use PressureResume.py with and without --odd on disposable GBQA after Survival-flood. CheckSurvivalFlood.py now requires GB_ROOF for each physical row in the fresh no-aid trace. A pre-change pair-only trace cannot validate single-row continuity. Run WaveRunTouch.py at 720×1280 and SpellAidTouch.py on a fresh GBQA wallet with matching Precision.txt and Boss.txt solver outputs in phone-routes. The latter earns and spends test coins. Never run it against a player profile.

### Android run checkpoints and memory
Only with renewed permission, cleared full artwork and validated telemetry. Dry run without ADB first using `PYTHONPATH=Tools python3 -B -m unittest TestEnduranceController`. After a dedicated three-shot Rescue 17 probe (seed 1729, native GLES3) use `bash Tools/RunRescueEndurance.sh Builds/<new-name> 1220`. Stop all competing clients. One USB shell, no reconnect, private journal, 15 s memory samples and independent frame overlap checks. Do not touch the device, trigger ads or stitch interruptions. On any nonzero exit retain the directory. Review controller.jsonl with windows, timeline, frame timestamps, censuses and memory files. capture_verified means continuity only. Check both threshold booleans and separately inspect swap, saves, rewards, UX, application exits and telemetry completeness. A Deployment without QA signals cannot run this harness.

For a separate authorized sample-ad test use `AdRecovery.py` with video and `--ten`, then pass the ten ordered cycle directories to `ReviewAdSeries.py`. Use --guest for the side-installed QA package. Save --summary trend.json alongside CSV. Keep all peaks for diagnosis. Compare median PSS at 50–60 s with pre-request PSS, and compare cycles 2–4 with 8–10 after warm-up. Investigate increasing residuals before acceptance. Check the Android event buffer for ANR, crash, kill and process death alongside the callback sequence and foreground return. Require no duplicate or lost rewards. Verify interactive play after the series. Historical mode and emulator evidence cannot certify a device candidate.

On offline GBQA run WaveRunTouch.py to restore a streak and a cleared rune before the fourth shot. Use a separate fresh emulator with phone-routes/Precision.txt and Boss.txt for WaveContinueTouch.py. After earning two clears the loss fixture aims −17 degrees 13 times and +19 twice. For the control, change only the final aim to −17. Retain the win trace even though the loss fixture stops. Run `python3 -B Tools/ReviewWaveContinue.py WIN_TRACE LOSS_TRACE COLD_TRACE`. Compare all 14 inputs, last turn outcomes and wallet transitions. Never seed currency on a player device.

## GB-FINAL-01 reproduction
Start from a clean checkout, local licensed art, Unity 6000.3.28f1 and a new QA directory. Run the README gates. CheckPlay.sh --guest-apk usage and the merged dependency audit are in GOOGLE_PLAY_GAMES.md. The offline audit still rejects billing permissions. Run AuditNative.py with the two APKs and AAB, then VerifyDelivery.py with the archive and those three paths in offline, guest, bundle order.

For the additional Wave checks run from the project root, with Q set to a new Builds subdirectory and UNITY_EDITOR set.

```bash
python3 -B Tools/ProbeEndless.py "$Q/w1729" 1729 30
python3 -B Tools/ProbeEndless.py "$Q/w42" 42 60
python3 -B Tools/ProbeEndless.py "$Q/w2026" 2026 120
python3 -B Tools/ReviewWavePressure.py "$Q"
python3 -B Tools/WaveSkillStudy.py "$Q/study"
python3 -B Tools/WaveGroups.py "$Q"
```

WaveSkillStudy ends each stage at the result so subsequent stages can be measured after losses. No budgets or board data are edited. The constrained policy uses 5-degree directions and no swap or active spell. A child process exiting 1 must have a complete sequence with at least one confirmed defeat and no contact drift or exception. The parent fails incomplete sessions.

Use separate disposable GBQA API 35 AVDs with airplane mode on, Wi-Fi off and the system immersive tutorial dismissed. Install exactly one verified APK per AVD. Put the portrait Boss and Precision input files from PhoneModes.py into phone-routes under the corresponding variant directory. Run `bash Tools/GuestRegression.sh "$Q/offline" offline` and then `bash Tools/GuestRegression.sh "$Q/guest" guest`. Read each exit file. Run ReviewGuestModes.py against Q. Do not run Android batch Editors during ADB taps. Do not compare SwiftShader PSS directly to a phone. For fresh campaign interactions use RunProductAndroid.sh with portrait Wave fixtures. Preserve failed attempts separately.
