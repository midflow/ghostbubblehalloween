# QA status

## GBA-07B · Guest

[Samsung previews, AVD casts and replay](artwork/GBA07B/RESULTS.md) · Six spell icons verified. No production changes.

## GBA-07A · Guest only

[Samsung and AVD results](artwork/GBA07A/REGRESSION.md) · A/B traces match. Nine one-unit edge differences in the strict circular check. Owner review pending.

## GBA-06D2 · Guest AVD

[Android Guest a8fe9aaa](artwork/GBA06D2/REGRESSION.md) · 220 fixture catches, five matching stage 7 replays and 50 Home theme switches. Samsung SM-G998B completed 50 Rescue Retry cycles. Five themes recorded. Sub-2-pixel cup alignment remains unverified.

## GBA-06D1 · PARTIAL

Unity verified 258 fixed-cadence shots, six variable runs and seven saved wins. AVD covered 50 Home switches and seven cup captures. Xiaomi endurance NOT_RUN. [Evidence](artwork/GBA06D1/REGRESSION.md)

[Relaunch checks](relaunch/REPORT.md) supersede historical identity and artwork status. Clean Unity SDK integration, 53 Python tests, campaign, challenges, emulator offline launch, board continuity and 16 KB smoke passed. No live sandbox or physical performance claim.

## Historical baseline

[Closure matrix](ACCEPTANCE_MATRIX.md) · 150 Unity routes, 75 mode routes, 60 wave advances, 120 timed/clear cases and 48 Python tests. Historical Android data only. Physical and commerce gates remain open.

## Earlier QA

