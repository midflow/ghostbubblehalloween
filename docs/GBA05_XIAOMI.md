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
