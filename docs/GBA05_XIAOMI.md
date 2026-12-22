# Xiaomi 14T • QA 12 • PARTIAL

Native 1220 × 2712, API 36, Guest ARM64 bcb6bf5a. Package com.midflow.ghostbubble.qa installed alongside both existing apps. No changes to Production. No live services. ActivityManager cold launch 314 ms, not a time-to-interactive result. Home PSS 225.47 MiB. Checked Home → map → Classic 1 → shot → Pause → Save & Home (Resume appeared). Rescue 4 via QA shortcut, Flame out, free Retry. A separate single post-Retry observation was 297.39 MiB.

Two calibration attempts stopped on image mismatch. Rescue 4 can have seven or eight Flame turns (ModeTactics.MaxFuse). The revised controller checks the HUD instead of a fixed board, waits briefly for transitions and requires the matching defeat panel before Retry. Never concatenate runs.

## Continuous segment 3
ADB lost transport during Retry 13. Device absent on recheck. No further input. Cause unknown, neither a confirmed application crash nor a crash-free result. The table excludes the incomplete cycle. Uptime checkpoints cover 278.19 s with 89 swipes and 12 full Retry cycles. Max observed event gap 4.88 s. Endurance 1200 s and 50 retries NOT MET.

|SurfaceFlinger present intervals|Seconds sampled|FPS|P50/P95/P99 ms|Max ms|>50 / >100 ms|
|---|---:|---:|---|---:|---|
|Shooting windows|179.965|60.23|16.589 / 16.959 / 24.899|33.185|0 / 0|
|Retry windows|25.374|59.16|16.590 / 24.850 / 24.996|66.894|9 / 0|

Sliding windows are deduplicated within each group. Capture overhead, unobserved intervals, menus and transitions preclude an all-session FPS claim. Retry windows may include frames directly before input. Sampled after each verified restart, PSS min/median/max 253.15 / 254.54 / 269.21 MiB. Under 250 MiB FAILED. Swap PSS increased 5.80 to 17.61 MiB. No leak conclusion. Thermal status 0, battery 38.9–39.6 °C. No engine profiler, sound, haptics, mixed-mode soak, ads or signed upgrade acceptance.

## Reproduce
Use an authorized dedicated 14T, QA APK from the handoff, English Classic theme, adb and Python 3 with Pillow. Extract 04_QA/Xiaomi from the ZIP and copy retry.png and defeat.png to Builds/G05/phone. Enter QA → Rescue 4 and leave the Flame gauge full. Use the current transport_id from adb devices -l and a fresh output folder. A lost transport ends the run. Revalidate the foreground manually before a new run. No automatic reconnect or background service.

```sh
python3 Tools/GBA05/xiaomi.py "$TRANSPORT_ID" Builds/G05/phone/new_run && python3 Tools/GBA05/phone_report.py Builds/G05/phone/new_run
```

Raw records use device uptime. Summary uses MiB, °C and ms. Completeness only describes the scripted workload. A valid complete run still needs performance and visual review. Do not alter device security settings.

## Run 4 • continuous endurance PASS • performance PARTIAL

After reconnect, cold activity launch 330 ms. Same installed QA 12. One fresh run on the physical Xiaomi 14T with the original 1220 × 2712 display. Rescue 4 via QA. No carry-over from segment 3. Android uptime 23838.22–25047.03 s, elapsed 1208.81 s. Same foreground activity and PID at all guards. Longest recorded event gap 4.95 s. Reached 50 at 1141.56 s, kept playing until both thresholds were met. Confirmed 53 Flame out dialogs, 53 Retry taps and 54 ready states including the initial board. 391 input swipes (33 × 7 and 20 × 8). No disconnect, process restart or visible hang during this workload. No independent system ANR audit. QA stopped after final capture. ADB still connected, no active controller.

