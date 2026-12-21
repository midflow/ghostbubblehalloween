Baseline and ART03 checksum audit passed. QA only.

Draft PR #3 tracks the QA branch above ART-01. Runtime feb6016 passed pinned import, Android export, offline host checks and seven Unity wins. The prior shared gameplay revision passed parity for 153 inputs and cadence sweeps for 32/41. Android touch testing reproduced an incorrect zero gem label on cold startup, overlapping mode/help text and tight VI settings labels. Follow-up changes use the existing saved counter, reserve label space and normalize texture settings in the disposable host. See GBA04_NEXT_ACTION.md for restore and remaining gates.

## Handoff • PARTIAL_IMPLEMENTATION

APK source 2cb39e6e, built by qa.sh in an isolated Unity 6000.3.28f1 host. Version 2.0.0 QA 8, IL2CPP ARM64 GLES3. APK SHA-256 11e3bec45fe8dda12c126348b3ed68fe4f5d39ba75bf8ddb18d2dbff2320dc58. Android signature verification, 16 KB ZIP and native library alignment passed. Two disposable offline API 35 emulators accepted the update. No Production 11 changes. No live transaction or upload.

- Unity offline host checks, seven winning replays and 11 rejection controls passed on this source. Staged XML validation counts 150 unique layouts, including 51 candidates only in QA. Model wins were 284/297 original and 153/153 candidate runs. PowerShell gate NOT_RUN because pwsh is unavailable.
- Android guest captures show three themes, EN/VI nine-card selectors, settings, shop and gem entry points, Boo, Ghost Orbit, Rescue and Boss. A Classic 1 run earned Rainbow and Pumpkin, selected both and won at 16,560 points. Three stars, level 2, 65 coins and five gems were observed. Balances survived cold restart. The earlier cold-menu discrepancy is fixed.
- 39 final APK one-off emulator PSS samples ranged 183.4–217.2 MiB. The 1,205 s session was on feb6016 before final UI and texture overrides. Rescue 1, 64 restarts, 192 swipe inputs, peak PSS 212.16 MiB, Graphics reported zero. SurfaceFlinger window median 60 FPS and P95 18.19 ms. These observations do not certify the hardware budget or sustained performance on the final revision.
- Repeated import passed with 311 bindings. ASTC metadata matches all slots. Atlas V2 generated 25 groups in a separate experiment. Cold Editor shutdown failed with exit 132 in Unity analytics dispatch. Warm repeat exited 0 and all atlas GUIDs matched. Leave atlases opt-in pending a residency comparison.
- Visual coverage incomplete for the 45 references, full shop cards, companion artwork, Flame transitions, paired effects and assisted states. Review the private matrix and recordings before extending acceptance. The release package identity, signing and production services remain untouched.

## QA follow-up · review coverage

The ART03 gallery now uses four Play pack cards, a separate local exchange, six companion cards and unlock details. A purchase still requires the existing isolated wallet and a fresh quote. Production commerce and release content remain outside the QA build. Theme selection checks the preview and background before saving. A repeat win without new currency explains the first-clear rule.

Unity 6000.3.28f1 batch Play Mode, seed 1729, disposable Android host. Tools/GBA04/casts.sh passed six singles and 21 pairs with supplied slots on levels 56 and 70. The pool reserves 18 of 40 entries for casts so a burst of pops cannot recycle the effect. Tools/GBA04/review.sh captured 19 distinct views. Rescue 4 depleted 7/7 to zero and offered relief after seven shots. Precision 5 lost on a straight shot. Survival overflowed after 10 shots and 10 rows. The first automation attempt tried to shoot during impact hold. It now waits for BoardBusy to clear. No gameplay delay was removed.

Five payment outcomes use injected catalog states in a labelled Editor preview. Empty collection and two theme feedback states are isolated renderer cases. They do not prove store callbacks, asset failure recovery on a device or an attainable empty album.
