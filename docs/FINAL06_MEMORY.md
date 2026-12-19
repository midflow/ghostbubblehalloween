# GB-FINAL-06 • Memory investigation

## Reproduction and cause

On Xiaomi 14T use seed 1729, Rescue 17, development flags -qaRender720 -qaMemory. Verify 720×1601, three opening shots landing in cells 39, 37, 28 with hashes B36D2198, BA0516AC, CDBA9D4A. Run Tools/RunRescueEndurance.sh with a new evidence directory and width 720. Any focus loss invalidates continuity. Compare matched full windows only. Unity bytes and Android process PSS overlap and must never be added.

The offline instrumented build 334eb2b grew from 2 particle systems to 155 in ten restarts. Objects rose from 1157 to 1311. The ball count stayed at 60. The explosion prefab has three non-looping systems. Each pop instantiated another clone. AutoDestroy disabled that object after three seconds and never returned it to a pool. Grid reuse preserved those inactive children. dfa9da6 destroys the clone at the same deadline. No forced collection, pool expansion, shader substitution, XML or display preset changes.

| USB replay | Full minutes | Shots | Unity allocated change | Systems at restart 10 | Median PSS MiB |
| --- | ---: | ---: | ---: | ---: | ---: |
| Offline before | 4 | 30 | +2.27 MiB | 155 | 308.68 |
| Offline after | 7 | 54 | +0.09 MiB | 5 | 300.45 |
| Guest after, matched opening | 7 | 54 | +0.11 MiB | 5 | 317.35 |
| Guest after, same run extended | 11 | 84 | +0.12 MiB | 5 | 316.62 |

The 11-minute Guest sample spans 663.05 seconds, 39,922 frames, 60.21 FPS, P95 16.66 ms, maximum 41.46 ms. The driver completed 30 cycles, 28 included in finalized windows. Stop requested for phone use. A later foreground interruption after seven cycles is separate. Three save files matched before and after that attempt. Earlier GB-FINAL-05 growth of 9.82 MiB occurred in a different run. The object retention is reproducible. Its precise share of that historical delta is unknown.

On isolated GBQA Guest, 51 Rescue 1 restarts replayed the same first shot. All counts at 10–50 showed two particle systems and two guides. Allocated +0.08 MiB, reserved unchanged, texture unchanged. This simpler board is a separate functional regression. Each census counts edge children and checks distinct live wall references. It cannot rule out every orphan outside the grid.

## Remaining cost

During matched gameplay Guest minus offline was +16.90 MiB median PSS, with code 55.89 vs 34.21, private other 106.79 vs 95.99, graphics 81.38 vs 95.75. These independent medians reflect different processes, swap and residency. Only a combined package difference is observable. No standalone GMA, PGS or Billing size estimate follows from this comparison. Guest texture was stable at 22.75 MiB, reserved 184.31 MiB and RenderTexture census zero bytes. No steady object growth across sampled audio, canvas, meshes or rigidbodies after warm-up. Census does not identify native allocator owners, all delegates, timers, coroutine retention or renderer buffers. A native allocation trace on a lower-memory phone and a matched non-development QA control remain necessary before reducing quality or changing allocator sizes.

81 direct Glossy PNG metadata files had mipmaps and CPU readback disabled. 58 use automatic format, 20 have Android format 47 and three format 48. This checks importer intent only. A full atlas would risk retaining unrelated screens. Keep native, 900 and 720 choices. Even removing the entire reported texture footprint cannot close a 66 MiB gap.

## Test advertisements

In isolated GBQA, ten sequential previews v03–v12 after warm-up captured request, load, show, earn, dismiss, recovery at 0/5/15/30/60 seconds and callback-adjacent PSS. The preceding v02 observer stopped on a focus transition. Its failed evidence is retained. Review with Tools/PlayIntegration/ReviewAdSeries.py and the ten folders in order. No raw swap count is relabeled as proportional swap. The monitor only observes. Select Test ads, enable samples and tap Video after at least three baseline samples. Wait for the visible close control, dismiss, then leave the app untouched through recovery.

