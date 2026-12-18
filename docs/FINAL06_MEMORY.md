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