|Present intervals|Samples|Seconds sampled|FPS|P50/P95/P99 ms|Max ms|>50 / >100 ms|
|---|---:|---:|---:|---|---:|---|
|Shooting windows|47,350|788.930|60.02|16.631 / 24.945 / 24.971|41.674|0 / 0|
|Retry windows|6,636|112.762|58.85|16.631 / 24.935 / 25.136|74.878|51 / 0|

One interval above 50 ms on each Retry except cycles 18 and 44. Investigate scene loading and UI reconstruction in a separate trace before attributing the cause. Continuous input scenario includes defeat screens, reloads and observation time. Frame statistics only describe sampled windows.

53 post-Retry PSS samples min/median/max 224.56 / 233.37 / 280.72 MiB. 9 samples above 250 MiB, all below 300 MiB. Strict 250 MiB target FAILED. PSS fell from 280.28 to 225.38 MiB while SwapPss rose from 0.17 to 54.00 MiB. The lower resident footprint does not establish a reduction in allocations or exclude a leak. Battery 40.3–41.3 °C, Android thermal status 0 throughout sampling. No live ad workload. No new mixed-mode or platform acceptance.

Use qa/GBA05_xiaomi_run4.csv and .json. The original GBA05_xiaomi_cycles.csv documents segment 3 only. Raw device uptime, frame windows and screenshots are in 04_QA/Xiaomi/run4 inside the private handoff.

## Run 7 • Rescue 4 defeat Retry PASS • Guest 49bcee9a
Repeated Android 14T workload at native 1220 × 2712, GLES3, version 12. Same hardware and sampling method as run 4. Added a QA-only log marker read after each Retry frame window. The result callback previously reloaded game via StartMode and Go. Settled Rescue losses now follow the in-place restart already used by Pause. The session, challenge rules, board occupancy, launcher, FX pool and HUD are rebuilt without discarding the scene. Keep scene initialization for wins, mode changes, other modes, moving boards and active boosts.

|Metric|Run 4 baseline|Run 7 changed|
|---|---:|---:|
|Seconds / retries / inputs|1208.81 / 53 / 391|1200.79 / 54 / 391|
|Retry cycles containing >50 ms|51|0|
|Retry intervals / sampled seconds|6636 / 112.762|6752 / 112.361|
|Retry FPS|58.85|60.09|
|Retry P50/P95/P99 ms|16.631 / 24.935 / 25.136|16.626 / 24.931 / 24.972|
|Retry maximum ms|74.878|33.202|
|Shooting FPS / maximum ms|60.02 / 41.674|60.06 / 58.162|
|Shooting intervals above 50 ms|0|1 (cycle 31 shot 5)|
|Post-Retry PSS min / median / peak MiB|224.56 / 233.37 / 280.72|220.66 / 225.86 / 273.65|

Each of 54 resets retained grid 7270 and returned sequence and score to zero, 15 shots, unassisted, full Flame (41 × 7, 13 × 8). Longest event gap 4.85 s. No recorded process exit or disconnect during run 7. QA stopped after the end screenshot. Battery 39.8–40.4 °C, thermal status 0. All post-Retry samples below 300 MiB, eight above 250 MiB, SwapPss rose 0.15 to 65.75 MiB. Do not infer allocation savings from declining PSS. No release SDK, mixed-mode, profile or system-wide ANR signoff.

Interrupted evidence kept separately. Run 5 stopped when closing Unity killed ADB (12 verified cycles). Run 6 lost frame data and the game was no longer foreground on inspection (25 cycles). Neither contributed to run 7. Run Unity gates before the phone session. In the reproduction command above add --capture-resets for this APK. Run python3 Tools/GBA05/retry_compare.py BASELINE_DIR NEW_DIR with run4 and run7 extracted from 04_QA/Xiaomi. Comparison rejects missing checkpoints, duplicate windows, changed grid IDs, invalid attempt state and Retry intervals over 50 ms. The finding is scoped to sampled Rescue 4 loss retries.