## GB-FINAL-06 • dfa9da6 • COMPLETE_WITH_ENGINEERING_BLOCKERS
[Final Guest results](FINAL06_MEMORY.md#final-xiaomi-verification) • Memory FAIL, endurance INCOMPLETE, 34 focused tests and APK audit passed. Save archive unchanged.
Guest 6e7182e • Repeat recorded 10 complete windows and 27 full Restart cycles before interruption. [Measurements](FINAL06_MEMORY.md#guest-repeat-after-focus-check). 20-minute gate still open.
6e7182e • 11 matched full-art device runs, 34 focused tests, 3/3 Rescue 17 shots. New 20-minute gate interrupted. Play connected without prices. [Evidence](FINAL06_MEMORY.md#native-and-sdk-cost-with-full-ui).
ca42574 • Nine offline gates passed. Guest integration checks offline only. [Physical run](FINAL06_MEMORY.md#playable-compact-guest-on-xiaomi) passed replay and frame checks, failed the 250 MiB gate. Full-art Release and ads under load NOT_RUN.
Xiaomi physical controls • 12 completed launches. Native GLES Release 286.09 and 287.07 MiB. [Results](FINAL06_MEMORY.md#xiaomi-14t--matched-physical-controls--2026-12-18) supersede the earlier device access blocker. Full visual Release and sustained RAM remain open.
Memory investigation 64d710f • GBQA OpenGL ES 3 control and reverse pair PASS on board parity. Vulkan initialization FAILED on GBQA. Physical Release median and 250 MiB gate unverified. See [control measurements](FINAL06_MEMORY.md#development-versus-non-development--control-64d710f).

| Acceptance gate | Evidence | Status |
| --- | --- | --- |
| Source, assets, manifest, packages, edit, play, campaign, Android, APK audit | Unity 6000.3.28f1 offline QA, 99 original boards, separate Guest integration and QA signer checks | PASS |
| Android offline and Guest development packages | ARM64 APKs and offline development AAB, native LOAD alignment | PASS |
| Replay and object retention | GBQA 51 single-shot Rescue 1 restarts, stable particles. Xiaomi Rescue 17 matched 84 shots in 11 full minutes | PASS within sample |
| Physical 20 minutes / 50 restarts / full FPS and stability | Separate interruptions including foreground loss, manual use, stop on request. No stitching | BLOCKED |
| Physical median ≤250 MiB | Guest 316.62 MiB at 720 in longest complete windows | FAILED |
| Survival, Wave, Boss, Precision, spells, resume and localization | Guest GBQA profile, six records groups, EN phone and VI tall shop, flood defeat, Wave transition and restore, Boss victory. Offline GBQA added parity of even and odd rows, earned spells, debit after relaunch | PASS scripted cases |
| Flame HUD, difficulty, haptics, audio, art rights, all prior PRODUCT and FINAL acceptance | Existing human and device assessment remains open. Opening Wave and checkpoint tests do not prove the full curve | NOT_RUN for full acceptance |
| SDK policy and reward | GBQA UMP eligible, banner released, full-screen closed, ten consecutive preview recoveries. Separate daily +15 retained once, disabled after relaunch | PASS samples |
| Rewarded ≤500 MiB, recovery ≤30 MiB and retained graphics on Xiaomi, combined SDK cost | Software renderer cannot validate these targets | BLOCKED |
| Play prices | Guest emulator reported all four unfetched. No checkout or fabricated prices | BLOCKED |
| Orders, PGS, cloud and owner mapping | Offline tests only. 36 + 6 production IDs unverified. Missing private inputs | BLOCKED |
| Low-memory hardware and commercial release | No device or release authorization | NOT_RUN |

See [measurements](FINAL06_MEMORY.md) and [owner checklist](PLAY_CONSOLE_OWNER_CHECKLIST.md). GBQA absolute swap and proportional swap are distinct. The first three mode probes failed on the alternate Android label. After the parser fix all five Guest and seven offline checks exited zero. The initial Editor exit 132 remains historical. The fixed runtime passed the entire offline gate.

# GB-FINAL-05 • Guest runtime a8bf279 • BLOCKED

Xiaomi 2406APNFAG, API 36. Installed ARM64 Guest SHA-256 28163b8a493428834cf25db6ed57093a559a403d510ef3c633b250212123f0cc matched the 64,356,243-byte APK. Same QA signer. Two build warnings. ProgramChecks, 40 guide reinitializations, simulated order checks, 20 focused Python cases, 99-board structural checks, manifest, ZIP and ELF alignment passed.

### Physical store and sample ads

Native 1220×2712. Guest connected to Google Play. All four prices unavailable. Profile showed unconfigured Games. Test banner released before interstitial request. One isolated video reward. Cold launch retained Rescue 17 and the original balance. All three guest files matched byte-for-byte. The first session validator failed after old logcat entries rotated out. Capturing immediately at stage selection fixed the missing evidence. No checkout, live order, PGS authentication or remote sync. Private sandbox inputs remain outstanding.

| Format in order | Pre-tap median PSS | Max sampled PSS | Graphics at PSS peak | Graphics increase |
|---|---:|---:|---:|---:|
| Banner | 324.03 | 402.95 | 105.38 | 10.12 |
| Interstitial | 403.48 | 504.67 | 196.22 | 89.72 |
| Rewarded preview | 443.56 | 746.44 | 420.45 | 283.30 |

MiB, one foreground process, about 1 Hz. Use MeasureGuestMemory.py for banner.csv, full.csv and video.csv. Tap after three seconds. CheckGuestSession.py now validates the three traces together when present. The video point sample was 534.04 MiB and missed the 13.293 s spike. After opt-out PSS was 455.66 MiB. No attribution to a specific graphics buffer without a graphics trace.

### Restart investigation

Before the fix, efe8c7c completed 16 windows and 93 matched shots before foreground loss. Unity allocated memory increased by 8.19 MiB. Each vertical restart retained the game transform and appended two wall guides. Reusing the guides removed this duplication. Further allocation growth persists.

On a8bf279, 720×1601 render override, Rescue 17 seed 1729, the first capture stopped after four windows. The second lost foreground after 38 cycles and 78 of 80 samples. Its 19 complete windows covered 110 verified shots in 1,144.02 seconds at 59.97 FPS. P95 16.70 ms. One 191.34 ms interval at 881.766 seconds. PSS median 326.77 MiB, max 338.44 MiB, all samples over budget. Unity allocated memory climbed 45.96 → 55.78 MiB across 34 samples. Reserved and texture counters stayed flat. Capture native allocations and renderer counts across repeated restarts. Keep each interrupted run separate.

USB later disconnected. Continuous 20-minute acceptance remains blocked. No RC.

# GB-FINAL-04 • Guest runtime efe8c7c • BLOCKED

Unity 6000.3.28f1 ARM64 development APK 64,356,243 bytes, SHA-256 960a207f2edae5413ff0b2f25ad42d5a4fe4b87ae8e4ea3c01983dd2857486e9. Installed digest matched on both targets. Same QA certificate as 722ccdd. Four build warnings. Guest manifest, dependencies, 16 KiB ZIP and ELF alignment, ProgramChecks, price provenance, simulated orders, 99-board structural check and 18 focused Python cases passed. Initial broad unittest discovery attempted three CLI-only validators without their required fixtures. Those device and cadence checks do not count as passes.

- Xiaomi API 36, 720×1601 render override for this launch. In-place update loaded the prior Guest revision and Rescue 17 unlock. Probe and repeated Pause → Restart, seed 1729, cells 39/37/28, final CDBA9D4A. Seven complete windows, 39 shots, 422.43 seconds, 60.13 FPS, P95 16.66 ms, max 33.38 ms. The frame ring lost overlap during minute eight. The app was in the background on inspection. The driver stopped and USB later disconnected. Exit 1. No continuous 20-minute or post-test cold-restore pass. Do not splice captures.
- All 29 physical TOTAL PSS samples exceeded 250 MiB, median 324.54, max 328.23. No ads requested in this run. Recheck ad loads and session stability on the phone before drawing conclusions about physical gains.
- Disposable GBQA API 35, sample banner visible, released before explicit interstitial request, shown and dismissed, one rewarded preview callback for one isolated ticket. Shop remained at zero. Airplane mode gave four unavailable prices and offline video feedback with no second reward. Real catalog access, account switching, checkout, refunds and remote sync remain unverified. Guest omits Games auto-init and checkout.
- Private sandbox preflight exited 1 after signature verification. Missing linked client fingerprint, Games project and resource mapping, tester-region product export. See [external checklist](RELEASE_CHECKLIST.md).

### Banner comparison on GBQA

Install in place, cold launch, Shop → Test ads, 1080×2400, SwiftShader. Use MeasureGuestMemory.py with --gbqa --seconds 24. Enable at about three seconds. Each installed digest matched. Base is median of first three samples, tail is median of last eight. Values in MiB.

| Build in run order | Base | Max sampled | Rise | Tail |
|---|---:|---:|---:|---:|
| 722ccdd | 202.28 | 258.34 | 56.06 | 257.33 |
| efe8c7c | 190.24 | 243.96 | 53.72 | 240.65 |
| efe8c7c | 190.27 | 242.90 | 52.63 | 240.99 |
| 722ccdd | 202.77 | 261.42 | 58.64 | 257.37 |

Lower observed growth in both pairs. Native library sizes and pre-ad baselines differ. Graphics reported zero on this emulator. Do not attribute the entire peak difference to ad sequencing or apply it to the physical gate.

# GB-FINAL-03 • Guest runtime 722ccdd • COMPLETE_WITH_BLOCKERS

Physical Xiaomi 2406APNFAG, Android API 36, 1220×2712, Wi-Fi, sideloaded development APK. SHA-256 05be94db7bd90c56ba625cd9a6fe2bec50aac04e5af3ce77e93aaa21a77d1ecf, 80,749,118 bytes matched installed base. Same QA signer. Five build warnings including legacy icons. Fixed cross-assembly visibility after first compile error. ProgramChecks, integration checks, price provenance, three local resource tests and Guest audit passed.

- Banner seen. Interstitial preview shown and dismissed. Rewarded preview earned a real sample callback. Duplicate delivery to the in-memory test ledger yielded one ticket. No grant to player wallet. Samples turned off. In-game interstitial frequency and persistent video fulfillment NOT_RUN.
- GooglePlay selected and connected. Four SKUs unavailable instead of previous fallback $0.01. Account eligibility, store publication and sandbox catalog require Play-side verification. No checkout, charge or live reconciliation. PGS unconfigured, guest records and local achievements checked. No login, cloud save or remote score claim.
- Cold relaunch retained Rescue 17/30. Both guest generations and guard byte-identical before and after. Three Rescue shots, seed 42. SurfaceFlinger recorded 864 frames over 14.33 seconds, 60.23 FPS, P95 16.68 ms, max 24.92 ms. No 20-minute acceptance claim.
- PSS in MiB at menu 333.20, after price request 337.95, with banner 415.97, rewarded screen 535.65, after close 429.06, profile after opt-out 443.05. After a cold restart and three shots 382.25. No causal attribution from point samples. Memory gate failed. Compare a fresh no-SDK process at matching resolution and separate graphics, WebView and swap before tuning.
- Run Tools/PlayIntegration/CheckGuestSession.py on the local capture folder. Inspect screenshots independently. No player files, device identifiers, payment details or raw logcat in the evidence archive.

# GB-FINAL-02 • runtime 68aa5cea • COMPLETE_WITH_BLOCKERS

Unity 6000.3.28f1. All nine Run-QA gates returned zero. No changes to Player Settings, signing configuration, campaign XML or shot budgets. APK sizes and SHA-256 below. Guest and offline are alternate QA installs with the same package.

| Build | Bytes | SHA-256 |
|---|---:|---|
| Offline APK | 63453615 | 9d38107ab0ca5375308993b65f704d37dd99635a596aaedea741dd35beba705b |
| SDK Guest APK | 64356149 | d898a8f48cb04f9c1bcca721c1f45d66b571300a826c29adcdafaaab476a1eca |
| Internal offline development AAB | 40182347 | 5146f09ac7a3a5257c706cc1a48774ce5be1a80609138a286f998a0a90bba2ae |

- On 4cb9917, replays matched 150 campaign routes (935 shots including isolated drafts), 120 Time Attack and Clear All schedules (933 shots, three seeds) and 60 Wave terminals (1729). Paired offline/Guest device traces matched 6 Survival, 4 Wave and 3 Boss shots and scores. First emulator attempts included an ADB disconnect and a missing swap field. Both were rerun on fresh API 35 emulators. PSS at entry was 175–179 MiB offline and 211–222 MiB Guest. Graphics reported zero. Physical 20-minute 60 FPS and 250 MiB gates remain unverified.
- Follow-up builds changed Survival recovery and presentation. Both 4cb9917 Android variants logged GB_RESULT before GB_FEED_LANDED. CheckPresentation rejects that order. Under 8b571c28, a seed 1729 three-shot cut scored 2770 on both APKs. Three catches (150, 550, 150) preceded a timed roof retaining 34 and adding 11, hash 370A5060. Reproduce with Tools/SurvivalCutTouch.py on fresh GBQA 720×1280 or pass cut.txt for trace verification. The earlier odd and even cold restores passed. The 8b571c28 offline odd restore matched B4E09815, ammo and tick progression.
- Guest Android cold Wave resume reached 3720 and advanced once. Turn three showed +500 and +100. All five finite mode selectors rejected locked stage two. Shop, demo opt-in/out, offline video and price queries were exercised. Prior tall Vietnamese profile/shop and standard English screens were inspected. The HUD overlap seen on 8b571c28 led to a roof fade and lower cup numbers in 68aa5cea. Check additional aspect ratios on physical devices.
- Guest DEX, demo application ID, permissions, version graph, QA certificate and ARM64 alignment verified. Guest reported two build warnings. Review the raw build log before release. No live ad delivery, purchase, authentication or cloud result. See [release checklist](RELEASE_CHECKLIST.md). No release authority.

- On the first Guest flood test, a drag did not launch around a timer feed. The harness checks for a roof event and absence of ammo consumption before re-aiming. The rerun exposed a real recovery defect on 8b571c28 (171 to 209, only 38 ticks). Version 68aa5cea starts the minimum interval at insertion, including restored queues. Repeat with Tools/PressureTouch.py BASE Survival-flood and Tools/TestPresentation.py on the captured trace.
- Both final API 35 builds showed six launches, six rows, four slides, overflow hash 317F9BBD and no shot during a slide. The timer after the first pair fired at 183→226 offline and 178→218 Guest. The first defeat modal followed the last landing by 358 and 339 ms respectively. Both three-shot cuts again produced all three catches before insertion. The offline cold save restored C4C85542 on an odd row. Six corrupted traces rejected. No live ads or payment initiated.

# GB-FINAL-01 • 83f705ce • COMPLETE_WITH_ENGINEERING_BLOCKERS
Unity 6000.3.28f1. Offline gates source, assets, manifest, packages, edit, play, campaign, Android and APK audit exited 0. No campaign budget or original XML changes. The separate Guest build succeeded with 121 warnings including obsolete APIs. No claims about live services.

- 150 frozen routes (935 shots, 51 drafts only in the disposable project), 120 timed/clear routes (933 shots, three seeds), 87 pinned contacts on the seven problem levels. Fixed replay 41/32 across 30/60/120 FPS matched 258 shots. Variable cadence matched 86. Cast fixtures proved 6 singles and 21 pairs with live impacts and controlled inventory.
- Wave Run continuous 60 waves per seed at 1729/30, 42/60, 2026/120, 1,039 shots. Limited policy 28/30, 30/30 and 24/30 respectively. Eight budget losses. Independent stages differ from continuous play. No player win-rate inference. See FINAL_WAVES.csv for first-cycle timings including defeats. All first 15 cleared even with 5-degree aim and no swaps or casts. Validate early difficulty with people.
- API 35 GBQA, offline vs integrated Guest. Same shots and scores on Survival (9), Wave (4), Boss (3). Both Survival runs had 10 insertions and overflow. Tick 434 vs 437 with real-time taps. Offline odd and even row cold recovery, Wave bonus recovery, Precision and Boss first clears and Pumpkin debit after restart all passed. Guest EN 720×1280 and VI 720×1600 visited all six achievement groups and unavailable prices. PSS at entry increased 27.99, 35.86 and 28.99 MiB respectively, one sample each on separate SwiftShader AVDs. Graphics reported zero, so this cannot validate device memory.
- Offline campaign EN/VI × both heights, four level 1 wins, 26 shots across campaign and practice, coins 65/0/0/0. The older captured device session failed current budget checks because the streak reward did not exist. Fresh session passed nine log mutations and five invalid summary checks. Temporary shell edit after six valid offline subprocesses produced a spurious tall exit 127. Use GuestRegression.sh for fixed runs. The first Album interaction script tapped between Shop and Back. After correcting the target, the focused interaction run verified Music, Sound, Haptic, Reduced Motion, cold load, pause settings and Home/Resume. Offline tall Vietnamese profile also passed.
- Xiaomi 14T verified upgrade of the offline QA APK, identical saved files immediately after install. 720×1601 Rescue 17, same three shot events as 6daa0000. 852 frames over 14.14 s, 60.18 FPS, P95 16.65 ms, peak interval 24.92 ms. Thermal status 0 before/after. A subsequent pause tap landed as shot four outside measurement. No further device control after leaving game. No new 20-minute soak. PSS at load 318.97 → 319.83 MiB, after shots 305.40 → 321.84 MiB. Graphics at that instant 80.04 → 94.77 MiB. Texture bytes unchanged. BoardAllocationProbe per warmed 781-cell traversal 27,040 → 7,432 bytes normal and 46,648 → 7,432 shifted over 500 boards each, same hashes. Memory acceptance failed. Keep native default, measure live buffers at matched intervals on physical low-end hardware.
- API 36 ARM64, ELF alignment checked in both APKs and the development AAB. Package and QA certificate unchanged. Live 16 KB compatibility, linked accounts, cloud sync, billing, signing recovery and commercial asset clearance remain open.

# Android endurance and Wave recovery · 6daa0000 · 2026-12-17

Unity 6000.3.28f1, nine local gates, internal development bundle, APK signature, installed digest and pre/post-install private profile comparison passed. No production release. APK SHA-256 `80c69582746dadb19e56d1641143b079af2875a21f80746dad6e30a675e304e0`.

Xiaomi 14T, Rescue 17 seed 1729, physical 1220×2712, game 720×1601. Two earlier attempts interrupted by loss of foreground were discarded. Long run independently checked using ReviewRescueSoak. Every minute had gameplay. 115 shots, 72,517 display intervals over 1,205.09 s. 60.17 FPS (minute averages 60.11–60.25), P95 16.66 ms. One 66.37 ms interval at +836.045 s, cause unverified. Full driver trace including probe and tail matched all 120 shot records through 39 Pause restarts. Previous be147e3 at the same width had 39 intervals over 50 ms. No claim of universal smoothness.

Three matched Rescue shots on this build, native vs 720. Graphics 121.04 vs 80.04 MiB, PSS 351.07 vs 305.40 MiB after ~14 s. Input projection differed slightly, all other shot fields matched.

Memory gate FAILED. 80 PSS samples, min/median/peak 272.75/277.03/304.33 MiB. Prior 720 endurance median 273.62. Comparing against native three-minute measurements would overstate savings. Five-minute PSS medians 287.94, 274.61, 276.45, 278.16. Graphics stable at 84.18–84.52. Swap PSS rose from 19.80 to 89.22 between first and last windows. No isolated leak identified. A separate .NET 6 allocation probe of 500 board builds and full matches per parity showed 112,928 → 27,040 and 218,424 → 46,648 bytes per board with unchanged order. These are temporary allocations.

GBQA verified Graphics 1080 → 720 → 900 → 1080 after cold launches, Survival overflow after 10 rows and both staggered cold resumes. Wave cleared after a three-hit streak and cold restore. Seed 1729 cleared 60 Unity waves on 30 layouts. Four attempts to find a losing route won first. After 14 identical shots, cell 68 won and 64 lost with zero ammo. A single earned 30-coin Continue restored 3 shots and the exact board after relaunch. Turn 16 won. Separate earned spell, cancel and cold debit also passed. No live transactions.

# Roof continuity and Wave Run · cd13484a · 2026-12-17

Unity 6000.3.28f1 local nine gates and internal bundle exited 0 after fixing two pre-import compile failures. APK SHA-256 `f780fac01625b55d6b3cf3d037bb3a5f96aacb4819ea7a854c8328e72b089688`. Same QA certificate. Private generations and preferences compared equal immediately after in-place update.

* Survival, nine shots per device. Xiaomi 14T reached line at tick 717 after 12 rows. GBQA reached line at tick 405 after 10 rows. Each row added 11, preserved moving sprites and colors, and left zero logical floaters. Both runs included four dry pairs. GBQA cold restore retained F4A670BB after one row and A47B2270 after two. No exhaustive seed or legacy migration claim.
* Wave Run, seed 1729. Unity passed 60 waves across 30 layouts twice. Initial parser wrongly expected a hit log after terminal win. Corrected and rechecked original trace including budget. GBQA earned the extra shot on turn three and advanced on four. Separate offline test earned 15+15 coins from Precision and Boss, cancelled then confirmed Pumpkin, cast it and verified a single 30 coin charge across relaunch. Wave loss Continue on device and external providers remain unverified.
* Native Rescue 17, 1220×2712. Texture bytes 29,228,172 → 23,074,924. PSS median 337.64 → 332.52 MiB, peak 336.80, zero of 12 samples below 250. Graphics median 124.01 and Private Other 82.41 MiB. No causal attribution from PSS alone. 180.44 s at 60.15 FPS, P95 16.72 ms, max 33.24 ms. Four full restarts, then driver exited 1 on missing shot record after pressure seq 2. Only 13 shot records vs 17 previously. Repeat interrupted after two cycles and next attempt stopped on foreground guard. One selection attempt showed Rescue 17 but lacked the required tap log. Kept the guard.
* Fresh retest completed six Pause restarts, 21/21 identical shots including tail. 16 shots in 180.37 s, 60.19 FPS, P95 16.70 ms, max 33.33 ms, none over 50 ms. PSS median 341.42 MiB, peak 344.68, Graphics 126.18 and Private Other 86.85 MiB. No samples below 250. This median exceeds the prior build by 3.78 MiB despite fewer Unity texture bytes. The earlier missing event remains unexplained. No 20-minute retest or RC signoff.

# Restart and Survival · d9a96114 · 2026-12-17

Unity 6000.3.28f1 Run-QA (nine gates), internal bundle, GBQA flood and cold resume all exited 0. A separate earlier pre-import process exited 132 at shutdown. Package and QA certificate unchanged, saved generations and preferences identical across install. APK SHA-256 `35e92f16d8010ca91b077349bad2e09e47e000149b0fcc22465219231fae8531`.

Xiaomi 14T Rescue 17, seed 1729. First three active minutes per capture, 17 shots per window. Six complete restarts per driver including its tail. Initial triple and six repeats matched all 21 cells and hashes per surface. Physical navigation included Modes, stage selection, Pause, Settings, Home and Album. No owner Survival checkpoint was used.

| Surface and previous runtime | FPS | P95 / max ms | >50 ms before → after | Median PSS before → after MiB |
|---|---:|---:|---:|---:|
| Native 1220×2712 d3801ce3 | 60.18 | 16.71 / 33.24 | 6 → 0 | 386.25 → 337.64 |
| 720×1601 be147e32 | 60.16 | 16.69 / 33.17 | 6 → 0 | 287.23 → 301.11 |

All 24 periodic samples missed budget. Different builds, swap and code residency limit attribution. No new full 20-minute result. In-flight and unstable restarts retain the scene reload fallback.

Offline GBQA 720×1280 verified 17 shots, six full feeds, two cuts and wave 9 overflow. The first pair at tick 161 added 22 cells. Next timed drop at tick 201. Another session restored hash A3A16325 at two rows, next color and cursor matched. Vietnamese 720×1600 settings, Modes, Rescue and Back exercised on the emulator. Not a hardware Survival pass.

# Xiaomi 14T · paired Android measurements · 2026-12-17

Two uninterrupted Rescue 17 sessions, seed 1729, same Android 16 phone. Normal USB swipes, Pause and free Restart. No forced result. Timing from SurfaceFlinger and [Android meminfo](https://developer.android.com/tools/dumpsys). Each run has 20 active one-minute windows and 80 PSS samples. Independent frame and shot review exited 0 on both. Memory gate FAILED on both.

| Runtime / game surface | Seconds | Shots | Mean FPS | Minute FPS | P95 / max ms | PSS min / median / max MiB |
|---|---:|---:|---:|---:|---:|---:|
| d3801ce3 / 1220×2712 | 1204.12 | 116 | 59.95 | 59.87–60.00 | 16.71 / 91.44 | 348.61 / 360.27 / 387.24 |
| be147e3 / 720×1601 | 1205.25 | 115 | 59.91 | 59.84–59.95 | 16.71 / 91.53 | 271.54 / 273.62 / 288.84 |

Both include 39 intervals above 50 ms. In the second run all 39 ended 68–88 ms before a GB_LAUNCH event. Matched 126 consecutive SurfaceFlinger timestamps to align elapsed time with Android monotonic event markers. This localizes stalls to the restart transition without identifying the specific main-thread cost. Temperature status 0 at sampled points. The long runs differ in both runtime and resolution. Do not attribute the difference to texture compression alone.

## Same APK comparisons · be147e3

Run Tools/CompareAndroidRender.py ROOT after placing MeasureAndroidPlay outputs in native, 900, 720 and optional control subdirectories. Physical display stays 1220×2712. Samples after the same three shots (14–15 seconds each), identical non-aim fields, max absolute aim coordinate difference 0.001286, cells 39/37/28 and end hash CDBA9D4A. All measured PSS values below are in MiB.

| Width | FPS | PSS after shooting | Graphics | Code | Swap PSS |
|---|---:|---:|---:|---:|---:|
| 1220 | 60.04 | 338.69 | 139.70 | 29.84 | 22.12 |
| 900 | 60.03 | 326.47 | 116.74 | 48.11 | 0.08 |
| 720 | 60.07 | 287.86 | 83.37 | 43.59 | 0.08 |
| 1220 repeat | 60.09 | 367.54 | 138.15 | 71.71 | 0.08 |

Do not add the categories together. Code residency and swap varied. Smaller render surfaces reduce graphics memory but none met budget. Preserve native sharpness pending a broader device comparison. The 900 and latest native samples are short probes only. No long coverage outside Rescue. After each soak progress, currency, boosts and existing Survival checkpoint compared equal.

The Editor and APK showed two backgrounds and the logo were RGBA32 despite ETC2 settings. ASTC 4×4 retained dimensions. Unity texture bytes on the phone dropped from 21,719,075 to 13,000,931 in menu and from 34,205,356 to 29,490,316 in game. Original art and GUIDs unchanged. Test non-ASTC devices before release. Standalone Editor import and isolated format probe exited 132 during Mono shutdown. Subsequent complete Unity QA, APK audit, Development AAB and seven Python tests exited 0.

# Android texture and soak gate · runtime d3801ce3

Fresh Unity Edit, Play, 99-board campaign validation, APK build, binary audit and internal AAB exited 0. The initial Edit attempt failed at Mono shutdown with exit 132 after ProgramChecks. Unity build logs for 20 ETC2 sprites total 4,468.9 KiB versus 17,790 KiB previously. The full group would save 13.02 MiB of texture payload if resident together. Initial device attempt had no ADB connection. See the subsequent physical results below. The 250 MiB target and sustained 60 FPS remain open.

## Xiaomi 14T follow-up · d3801ce3
Same QA certificate, installed digest dc37b97528a229004573d0272d0aea6c8a7fa2c47eedbcfc3423076a72dfe8e4. Private profile generations and prefs identical immediately after installation. Post-soak profile check unavailable. Initial menu taps before initialization did not open Rescue. The screen guard stopped before shooting. After menu load the matched run achieved 59.89 FPS, P95 16.72 ms, PSS 332.96 MiB after three shots. Matched all three complete SHOT records from 6500bc36.

Continuous capture used normal Pause → Restart → confirm and three real input swipes each cycle, seed 1729, 1220×2712. The two complete windows had 5 and 6 shots, FPS 59.94/59.95, P95 16.74 ms in both, maxima 66.60/74.84 ms. Four intervals exceeded 50 ms. Nine 15-second samples through 135 s ranged 338.42–340.23 MiB PSS, median 339.85 MiB. Median Graphics 125.38 MiB, Private Other 111.49 MiB. Texture counter ~32.7 MiB. These metrics overlap. Do not add them or attribute the full PSS difference to ETC2.

ADB returned no devices and macOS no longer listed the phone. Monitor exited 1 and its driver was stopped (143) after four completed restarts. Review rejected partial trace. 20-minute result BLOCKED. Render cap comparisons and final thermal sample NOT_RUN. Keep the original APK for controlled comparison.

## Physical soak
Use a dedicated unlocked QA phone, check the exact installed APK and current save first. Compare native with Development-only Unity arguments -qaRender900 and -qaRender720 in separate launches using the same seed. They cap the short portrait side without changing device settings. Check actual GB_PERF dimensions, touch mapping, legibility, safe area, wall aim, shot hashes and graphics PSS before considering a change to the default. Keep native for the acceptance run.

For repeatable English-only Rescue stress on a dedicated 1220×2712 device, launch the QA build with -campaignSeed 1729, wait for menu readiness and select Rescue 17. Run `python3 -B Tools/MeasureAndroidPlay.py Builds/initial --rescue-three-shots`. Confirm the three shot hashes and screen before continuing. Start the observer below, then within four seconds start `python3 -B Tools/RescueSoak.py --seconds 1215` in a separate terminal. Do not touch the device during automated input. Stop both tools on failure. Run `python3 -B Tools/ReviewRescueSoak.py Builds/soak-native` only for this repeated sequence. The tool checks 20 minutes, ordered frame and shot data and memory cadence. It reports budget misses separately. A new run needs a new folder.

Run `python3 -B Tools/MeasureAndroidPlay.py Builds/soak-native --observe-minutes 20` with ANDROID_HOME set and game foreground. The observer sends no input. Play continuously through Rescue, pressure, matching, detached groups and VFX. Retain failed captures. Separate pause, background and restart tests from uninterrupted timing. Require a shot each minute as a minimum activity check. Review every minute of SurfaceFlinger intervals and shots, 15-second PSS samples, swap, Unity texture and heap totals. Check worst intervals and thermal drift separately. Do not use a short or idle run as acceptance. The Python test suite uses simulated data only.

# Android performance · runtime 6500bc36

One Android 16 phone, 1220×2712, 4 KB pages, QA Development ARM64. Update in place, same certificate, installed APK digest matched. Both guest files and PlayerPrefs were identical immediately after installation. Latest valid profile fields compared equal after play, including the previous Survival checkpoint. No forced outcome or purchase.

| Rescue 17 · seed 1729 | Prior QA | 6500bc36 |
|---|---:|---:|
| Frames / seconds | 428 / 14.18 | 870 / 14.42 |
| Display FPS | 30.12 | 60.24 |
| P95 / max interval, ms | 33.26 / 41.48 | 16.67 / 24.92 |
| Selection PSS KiB | 324911 | 337449 |
| Loaded PSS KiB | 411637 | 395608 |
| After shots PSS KiB | 400947 | 397144 |
| After shots Graphics KiB | 155586 | 160830 |
| After shots Swap PSS KiB | 94 | 93 |

SurfaceFlinger presentation timestamps and dumpsys meminfo. Three USB swipes produced identical SHOT records, including aim, cells 39/37/28 and final CDBA9D4A. Pressure ticks differed slightly with wall time. The old launch status capture failed, so no startup comparison. Separate seed 42 reached 60.28 FPS and is excluded from the matched comparison. Ten subsequent samples after seed 1729 yielded median 386.05 MiB. An additional idle sample on that board several minutes later measured 60.31 FPS over 14.28 seconds and 380851 KiB PSS at end. Memory budget missed. Scene allocation, OS buffer counts and code residency vary. This short run cannot isolate compression savings or establish sustained FPS.

Use Tools/MeasureAndroidPlay.py with a fresh Rescue 17 selection on this resolution only, --rescue-three-shots and separate output directories. Compare offline with python3 Tools/MeasureAndroidPlay.py OLD --compare-with NEW. Do not use on a live player session. The selection guard was hardened after capture and tested offline.

Initial standalone Editor shutdown failed (132). Fresh source, assets, manifest, packages, Edit, Play, campaign smoke, 99-board structural validation, Android build and APK audit exited 0. One build warning. No 16 KB runtime, long thermal run or real Play transaction.

# PRODUCT-23 · physical upgrade and combined regression · runtime 95caa911

A signed QA-to-QA in-place update from PRODUCT-15 on one Android 16 phone (1220×2712, 4 KB pages) preserved both save generations and PlayerPrefs byte-for-byte before first launch. Two cold launches selected the same unlocked Rescue stage. Campaign, stars, wallet and Survival checkpoint compared equal. No personal play session or live spending tested. This does not validate a Production update.

Activity Manager measured 630/497 ms, not time to interactive. Ten foreground Rescue selection samples on the Development build yielded median 321.55 MiB PSS, range 321.43–327.65 MiB, Graphics roughly 109 MiB. Memory target missed. No thermal or frame-time acceptance.

After an interrupted attempt, a fresh offline API 35 GBQA run of RunProductAndroid.sh --rescue-restart exited 0 in one pass. Six cold checks, coin and ticket Continue, replay rewards, 17 Survival launches, line defeat, Vietnamese Home and cold restore (BEBF59C0, two rows, tick 360 → 445) passed. No runtime differences from 95caa911.

CheckPlay.sh exited 0 in a fresh host (Unity IAP 5.6.2, PGS 2.3.0). Offline fixtures covered 36 unlocks, six score boards, account cancellation, order journal recovery, duplicates, refunds, stale disk rejection and daily rollover. A synthetic 5.3 KB profile in the desktop Editor measured P95 load 0.212 ms, ordinary save 1.481 ms, critical save 2.019 ms (100 samples each after five warmups). No device I/O or live Play acceptance implied.

# PRODUCT-17/20/23 · 95caa911 · Rescue and wallet restart QA

- Unity 6000.3.28f1, Android GBQA API 35, 720×1280 offline. QA APK 63,939,699 bytes, SHA-256 `b4e8807d1e26100d8e7e08aa317f8aefd3a6e02c0615d94907f6d69b8b02a478`. Development AAB 49,951,949 bytes. Source, inventory, manifest, packages, Edit, Play smoke, campaign, APK, audit and bundle exited 0. Independent replay matched 153 inputs twice across seven boards at seed 1729. Replay equality includes losses.
- Before the fix, temporarily withholding the newest slot after Rescue 1 returned 1/30 in an isolated test. After the fix the mirror returned 2/30 and 15 coins. Old writer refused. Earlier Android logs lacked revision observations so the original cause remains unconfirmed. No actual player saves manipulated.
- Six cold checks with normal UI input, including opening the default unlocked board. English Rescue 2 revision 1 and Vietnamese replay revision 3 both had three stars on stage 1 and 15 coins. Stage 2 and 3 first clears reached 45. After 30-coin relief revision 8 had 15. Boss earned 15. Revisions 9 and 10 went from 30 coins to one ticket. A second tap at zero funds did not mint another ticket. After ticket relief revision 13 loaded Rescue 4 with no coins, no tickets, two assists, no reservation. Both Flame refills drained again on the next shot. Independent log checks rejected a decreased revision, wrong stage, extra ticket, extra coins and pending debit.
- Survival reached the danger line after 17 launches with reserve and shot colors intact. Raw logcat prefixes and the Vietnamese Home label caused two harness failures. Verified both filtered and raw inputs, ran flood again, checked the recorded Trang chủ tap, then continued from that exact checkpoint after emulator restart. Hash 13425805, two rows, tick 360 → 441, cursor and colors matched. The full combined wrapper was not rerun from scratch.
- Unity fixtures tested coin and ticket recovery before confirmation and no refund after confirmation. Physical power loss, I/O overhead on slower hardware, real Play services, full UX and release rights still require validation. No real-money operations.

# PRODUCT-16–23 · c899c4c6 · internal Development QA

- Unity 6000.3.28f1. Source, assets, manifest, packages, Edit, Play smoke, 99 XML, APK and static audit exited 0. ARM64 APK 63,936,882 bytes, SHA-256 `e03c1b3046ec7467f8cbf19b1d6fe4a2eeb56bd9639a4f2825f642a7308500aa`. Private development AAB 49,949,668 bytes. No production signing or publishing.
- Current Unity replay verified 150 campaign layouts at seed 1729 (935 steps, 51 candidates still isolated), 120 Time Attack and Clear All wins (933 steps), 225 Rescue, Precision and Boss runs (1,108 matching scores), 60 Wave Run wins. Old inputs diverged after removing recoloring. Historical 150 wins and 936 pressure steps only checked under archived rules. Keep both sets for regression.
- GBQA offline Survival, seed 1729. Two dry shots pushed 44 to 66 at tick 134, then four detached. All 11 launches preserved reserve, cursor and actual color until line defeat. Cold restart seed 86330 resumed hash 82739BFE, tick 360 to 441 with queued color 1. Second shot triggered 66 to 88. First flood capture exceeded its 13-shot harness limit. Later run had to reach the danger line. Separate Editor shutdown interrupted ADB once. Run serially.
- Levels 41 and 32 on three seeds across 30/60/120 Hz verified 258 shots and 18 wins. Including variable pacing, 344 score observations matched. Time Attack timed out at tick 780 after info and resume. Checked Vietnamese campaign info at 720×1600.
- Boss 1 HP 36 → 26 → 17 → 0, armor 5 → 4 → 6 → 5. Clear All lost after ten shots. Rescue flame expiry and final rescue checks covered 27 stages × 3 seeds in logic. First GBQA Rescue 1 touch at -6° hit cell 36 rather than fixture cell 37. Default Editor and phone launch heights differ. With the 720×1280 probe all 13 shots on Rescue 1–3 matched color, cell and both board hashes on Android. One cold stage selection showed 1/30 and opened stage 1 before 2/30 reappeared on next launch. Keep that observation open. Repeat stage 1 awarded zero. Stage 4 in Vietnamese showed 7 turns, help, low flame, fuse loss after seven misses, 60 coins and zero tickets, 30-coin offer, refill to 7 and drain to 6. Post-restart balance not audited.
- Official SDK adapter compile in an isolated host and local payment state checks passed. No live Play, full device matrix, paid transaction, physical performance or commercial rights acceptance. RC blocked.

# PRODUCT-15 · 63731f07 · focused offline Android QA

- Inventory initially exited 1 due to stale script sizes. Updated seven entries. Edit exited 132 on Mono class lookup during shutdown after checks. Root cause unconfirmed. One-worker Run-QA exited 0 including 99 boards, Play smoke, build and audit. Development APK 63,915,789 bytes, SHA-256 `7febf91cbd1a8cee18689120c3aff2a3768c2546ca459dc84996e8997f44b0ef`.
- On clean GBQA API 35 use PRODUCT-14 Boss input in touch/Boss.txt. Run PressureTouch.py with Boss-win Survival-flood then PressureResume.py. EN 720×1280 Boss 1 HP 36 → 26 → 17 → 0 and layers 5 → 4 → 6 → 5. Initial two stages allow armor to remain. From stage 3 every armored bubble must be released.
- Survival seed 1729 inserted 22 bubbles at tick 144 (44 → 66) before first scheduled drop. Shot three detached four. Danger loss on shot 11. Cold restart restored C04D17BA and a one-shot warning. Second shot inserted 22 (66 → 88). Checked VI 720×1600 campaign info. Development watermark near lower warning. Hardware, broader mode balance and full replay matrix pending.

# PRODUCT-14 · 140935bc · internal QA
- Android API 35 touch tests passed. Time Attack fired at tick 777 and won at 780. Timeout lost at 780. Clear All won and exhausted shots on separate runs. Survival lost on the danger line and restored two rows and board 82739BFE in the restart test. Precision 5 rejected the wrong bank and won on RIGHT, FREE, LEFT.
- The original combined command retained exit 1 for the Editor crash. Sequential recovery, mode probes and Android each exited 0.

Development APK 63,913,014 bytes. SHA-256 `38a99134544af3d7017c961f61f40b59dfd1adae0194ecd92d509c9f5018af85`. No build warnings. Separate APK verified against report metadata. The original XML and budgets remain unchanged.

- [Coverage](PRODUCT_COVERAGE.csv) includes nine original-layout wins and the separate 150-level fixture, which retains v1 layouts and 19 previous cup proofs. The 51 drafts remain isolated. Classic 8, 10 and 11 still allow two-shot solutions on the original boards.
- 225 verified mode wins used 3–13 shots with 1,106 matching score steps. Wave Run seed 1729 produced 8 four-shot, 8 five-shot, 40 six-shot and 4 seven-shot wins in 60 waves with 37 rune activations. The [paired policy sample](TACTICAL_TRIALS.csv) preceded the HUD-only fix. No human win-rate claim.
- Unity Editor exited -11 during Precision verification in Enlighten. Retained the failure and ran the complete mode probe suite sequentially on a clean host, exit 0. 936 pinned pressure shots and all cadence gates passed. An early Android check still required three touches after a real four-shot Wave Run win plus one shot in wave two. Updated it to verify the complete earned route plus the next launch.
- The first Boss screenshot exposed a shadowed image variable. The corrected device run measured HP bar widths 94, 67.9, 44.4 and 0 at cumulative damage 0, 10, 19 and 55 against 36 HP. The screen shows remaining HP. Android API 35 offline controls passed on 720×1280 and 720×1600 in English and Vietnamese. PSS samples 187,036–205,613 KB. Physical-device performance, haptics, human balance, commercial art clearance and production services remain open.

# PRODUCT-13 · 8f37b2bc · internal QA
Unity 6000.3.28f1. Edit, Play, 99-level structural checks, APK audit, private-art rejection and stripped build succeeded. Development APK 63,797,294 bytes, one warning. SHA-256 `64414ea11db4c593ce8286890f5a6c89f2e5fff947ad004bb2b1df190cafa987`.

- [Tactical trials](TACTICAL_TRIALS.csv) record first attempts. Run Tools/TacticalTrials.py with separate fresh Builds folders for full, limited and wrong, each with seeds 1729 42 2026. Limited uses five-degree steps without swaps or spells. Both drivers know which wall to hit. Full won 222/225, limited 186/225. Limited lost 28/45 milestone runs and 11/180 others. Reversing the requested bank caused 18 first-shot losses. These are policy comparisons, not player win rates.
- Full missed Precision 18 and 20 at 1729 and Rescue 30 at 2026. Alternate strategies won all three. Independent replays matched 225 wins and 1,089 scores. Campaign 150/150 isolated wins, 19/19 cups. The 51 draft stages remain gated. Time Attack and Clear All matched 936 pinned steps. 408 contacts and 344 score observations across constant and variable pacing passed.
- Tools/OpeningStudy.py samples 10 of 11 available bank cells on Precision 20 at seed 1729. Five won with the same follow-up policy. The initial analysis keyed by post-pop hash merged distinct contacts. Reanalysis grouped by angle, color and cell, confirming equal-color swaps preserved the entire continuation in all ten pairs. No claim of unique solutions.
- Android GBQA API 35 offline, EN/VI 720×1280 and 720×1600. The first emulator session was interrupted after chapter selection. Reinstalled the same APK on a clean isolated AVD. Four memory samples ranged from 191,014 to 203,442 KB PSS. Physical-device FPS, haptics, sound quality and human difficulty remain unverified.

- Android live callbacks passed on both layouts and languages. English phone Precision 1–5 unlocked through wins. A straight first shot lost stage 5 for zero coins, then right/free/left earned 15. Rescue repeat paid zero. Boss combo, timed win at 1266/1280, timeout, Clear All win and exhaustion, Endless line loss and cold resume after two rows matched expectations. Emulator reported ColorBuffer and texture binding errors. The new Rescue and Boss milestones still need device playtests.

# PRODUCT-12 · 7006a3e8 · internal QA

Baseline 64b46f03, runtime ba192f47. New development APK 63,786,588 bytes, SHA-256 `79b75456352373c12d8996e3a038ea63be59dc2939bdba693788f428f9c03cfe`. One build warning. Unity 6000.3.28f1 Edit, smoke, campaign, APK audit and source-only checks succeeded. Development art guard rejected the restricted non-development build.

- [Trials](PRESSURE_TRIALS.csv) use seeds 1729, 42 and 2026. Both policies played 60 boards per mode. Clear All full and limited won 60 and 47, median/P90 shots 7/11 and 12/16. Three limited wins used the final shot. Time Attack won 60 each, median/P90 8/12 and 15/23. At one decision per three active seconds on 1729 full won 20, limited won 10 and timed out 10. The limited driver uses 5° angles without swaps or spells. These contrasts cannot isolate the effect of any one action. Human win rates remain NOT_RUN.
- [Frozen inputs](../Tools/Campaign/PressureInputs.csv) matched 936 steps in 120 independent Play Mode wins, including ticks, cells, scores, casts and rune chains. Android API 35 recorded the timed win at tick 1266/1280, timeout at 1280, Endless line loss at row 11, Clear All win and exhaustion, and a Boss Pumpkin + Rainbow finish. Cold restart restored row two, board 6FE3B058 and sequence. Android coverage for new modes was English 720×1280. Existing EN/VI phone and tall workflows passed. One emulator ColorBuffer error, hardware FPS, audio and haptics remain unverified.
- 150 isolated campaign proofs, 165 mode routes and 698 scores, 408 contact observations, 344 cadence scores. The first Rescue 12 historical fixture mixed legacy geometry with modern descent and diverged. Restored the fixture's original movement only in its temporary Editor. All 12 original inputs matched including both banked Rainbow contacts. Current Rescue 12 passed independently. Mode-study in the archive is historical PRODUCT-10 evidence.
- Preserve the initial sprite exception, discovery losses, early Boss selection tap, historical drift and emulator diagnostics. Development signing only. The release candidate remains blocked.

With local art and UNITY_EDITOR configured, run from a fresh folder under Builds. Wait for batch Editors to exit before using the default ADB server.

```bash
p="$PWD/Builds/pressure-run"
mkdir -p "$p"
for policy in full limited; do
  python3 -B Tools/PressureTrials.py "$p/$policy" "$policy" 1729 42 2026 || exit 1
  python3 -B Tools/PacedAttack.py "$p/paced-$policy" "$policy" || exit 1
done
python3 -B Tools/PressureReplay.py "$p"
python3 -B Tools/PressureReport.py "$p"
```

# Historical PRODUCT-11 · ba192f47 · internal QA

[First chapter](VILLAGE_BALANCE.csv) compares 3, 4, 6, 7, 8, 10, 11, 14 and 15. Same p0 planner and nine seeds, 53 of 81 wins in four shots or fewer before, 10 after. The median on 14 fell from 13 to 12 but limited losses rose from 2 to 6. Both full planners won all 81 trials each. They can swap and use earned spells. The limited planner (5° steps, no swaps or spells) exhausted 24 budgets, previously three. It lost 9/9 on 11. Observe first-time players there before accepting difficulty. Nine seeds are a sample, with the last three reserved from tuning. Three-star seeds count a qualifying win with either full planner.

Reproduce with UNITY_EDITOR set to 6000.3.28f1 and local QA art installed. Use a new directory under Builds.

```bash
study="$PWD/Builds/village-study"
for phase in before after replay; do
    mkdir -p "$study/$phase"
    for policy in 0 4 8; do
        python3 -B Tools/VillageStudy.py "$study" "$phase" "$policy" || exit 1
    done
done
python3 -B Tools/CheckVillage.py "$study"
python3 -B Tools/VerifyLegacyVillage.py "$study/legacy"
python3 -B Tools/VillagePortrait.py "$study"
```

- 243 frozen trials reproduced all 2,982 steps and scores, including losses. Archived layout 0 replayed nine legacy wins. 54 viewport trials won at 720×1280 and 720×1600 in Play Mode. Physical device upgrade and player difficulty review pending.
- Independent Unity campaign proof 150/150 at 1729 including 51 isolated drafts. Model results 283/297 original IDs and 153/153 drafts. Pacing on 32 and 41 matched across 18 fixed and six variable runs.
- QA APK 63,733,080 bytes, SHA-256 `68f3eab5d2af43b8af6a2c11a1056ec286c4aa792031a14694db2e429831f3a7`. Non-development build correctly blocked with restricted art. Source-only build audited.
- Android Rescue automation initially tapped while loading. After replacing the fixed delay with a bounded wait for the correct mode and process, all four modes registered three shots each. The QA archive retains the original failure. Offline API 35 passed the EN/VI phone and tall matrix, first/repeat Rescue, Precision and Boss wins and Endless advancement.

# Historical PRODUCT-10 · 5332352e · internal QA

Nine local gates passed. Unity 6000.3.28f1 Android development APK 63,728,380 bytes, SHA-256 3206b2957f0f12ae2692cdba83ac16bdba0684ebac338449a4448689b01381a5. Zero build warnings. Non-development Git-only compilation and static APK audit passed. Private art remains blocked outside Development. No hosted CI.

- [Mode study](MODE_BALANCE.csv) compared 510 paired attempts across 105 layouts. All 255 full-policy trials won. Three restricted runs exhausted their budgets on Rescue 21 and Precision 18 and 25. Boss mean shots rose from 4.42 to 6.89 and Endless from 2.92 to 3.28 under restricted inputs. Each finite stage has a three-medal witness. Results describe solver policies only.
- 150 campaign routes, 165 mode routes with 698 matching scores, 60 continuous waves, 408 contact checks and 344 cadence score checks passed. Profile checks include locked entry, loss, repeat reward, record retention and unlock caps on all 75 finite stages.
- Android API 35 offline emulator, English and Vietnamese, 720×1280 and 720×1600. Confirmed four-mode interaction matrix and inspected the revised dock. At 720×1280 seeded touch replay matched each board hash for Rescue twice, Precision and Boss. All opened stage two, paying 15/0/15/15 coins. Endless showed both 22/12 and 18/14 wave results. PSS snapshots 191,768–203,627 KiB. Physical haptics, audio quality, on-device performance and human difficulty remain open.

# Historical PRODUCT-09 · 5c160164 · internal QA

Nine local gates passed. Development APK 63,716,638 bytes, SHA-256 1ac94e9cc3a49fbb48a7b56ff51b1114155eb89dc64eabbc93ad5c543a9744b8. One build warning. No production builds or hosted CI. The private graphics guard rejected a non-development build as expected. Source-only packaging and static alignment passed.

- [99 ratings](CAMPAIGN_STARS.csv) and [winning sequences](STAR_WITNESSES.csv). All 891 frozen trials matched over 9,095 shots including exhausted attempts. Full-policy three-star wins changed from 582 to 364 of 584. Limited-policy threes changed from 231 to 55 of 245. The two control seeds yielded 118/196 and 57/177. Use [study v1](STAR_STUDY_V1.csv) only for the earlier thresholds. Twelve fresh seeds per adjusted board yielded 5/12 threes on 55 and 4/12 on 76 with exact replay.
- Original XML, budgets, identity and signing unchanged. Edit checks cover threshold boundaries, legacy session defaults, profile round-trip, best records and reward deltas. A signed upgrade from production remains untested.
- 150 frozen campaign wins, 408 contacts, 344 cadence samples and 665 score checks on 165 mode routes matched. 60 Endless waves cleared. Android API 35 emulator offline in English and Vietnamese at 720×1280 and 720×1600 passed interaction checks, including saved preferences, Home and resume. Four first-stage wins credited 65/0/0/0 coins. PSS snapshots 188,960–202,037 KiB. Physical performance and human balance are open.

# Historical PRODUCT-08 · 07ada108 · internal QA

Unity 6000.3.28f1 passed nine local gates. Development APK 63,714,222 bytes, SHA-256 8a82a25efcb5e8efb3d45e2a0ef2e225e78ebfb89fcd49018ab2d1470ce92458. No build warnings. Static ARM64 and 16 KB alignment passed. Private art refused outside Development as intended.

- [Scoring](GAMEPLAY_RULES.md) now settles before animation. The same 306 calibration pairs went from 171 score mismatches to zero. All 561 pairs, including 42 exhausted routes and 102 held-out wins, matched every turn (3,597 total). 51 routes matched across 30/60/120 Hz and variable cadence, 1,020 observations. Altered intermediate scores, duplicate and missing events were rejected.
- [Draft calibration](DRAFT_BALANCE.csv) retained 38 Standard and 13 Hard stages. Held-out ratings were 8/52/42 at one/two/three stars. At seed 1729 the limited policy won 76/99 legacy levels, 72 at three stars. Validate with players before release.
- 150 pinned wins, 408 adaptive contacts, 344 fixed and variable score samples, 27 controlled casts, 165 mode wins with 665 matching turn scores and 60 Endless waves passed. Device test on an offline API 35 emulator covered both screen shapes and languages. Four identical level-1 score paths (450, 600, 17210), four matching victory totals, coins 65/0/0/0. All 16 mode cases and cold resume passed. Physical and live platform tests remain open.

# Historical PRODUCT-07 · 9139b93c · internal QA

Unity 6000.3.28f1 passed all nine local gates. Separate development APK 63,714,551 bytes, SHA-256 de3beb0bfb06111475967bb3a906241cad23742159adb83976e2807a48403ba3. One build warning. Source-only compilation and static 16 KB audit passed. The distribution guard still blocks private art.

- 105 mode silhouettes passed global challenge uniqueness and anchor checks. Replay confirmed 165 wins in 665 shots, plus 60 Endless waves. Rescue 12 retains its historical XML collision fixture in the isolated test host.
- [Draft evidence](DRAFT_BALANCE.csv) covers 306/306 full-policy wins, 111/153 limited-policy wins and 102/102 additional wins after calibration. Terminal scores varied in 171/306 calibration pairs. Paired lower scores for held-out seeds gave 10 one-star, 43 two-star and 49 three-star wins. The final two-star adjustments affect staged TSV data only. Isolated ProgramChecks passed after adjustment.
- 150 campaign replays at seed 1729, 967 shots. Original pins, 408 contacts, 258 fixed and 86 variable shots, 27 casts and both board resume checks passed.
- API 35 emulator in English and Vietnamese at 720×1280 and 720×1600 passed 16 challenge interaction cases, cold resume and campaign reward replay (65/0/0/0 coins). The first run encountered Android fullscreen guidance. The earlier Endless script missed a shot across an early wave transition. Both failures were retained and corrected. Physical acceptance remains open.

# Historical PRODUCT-06 · b2352569 · internal QA

All nine local gates passed on Unity 6000.3.28f1. Development APK 63,703,617 bytes, SHA-256 5bd7d21bf3b23387a19204af15ef1996fdc72fde7fef1d8a1e3a830fe4610816. The non-development guard rejected GlossyV02. A Git-only build without graphics passed compilation, debug flag, four QA marker checks and static ARM64/16 KB checks. No device run of that incomplete UI.

- [Coverage](PRODUCT_COVERAGE.csv) records 150 wins in 967 Unity shots, seed 1729. The isolated host used original budgets and no inventory boosters. After 51 drift cases the search waited for settled Orbit rotation. Reused level 38's pin. Model budget misses on 32, 37, 38, 48 and 53 remain distinct from Unity outcomes. No human balance signoff.
- Original seven pins (87 launches), 153 forecast inputs, 408 adaptive contacts, 258 fixed and 86 variable pacing shots passed. Controlled live impact and pulse cleanup checked for 27 casts. Both geometry resume tests passed.
- First searches missed Precision 12/29 and Rescue 10. Verified 165 challenge wins in 823 launches including additional Boss and Rescue seeds. Two Endless rotations reached wave 61. Funded Editor fixtures checked cancelled and confirmed inventory use, companion selection and spell cost.
- Offline API 35 emulator, both aspects and languages. Four campaign wins paid 65/0/0/0 coins and zero gems. Cold resume matched board, seed and turn. All 16 challenge interactions passed shot, info, music output toggle, restart cancellation and confirmed Home. PSS 197758–203966 KiB. Stage digits remain small. No physical audio, haptic or frame-rate claim.

For a clean run add the commands below before starting the emulator in the reproduction sequence. Both destinations must be fresh. Keep the art guard enabled.

```bash
python3 -B Tools/VerifyJourney.py "$BASE/journey" Tools/Campaign/JourneyInputs
bash Tools/SourceOnlyQA.sh "$BASE"
python3 -B Tools/ProductCoverage.py "$BASE" docs/PRODUCT_COVERAGE.csv
```

# Historical PRODUCT-05 · 3d09d184

Unity 6000.3.28f1 passed all nine local Run-QA gates. APK 63,689,135 bytes. SHA-256 03a63243a2324e5f4bfefb11cf8b1fbcb351c651e6d6b432cd54692db1f0af79. Legacy identity, player settings and release signing unchanged. No hosted CI.

- 99 campaign originals passed structure. The effective model won 284/297 attempts. The distinct 51 draft levels remain outside release. The model does not establish Unity solvability.
- Seven frozen wins, 87 shots. Forecast comparison verified 153 inputs. Fixed 30/60/120 Hz routes verified 258 launches, adaptive search checked 408 contacts including losses. Variable pacing recorded 20, 30, 60 and 120 Hz simulation steps with 86 matching shots and six wins on 41/32.
- [Per-ID results](PRODUCT_COVERAGE.csv) cover 30 Rescue and 15 Boss stages at seeds 1729, 42 and 2026, and 30 Precision stages at fixed 1729. Independent replay verified 165 winning sequences in 809 shots. First-strategy losses remain in the evidence. Endless cleared waves 1–30 in 88 shots at 1729. No inference about indefinite play or balance.
- Fixed two late Rainbow wall contacts in the Editor predictor. Original Rescue 12 turns 6 and 8 at −48 degrees now match cells 407 and 319 and one bank each. The earlier fixed scene name also collided during overlapping asynchronous unloads.
- Six singles and 21 combos passed the controlled cast fixture on alternating levels 56 and 70. Funded Editor button tests covered cancel, one booster debit, locked selection rejection and Luna energy plus spell checkpoint. These do not cover every obstacle pair, tactile response or sound quality.

## Android interaction checks

Fresh offline API 35 emulator, 720×1280 and 720×1600 EN/VI. Four level-1 wins with coin deltas 65/0/0/0 and zero gems. Callback and shot logs confirm both help tabs, objective refresh, pause/resume, four practice modes, Endless transition and Orbit entry. Extra runs exercised Orbit input, album details, settings after restart, challenge restart cancellation and Home confirmation. Campaign Home and cold resume preserved hash BCC2C14C and 24 shots. The next shot left 23. The original missing menu music source now reports muted with volume zero when disabled. Physical listening and vibration remain unverified. Post-win emulator PSS snapshots ranged from 189831 to 202081 KiB.

## Local reproduction

Restore the private pack per README. Start clean with UNITY_EDITOR, PWSH and ANDROID_HOME configured. Pass the fresh Run-QA output as BASE. Keep Editor jobs separate from emulator runs because Editor shutdown restarts ADB. Probe scripts adapt only disposable Editor drivers. Initial policy discovery retains failures and the independent replay gate requires complete coverage.

```bash
bash Tools/Run-QA.sh
bash Tools/RunProductProbes.sh "$BASE"
bash Tools/RunProductReplay.sh "$BASE"
bash Tools/CrossCadence.sh "$BASE/cadence"
python3 -B Tools/VariableCadence.py "$BASE/variable"
bash Tools/RunProductAndroid.sh "$BASE"
```

# Historical cross-cadence replay

Runtime 83f23365eef254967cae93f15d14d8e16d70d778. Builds/20261214-160058-23958. All nine Run-QA stages passed locally. Android build 60,259,418 bytes, zero build warnings, SHA-256 14e2a0a6fd73ce7890426f6ccb31a45f6dde55bba4fc4bd0de378f92e8fd586a. GitHub registered zero checks on the runtime commit.

- [Frozen inputs](CAMPAIGN_AUDIT.md#cross-cadence-replay) matched 258/258 launches and all 18 wins. The checker rejected nine mutations. Before the fix four processes stopped at a divergent transition. No changes to XML, original pins, geometry, signing, or player preferences.
- In separate discovery runs all six routes were identical across cadences. All 408 search contacts matched including six unsuccessful attempts on 32 seed 2026. All 258 winning steps replayed independently. The earlier matrix that reported three different plans is historical.
- The 153-shot forecast and playback, 87 previously pinned shots, fresh seven-level search (133 shots, 83 winning steps) and all 27 controlled cast checks passed. These are separate gates.
- Run Unity batches before device capture to avoid ADB daemon restarts during input. Absolute and repository-relative output arguments now work for the four replay launchers.

- Offline Android 35 ARM64 emulator passed EN/VI at 720×1280 and 720×1600. The tall EN run was repeated after an ADB interruption with the same emulator data and verified installed APK digest. Victory PSS 197722–200394 KiB. Across 24 sampled shots, four level 1 victories gave coin deltas 65/0/0/0 and no gems. Rescue, Precision, Boss and Endless each covered three shots, including an Endless wave change.

## Previous Special contacts and cadence matrix

Runtime fb94b20d7090226435ff2c851a434b1a18bc85cf. Builds/20261214-153519-17560. Full local Run-QA exited 0 including 99 structural boards and both resume modes. APK 60,257,985 bytes, SHA-256 0101f3013d6cd7fb06a8e46a0802a971fd6f35fcec5a9268a4438f104f6fb6ae. No remote checks registered.

- [Contact regression](CAMPAIGN_AUDIT.md#same-step-special-contacts) passed 87 frozen predictions, 133 fresh search shots and 83 independent winning shots. Probe-free VerifyWins also passed all 87 frozen shots. Nine contact mutations rejected, including both original errors and three corruptions in unsuccessful attempts.
- All 18 cases on 41 and 32 solved within original budgets. All 410 predictions matched. Independent replay reproduced 260 winning steps. Different cadence can produce different plans. Level 32 seed 2026 needed three strategies and used 24/25 at 120 Hz. No level balance change.
- Android 35 offline emulator level 1, 720×1280 and 720×1600 EN/VI. Four wins with Pumpkin + Rainbow. Coin deltas 65/0/0/0 and no gem credit. Victory PSS 200333–202089 KiB. The solver matrix ran only in Unity Editor.

- Previous parity passed 153 frozen inputs. Controlled casts passed six singles and 21 pairs on 56/70. The 24-shot Android session includes three practice shots per mode and an Endless wave transition. Eight log mutations were rejected.

## Previous Unity campaign wins and Android QA

Builds/20261214-151858-12259 · runtime 5ac9e7b14cb3f11ed7e5b5c89902a0a1d404ac8d. Verified seven [winning sequences](CAMPAIGN_AUDIT.md#unity-winning-inputs) twice in separate Unity processes (87/87 transitions each), rejected 11 verifier mutations. Two live special contacts differed from planner estimates. Both observed outcomes reproduced. The original 153-shot parity test and its seven negative checks still pass. The old inputs are intentionally unchanged.

- Run-QA passed with two Editor workers. First attempt Builds/20261214-151824-12072 ended with exit 132 during Mono teardown after ProgramChecks. Cause of the intermittent native failure is unresolved. All stages reran, including Edit, Play, both resume fixtures, 99 structural checks, Android build and audit. No remote CI.
- Separate castMatrix passed 27 controlled impacts and pulse cleanup. Listening, physical haptics and full obstacle cross-product remain open.
- QA APK 60,258,729 bytes, SHA-256 fda00940f8eb790dca07431aa9a6148ba5312e42899bcbc0b31493ff0b8955db. Offline API 35 ARM64 emulator won level 1 in three touchscreen shots at both 720×1280 and 720×1600 in EN and VI. Coin deltas 65/0/0/0. No gems. PSS snapshots 196920–200955 KiB. The seven later boards were verified in the Editor only.

- Android practice sampled three shots each in Rescue, Precision, Boss and Endless. Endless advanced from level 1 to 3. Device verification rejected eight log mutations. No fatal, Unity error or ANR markers in the sampled app logs. No long-run or physical performance claim.

## Historical parity checkpoint

Runtime f17feb034b306a9f50127bb5572129223063cf79. Builds/20261214-140927-7314. Standard local QA passed, including 99 structural checks, 32 responsive cases, zero APK warnings and APK audit. Actual QA APK 60,258,729 bytes. SHA-256 3c3e8586e579b5f3afc393b09c09430c9e0a575efd35814c1a86f966c0939c6d. No hosted CI.

- Before the new predictor, -compareTrace exited 1 on all seven levels. The original geometric diagnostic is intentionally retained. The fast model remains approximate.
- Two complete runs of Tools/ReplayParity.sh passed, each with 153 forecasted inputs and 153 independent shots, 60 swaps, 49 side contacts. Second run also matched the frozen baseline. Seven negative log tests passed. Both runs use settled animations and seed 1729 on the Editor reference viewport. [Detailed outcomes](CAMPAIGN_AUDIT.md#physics-backed-replay).
- No wins in the seven tested sequences. In particular 33 and 41 were still Ready. This supersedes the prior replay status for physics-backed forecasts only. Campaign clearance is still open.

Android API 35 offline passed EN/VI at 720×1280 and 720×1600, including Pause, Continue to Orbit, and exactly one Victory event per campaign run. First win credited 65 coins and three replays credited zero. PSS snapshots 202372–205188 KB on emulator. Practice three-shot samples reached Rescue Victory 3/3, Precision 5/6, Boss 22/36 and Endless wave 2. No physical-device certification.
## Historical QA · Consolidated v0.4

Runtime b7ab0f13d7e314b50c1e46275e2ecb81ad103b28. Evidence directory Builds/20261214-113714-99133. Local Run-QA passed with 32 layout cases, 99 structural checks, zero APK build warnings and successful alignment audit. QA APK measured 60,259,204 bytes, SHA-256 e7217a50fc44876c6f51cde832047557835cd6c35dbe533492a10c6473334094. No GitHub CI configured. Standalone import probe exited 132 during shutdown before the subsequent successful full checks.

- Private input passed all pinned hashes. A disposable installation recovered the same 81 PNGs twice and rejected corrupt input and local conflicts. All 16 audio files passed PCM checks. Listening remains open.
- Android API 35 offline 720×1280 and 720×1600 in EN and VI. Four level 1 wins, three shots each, one Victory event per run. First clear +65 coins. Three replays +0. Captured Orbit on Continue. Measured emulator PSS 202658–204918 KB.
- Android practice, three shots each. Rescue 2/3, Precision 5/6, Boss 23/36. Endless advanced from level 1 to 3 and accepted a shot on wave two. Full completion NOT_RUN.
- Play Mode casts04 exited 0 for 27 distinct cases. This covers inventory, effects and cleanup on 56/70, not the full obstacle matrix.
- Solver model 284/297 effective wins and 153/153 staged. Runtime parity FAILED at seed 1729. Two independent runs agreed on first divergent turn and cell.

|Level|Turn|Solver|Unity|After hash equal|
|---|---|---|---|---|
|32|2|337|359|No|
|38|2|242|253|Yes|
|48|5|205|193|No|
|53|6|245|256|No|
|33|1|179|167|Yes|
|37|4|256|268|Yes|
|41|1|254|243|No|

## Previous QA · Visual Pack v0.3

Runtime be689768c520badd7c87c9aa1d189a6b23765e31. Local evidence in Builds/20261214-104735-88418. No GitHub workflow configured. All Run-QA.sh stages exited 0 including 32 layout checks, 99 structural validations, build and APK audit. SHA-256 85087f08cc71b1b03a3b1ddd83e5fa00ced49bb30f25c36e1236751bdb8b031b. The separate replay comparison failed on seven boards. See PROJECT_STATUS for first differences.

Earlier v0.3 captures in Builds/20261214-104310-87062 lost ADB before Victory. Use only the new capture directories for full runs. The script now checks connectivity before sending a gesture without resending it. No audio recording, haptic verification, physical-device performance certification or production account testing.

## Previous QA · Visual Pack v0.2
Runtime commit 9c92433fa9ddc591165b8cc58980703fe2707b78 on codex/gb-s02-village. Evidence root `Builds/20261214-100438-82839/`. All nine Run-QA.sh processes exited 0. See source.txt, *.exit, edit.log, play.log, campaign.stdout, solver.txt, android.log, apk_audit.stdout and sha256.txt. Run the local art and TMP preparation in README first.

- Editor verified all 25 PNG digests and imports, eight prefab references, hex rules, six powers, 21 combinations, four challenge rules, offline migration and profile conflicts. The installer was independently exercised twice and refused a modified fixture.
- Play Mode covered 32 layout checks across eight screen profiles, 11 shot fixtures, two palette renders and two resumed board hashes. Structural campaign validation covered all 99 levels. Solver coverage and failures are in CAMPAIGN_AUDIT.md.
- QA APK uses ARM64 IL2CPP, min API 25 and target 36. Android reports INTERNET and VIBRATE. ZIP and ELF alignment passed. The emulator uses 4096-byte pages. The build reported one warning. Check launcher icon migration before release.
- Earlier device smoke at 0d3a293 exercised one opening shot in each extra mode. See Builds/20261214-062633-77139. Earlier cold Orbit continuation evidence is in Builds/Program/coldResume.png. These checks predate v0.2.
- Physical performance, P95 latency, sustained play, final content acceptance and live PGS remain NOT_RUN. Remote CI is BLOCKED. Keep legacy and test device data separate.

## Android renders
Fresh API 35 ARM64 emulator, airplane mode. `phone/` 720×1280 and `tall/` 720×1600 contain menu.png, chapter.png, hud.png, pause.png, armed.png, victory.png, process logs and memory samples. Both captures exited 0. On first clear the map started at 0/45, the player earned 3 stars, 20,060 points and 65 coins including daily credit. A cold relaunch displayed 3/45 and 65 coins. Repeat win yielded 21,110 points and zero additional coins or gems. Both used three actual shots, with Pumpkin + Rainbow on the third. No Unity errors, fatal exception or ANR markers found in these process logs. Victory PSS snapshots were 202400 and 201849 KiB. These are emulator observations, not physical-device budgets.

Visual review found the initial prototype placed score on the pumpkin. The tested revision places the score and objective below that ornament and hides the empty reward row. The three stars follow the actual score thresholds. Title, icon coverage, tile art and panel resolution still differ from the approved concept. See ASSET_REQUESTS. Do not ship these assets.

The v0.2 Continue button opened Orbit. Tapping Swap exchanged green and blue without consuming a move. After one green shot, Pause → Save & exit and a process restart restored 210 points, 24 shots, the reserve and one Pumpkin. The next shot used seed 195806, sequence 2 and before-hash F5539904 matching the previous after-hash. See tall/orbit.log, tall/restored.log and tall/{orbit,swap,orbit-shot,saved,restored,resumed-shot}.png.

Switched to Vietnamese during pause, inspected the Magic panel and returned to English. No extra shot was logged. See tall/vi-pause.png, tall/vi-magic.png, tall/english.png and tall/settings.log. The 27 device capture hashes are in screenshots.sha256. Companion spell names remain provisional English.