Peak 288.24 MiB, largest per-cycle 60-second delta +7.09 MiB. Closing baseline drift is material. Post-60 values increased from 252.75 to 267.11 MiB. Ten cycles do not establish a plateau or prove a leak. Software rendering reported zero graphics attribution. Earned callback time is not an exact end-card transition timestamp. These measurements cannot clear the Xiaomi graphics spike. Separate test inventory from production and follow [consent](https://developers.google.com/admob/android/privacy), [banner](https://developers.google.com/admob/android/banner), [interstitial](https://developers.google.com/admob/android/interstitial) and [rewarded](https://developers.google.com/admob/android/rewarded) guidance.

The 250 MiB target remains binding. An interim 300 MiB median exception would still fail the measured Guest workload. Do not approve it without lower-end hardware, a full physical run and evidence of ad recovery.

## Decision on the 250 MiB target

Keep the gate failed. There is no validated route to <250 MiB for the current Android development Guest. Production feasibility is unresolved. None of 388 observations across six separate Xiaomi Rescue captures was below 250. These correlated samples cover several builds. They do not represent 388 independent trials or one continuous run.

Reproduce with the raw capture directories using `python3 -B Tools/MemoryBudget.py DIR ...`. The tool checks the shot sequence and frame windows and takes four 15-second PSS samples per completed minute. An interrupted run contributes only complete windows. The earlier FINAL-05 figure included two additional samples. All memory columns are MiB.

| Capture | Width | Minutes | Samples | Minimum | Median | Median with Code set to zero | Median with Graphics halved |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Perf29/soak | 1220 | 20 | 80 | 348.61 | 360.27 | 315.59 | 286.77 |
| Perf30/soak | 720 | 20 | 80 | 271.54 | 273.62 | 250.26 | 230.13 |
| Perf33/long-soak | 720 | 20 | 80 | 272.75 | 277.03 | 251.14 | 234.88 |
| F07/soak20 | 720 | 19 | 76 | 318.34 | 326.86 | 267.15 | 279.20 |
| F08/clean offline | 720 | 7 | 28 | 298.95 | 300.45 | 266.34 | 252.58 |
| F08/trial Guest | 720 | 11 | 44 | 312.11 | 316.62 | 261.64 | 275.91 |

The last two columns are deliberately optimistic sensitivity calculations on individual samples, holding everything else fixed. Zero code is impossible. They are neither achievable lower bounds nor predictions. Never subtract swap from Android's reported total to pass this gate. Never convert Unity reserved minus used into an estimate of reclaimable PSS. Background process measurements are excluded.

Guest needs more than 66.62 MiB of measured improvement at 720. Halving graphics would still leave a gap above 25 MiB. Avoid further resolution cuts or isolated particle and texture work as the primary strategy. The current development-only art guard in VillageImport prevents a like-for-like non-development build. Preserve it. First measure a pair of internal builds with the same cleared assets and matching scripting behavior to isolate development instrumentation. Separately capture foreground private dirty memory and swap by mapping, graphics driver and surface costs at menu, settled board and post-restart. Use the same launch, seed and taps. Compare medians across fresh processes, including an unchanged repeat to reveal process variance. Only carry candidates with measured savings and intact replay into endurance QA. If the best valid combination still exceeds budget, escalate the target or runtime architecture decision before further tuning. Keep ad peak and recovery independent.

## Development versus non-development • control 64d710f

Guest SDK host, Rescue 1, seed 1729, three launches through TryLaunch. Fresh disposable GBQA API 35, 720×1600, SwiftShader OpenGL ES 3. All four captures had the same board sequence DE39CBBC → 2CB65BB5 → DE484E4B → 1FFBC540. Six samples at five-second intervals after the third shot form each settled median. Independent cold launches with order reversed in pair two. The [protocol](../Tools/MemoryLab/README.md) preserves the release asset guard. Both controls display legacy art. Development still contains the validated packs while Release excludes them. Loaded texture totals after the shots differed by 5,958 bytes. Build sizes and stripping also differ. No product scene, image quality or API preference changed.

| Order | Build | PSS MiB | Private Other | Native Heap | Code | Java Heap |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | Development | 203.16 | 109.96 | 22.79 | 47.95 | 9.29 |
| 2 | Release QA | 139.25 | 65.54 | 22.23 | 43.86 | 1.88 |
| 3 | Release QA | 141.27 | 67.32 | 22.26 | 44.07 | 1.88 |
| 4 | Development | 203.53 | 110.13 | 22.82 | 48.16 | 9.27 |

PSS fell 63.91 and 62.26 MiB using displayed medians. The largest observed component difference was Private Other (44.42 and 42.81 MiB). The first Development run's unnamed private dirty pages grew from 79.82 MiB at the menu to 94.62 at board entry and 96.27 at the last sample. No mapping stacks or non-debuggable smaps are available to identify the owner. Native Heap medians differed by just 0.56 MiB in each pair. No basis yet for changing Unity allocation block sizes.

Graphics reported zero. A separate Vulkan-only non-development control failed at initialization on GBQA despite Vulkan being listed by the emulator. Preserve OpenGL ES 3. Do not extrapolate compatibility to Xiaomi. The previous Xiaomi video peak increased PSS by 302.87 MiB and Graphics by 283.30 MiB from pre-request levels. This is a separate SDK workload with a different binary. The ten newer emulator traces cannot verify physical GPU reclamation.

These are short controls on a different board and renderer from the 316.62 MiB physical Guest baseline. Even the larger emulator difference is less than the 66.62 MiB gap in that baseline. Do not subtract one from the other as a Release estimate. Physical, visually representative and sustained acceptance remain separate gates.

## Xiaomi 14T • matched physical controls • 2026-12-18

**Decision. Keep the 250 MiB gate failed.** Switching build type alone is insufficient at native resolution. Keep the existing graphics quality and OpenGL ES 3. Full visual Release remains blocked by current asset rights. Do not infer a full-product figure by subtracting a control delta.

On Android 16, 12 cold launches gave 132 meminfo samples and 36 shots in Rescue 1, seed 1729. Every Xiaomi run matched DE39CBBC → 2CB65BB5 → DE484E4B → EAE494F0. The third hash differs from the earlier GBQA run. Cross-device parity is unresolved. No comparison below pools devices. Each value is a separate median of six samples five seconds apart after shot three. All 24 thermal status readings were zero. See [per-launch data](XIAOMI_MEMORY.csv) and [protocol](../Tools/MemoryLab/README.md).

| Xiaomi workload | 720×1601 MiB | Native 1220×2712 MiB |
| --- | --- | --- |
| OpenGL ES 3, original presentation, Development | 308.51, 314.02 | 332.60 |
| OpenGL ES 3, original presentation, Release QA | 246.03, 250.26 | 286.09, 287.07 |
| OpenGL ES 3, current visual presentation, Development | 325.50, 324.31 | 359.95 |
| Vulkan, original presentation, Release QA | 293.23 | 302.60 |

At 720, reverse-order pairs reduced PSS by 62.47 and 63.75 MiB before rounding. Release had 7/12 settled samples below 250. At native resolution, two Release launches shared one Development reference. The differences were 46.52 and 45.53 MiB with 0/12 Release samples below 250. Even the lowest native Release median needs more than 36.09 MiB additional savings. Changing from 720 to native raised Release graphics from 73–74 to 105–106 MiB. Vulkan used 106.81 and 128.03 MiB in Graphics at the two sizes and did not improve total PSS.

One staged native control inherited Vulkan after an earlier build failure. It is recorded as Vulkan using the runtime log, separate from the two explicit GLES runs. The new pair checker rejects mismatched APIs. A shell argument error stopped a preliminary launch before measurement. Guest restoration succeeded and the corrected trial completed. Three guest save files matched byte for byte after every batch. No game presentation setting or asset changed.

This is a short, settled-board experiment without ad requests. It does not certify endurance, 60 FPS, ad recovery or the full visual Release. Current visual Development used about 24.6 MiB of textures at native against about 14.7 MiB in the original control. The full process gap cannot be attributed to images alone. Next isolate full-size surface and depth buffer lifetimes, transient UI and material retention, and loaded code residency before changing allocator sizes. Require matching current visuals, sustained gameplay and measured savings at the same resolution before accepting an optimization.

## Xiaomi 14T compact profile

Internal Guest controls from ca42574, paired with the retained c49be91 controls. See [APK hashes and sample summary](XIAOMI_COMPACT.csv) and [build instructions](../Tools/MemoryLab/README.md). All trials used OpenGL ES 3 at 1220×2712. The profile combines direct backbuffer rendering, smaller IL2CPP code generation, transient upload staging and scene-scoped UI cleanup. The Release test host predates the UI cleanup and has no current UI. The APK digests identify the exact probes. No texture import, MSAA, resolution or asset quality changes.

| Rescue 1, seed 1729 | Median settled PSS | Graphics | Code | Native heap | Peak observed PSS |
|---|---:|---:|---:|---:|---:|
| Release QA, original, control | 286.95 | 102.92 | 58.56 | 40.82 | 287.13 |
| Release QA, original, compact | 239.72 | 74.99 | 41.47 | 37.14 | 242.91 |
| Release QA, original, compact repeat | 238.96 | 72.98 | 46.73 | 37.06 | 238.99 |
| Development, current UI, control | 366.70 | 118.85 | 80.22 | 40.90 | 366.80 |
| Development, current UI, compact | 329.37 | 84.55 | 65.62 | 39.12 | 329.76 |

All sizes in MiB from Android meminfo. Per launch the peak covers 11 samples, including the menu. Medians use the last six samples. The two compact Release launches bracketed the other three runs. 22/22 observations below 250 there, 0/11 on the current UI candidate. Ten thermal status checks returned zero. Both build types reproduced DE39CBBC → 2CB65BB5 → DE484E4B → EAE494F0. Guest restored after the controls with all three files byte-identical.

The larger benefit is in Graphics and Code. Development Private Other increased from 91.03 to 104.25, offsetting some of the savings. The direct-load probe retained 22,596,740 texture bytes after the change versus 25,784,016 before. Normal menu navigation already cleared the cache. The teardown also covers paths bypassing Go. Current UI paired screenshots shared 99.43% exact RGB pixels with moving elements. This is a spot check. The experiment cannot isolate each switch or guarantee transient peaks. Keep the profile opt-in until device coverage expands. Full-art Release remains unmeasured under the existing pack restrictions.

### Playable compact Guest on Xiaomi

Development Guest ca42574, SHA-256 bda3a17873574fc09f56550c51513788caa0f42bfde9665a0d3c04059a1aab7c, 78,409,840 bytes. Internal QA only. Rescue 17 at seed 1729 with -qaRenderNative -qaMemory on 1220×2712. No ad requests or transactions during measurement. The campaign save archives before and after the session compared byte for byte.

* 1,204.75 seconds, 20 active windows, 153 shots and 51 verified Restart sequences. 72,512 display frames, 60.19 FPS, 60.11–60.24 per minute. P95 frame interval 16.83 ms, max 49.78 ms. No interval over 50 ms. This does not rule out shorter stutters.
* All 80 periodic PSS samples exceeded 250 MiB. Min 311.02, median 325.35, peak 341.57. Median Graphics 96.48, Private Other 99.46, Native Heap 38.27 and Code 50.92. First and last five-minute swap PSS medians were 0.08 and 80.65 MiB. Lower late PSS does not establish a reduction in live resources.
* Unity reserved remained 184.31 MiB. Allocated increased 0.45 MiB, managed 0.38 and texture 1.10. Particle count remained five. Investigate anonymous allocations and SDK residency with matched builds before further changes. Do not infer a full-art Release result by subtracting Development overhead.
* The initial reviewer rejected the extra initial-board census. Updated validation checks this optional sample, enforces increasing order and still requires every restart from 1 through at least 50. The unmodified capture passed reanalysis. Monitor and driver returned 0. Initial wrapper returned 1. All 11 Android reviewer tests passed.

## Native and SDK cost with full UI

Development Guest, Xiaomi 14T, GLES3 at 1220×2712. [Profile code](../Tools/MemoryLab/README.md#native-and-sdk-isolation) and [11 runs with APK hashes](XIAOMI_FOOTPRINT.csv). All 121 memory samples used the same Rescue 1 sequence. Replay fingerprints matched through EAE494F0. Median PSS uses the six settled samples from each launch. Thermal status was zero before and after each sequence. The separate offline control used the same artwork and scripted inputs.

| Configuration | Settled PSS in MiB |
|---|---:|
| Previous Guest control | 328.96 |
| Same payload, clean Gradle repack | 330.49 |
| Smaller Unity allocator blocks | 320.90 |
| Defer WorkManager | 330.04 |
| Smaller blocks and deferred WorkManager | 320.97 |
| R8 debug shrink | 322.16, 318.65 |
| All three switches | 315.74 |
| Smaller blocks and R8, normal startup | 311.09, 309.21 |
| Separate offline build | 282.59 |

Choose smaller blocks and R8 for the internal QA candidate. No reliable improvement from on-demand WorkManager. DEX dropped from 19,286,644 to 8,380,916 bytes. Last-sample Dalvik mapping PSS went from 35.97 MiB on repack to 25.43 and 25.38 MiB. Android Native Heap stayed close to 39 MiB. Do not equate allocator reservations or APK file savings with physical RAM. The offline comparison also includes build and code differences.

Playable APK SHA-256 6a71a2439500bae97aafb2c558d804f15965fb0ff5ed4adae8e8bad670cc2657. Compared with ca42574 Guest, the Android manifest and all 330 Unity data and native library entries outside boot.config match. The APK contains the SDK bridges and QA signer. Google Play connected but returned no prices for the four catalog items. No purchase, sign-in or ad request tested. R8 remains opt-in until the remaining JNI flows have been exercised. No production settings changed.

The Rescue 17 three-shot probe ended at CDBA9D4A, 60.21 FPS across 14.15 seconds, 305.85 MiB post-shot. The subsequent endurance attempt lost foreground during the run. Three samples cannot certify the 20-minute gate. The monitor reported backgrounding while the driver reported an absent final shot. A regression now checks process and focus after the final wait. Original logs retained. 250 MiB remains unmet. Full-art Release remains excluded by VillageImport.

### Guest repeat after focus check

Same 6e7182e APK and 1220×2712 GLES3 Rescue 17 probe. The new run is separate from the first interrupted attempt. Ten complete windows verified from 36,208 timestamps spanning 602.23 seconds, 78 matching shots, 60.12 FPS, P95 16.88 ms, worst 49.78 ms. The driver finished 27 full three-shot restarts including the interval beyond those windows. On Restart 28 the second aim changed from (-0.676254, 4.328026) to (-4.54593, -1.60047) from board B36D2198. Attachment changed from 37 to 75. The monitor also recorded loss of foreground. The input change is unexplained. This is not a matched-input physics comparison. The 20-minute gate did not pass. All three save files were unchanged.

All 43 periodic samples exceeded 250 MiB, min/median/max 275.04/276.55/301.83 MiB. Swap PSS rose to 79.56 MiB. First five-minute PSS median 300.13 MiB with swap median 0.07 versus 332.84 and 0.08 previously. Do not extrapolate a sustained saving from the swapped interval. Unity reserved was stable at 107.07 MiB versus the earlier 184.31. Allocated moved from 46.45 to 46.53. The next full gate needs uninterrupted device availability and input tracing for background transitions.

## Final Xiaomi verification

**RC blocked.** Tested the same full-art Development Guest as the previous run, 6e7182e, SHA-256 6a71a2439500bae97aafb2c558d804f15965fb0ff5ed4adae8e8bad670cc2657. The installed APK matched the local artifact. Native 1220×2712, OpenGL ES 3, Rescue 17, seed 1729. No ad load or purchase. APK, QA certificate, SDK and alignment checks and 34 focused host tests passed. The three save files compared byte-for-byte unchanged. Thermal status was 0 at both checks.

| First 19 samples, 15 s cadence, median MiB | F10 compact | F11 smaller blocks + R8 | F12 same F11 APK |
|---|---:|---:|---:|
| Total PSS | 332.95 | 300.73 | 328.85 |
| Graphics | 96.45 | 81.54 | 91.94 |
| Native Heap | 40.03 | 40.34 | 40.38 |
| Code | 55.24 | 43.40 | 58.29 |
| Private Other | 107.42 | 100.29 | 103.51 |
| Swap PSS | 0.08 | 0.07 | 0.08 |

F12 sampled 328.06–332.75 MiB. All 19 exceeded the target. F11 swap reached 79.56 MiB during the same span. The previous low PSS was not reproduced. The 4.10 MiB difference against F10 is smaller than the variation between launches of the identical APK. Unity reserved remained 111.07 MiB, allocated changed by 0.08 MiB, texture memory stayed at 22.81 MiB. Lower reservations did not guarantee a comparable physical memory reduction.

The driver completed 12 restart cycles ending at CDBA9D4A. Four complete frame windows verified 30 shots and 14,536 frames over 241.50 s, 60.19 FPS, P95 16.85 ms, worst 33.22 ms. The last memory sample was at 285 s. The ADB daemon restarted during capture. The latency query received SIGKILL and the foreground query returned 255. Monitor and driver exited 1. On reconnect the game was foreground at restart 13. The origin of the ADB interruption is unconfirmed. Do not concatenate runs or credit 20 minutes, 50 restarts or a full-art Release pass. Preserve the previous input mismatch as unresolved.
