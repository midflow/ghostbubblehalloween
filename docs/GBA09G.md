# GBA-09G v2 · Xuân Phú Quý

Guest QA only, package `com.midflow.ghostbubble.qa`. Runtime `3790af6b3c296b092ae4031a244206b316edef78`. Baseline data at `632f13958d79aae36e36267b0735ef3a51628c57`, earlier F2 runtime `803ee17f552a294606833a8d7f7bba2bcc99c090`. No release track, signing, catalog, campaign or live service changes.

## Play contract

Choose Tết from Home. The three districts and festival journal remain accessible without applying the skin globally. A player must explicitly open the rule sheet. The chamber displays remaining links, armor tier, HP, queue, trades and spells. Missing a target updates the turn and resource state normally, including the existing rage rule. It never reveals whether a continuation can still win. Only a removed link triggers a hit reaction. The game persists a shot once before flight and displays the outcome after visual resolution, with zero links taking precedence on the last turn. No solver, trace or move table ships with the APK.

A QA shortcut can enter a locked seal. It is visibly labeled QA and deliberately grants neither checkpoints nor rewards. An earned chamber stores executed actions. The four changed boards use revision 2. When a revision 1 checkpoint exists, replay its history against TetSealsF2 and keep that revision until the session ends. Reject a mismatched or illegal history. Existing regular Tết modes store completion rather than mid-shot sessions.

## Design and evidence

[Paired stages](evidence/GBA09G_COMPARISON.csv) and [policy medians](evidence/GBA09G_POLICIES.csv). The four alternate routes change the order of two anchors after a common prefix. They leave further decisions about held color, angle or spell. They do not recover a complete miss. All seven budgets and physics constants are unchanged.

| Stage | Tactical paths | Lower bound and witnessed shots |
|---|---:|---:|
| 5 | 2 | 7 |
| 6 | 2 | 10 |
| 10 | 1 | 9 |
| 12 | 2 | 13 |
| 15 | 1 | 12 |
| 17 | 2 | 14 |
| 18 | 1 | 16 |

The search admits any existing chain end even if physically hidden, plus a miss. It enumerates legal swaps and cast masks. At most one link falls per shot. Initial links equal budget, so clearing earlier is impossible. The only resource cut discards a node with more links than shots. A cache keyed by chain lengths, turn, held color, swaps and magic is scoped to the immutable board. Distinct prefixes still count separately when they share a suffix. Enumeration stops at three or exhaustion. Counting paths does not depend on sampling angles. In the accepted set all action strings differ in target order. Their upper bounds match 11 Unity witnesses. The narrowest sampled contiguous window spans 3.35 degrees. The certificates include 1,430 alternative actions counted per route, with common prefixes repeated, and 3,000 per-shot Play Mode checks (125 × 6 seeds × 4 clocks). These seeds do not vary seal ammunition.

Stages 3 and 8 now use four colors, staggered gaps and 5/6 damaging shots respectively. Both retain 12 shots. Across 300 random trials per stage the wins changed from 224 to 2 and 172 to 0. The planner won 30/30 seeds on each, with median 5 and 6.5 shots. No 2–3 shot wins remained there. Stage 7 tests hanging side groups. Stage 11 retains its clock challenge. Stage 13 remains a relief stage with short rescues and merits human playtesting. Its random wins rose from 14 to 26 of 300. At stage 16 the planner lost seed 1634 but the largest-group policy won it. At least one earned strategy won on every sampled regular stage and seed. No human win rate or exhaustive proof for the regular boards is implied.

## Reproduce on a dedicated Mac

Use Unity 6000.3.28f1 with Android support. Follow the repo setup for TMP and local baseline assets. Keep private inputs outside Assets. Set UNITY_EDITOR to the Editor executable, use a fresh absolute output below Builds/G09 per command, and keep at least 30 GB free.

1. Extract the private delivery. Set BASE to its private/base and AB to private/AB. Run `python3 -B Tools/GBA09/tet_art.py verify "$AB/A"` and repeat for B. [Import inventory](artwork/GBA09/G09G.csv) pins each source. The 5 assist masks in BASE are byte-identical to the original masks. ReleaseArt composites these against the matching new balls on the temporary host. The original controls supply pressed/disabled states and sliced faces where the proposed replacement was flat. Commercial rights remain pending.
2. Use a previously staged local SDK host as SDK, without putting credentials in the bundle. Run `bash Tools/GBA08/qa.sh "$SDK" "$OUT" "$BASE" "$BASE" "$AB"` then `python3 -B Tools/GBA09/check_import.py "$OUT/sdk" "$OUT/import.csv"`. The fifth argument opts into the 94-slot Guest build. Without it the old four-argument workflow still takes the approved 06C archive. Do not use the Guest output as a Play upload.
3. Run `bash Tools/GBA09/Seals/run.sh "$PROOF"`. Run `bash Tools/GBA09/qa_upgrade.sh "$UPGRADE" "$F2/contacts.csv" "$PROOF/contacts.csv"` on the external inputs. The upgrade gate stages its Editor test outside the shipping project. It exercises losses, checkpoints, ProfileStore.SaveCritical, actual cast replay, unlocking and duplicate first-clear prevention. Prerequisite stages alone are fixture data. Dailies are independently covered by SeasonChecks.
4. Run `python3 -B Tools/GBA09/study.py "$AFTER" 2`. For the paired baseline run the same harness from a clean F2 export with the G study tool copied in, then `python3 -B Tools/GBA09/compare_g.py "$BEFORE" "$AFTER" "$F2" "$PROOF" "$RESULTS"`. Workers affect scheduling only. Policies 0–9 choose legal scanned inputs using controller randomness independent of board randomness, 10 favors large groups and 11 uses the existing planner. Expected bot defeats give batch exit 1. The harness still requires the exact exit/outcome agreement, an input trace of matching length, no contact drift and every required trial. Do not use the historical F2-only summary tool on multi-route results.
5. On an authorized dedicated SM-G998B only, navigate to a fresh Boss 6, confirm the safe-area center and run `python3 -B Tools/GBA09/soak_seals.py --exclusive-samsung "$RUN" "$CENTER" >"$RUN.log"`. Stop on loss of focus. Use `--metrics "$RUN"` for deduplicated SurfaceFlinger presentation intervals and 100 PSS samples. The device display setting remains untouched.

## Android evidence

The AVD ran API 35 with the Guest APK. The capture set includes 720×1280, 720×1600 and 540×1260, English and Vietnamese, all three maps, their journals and manual help. Ten complete recordings include a first miss and Pause, a last miss, all four recoveries and both outcomes for each boss. Route B receipts are compared with the final turn, not a screenshot of a dialog. The pair probe grants two spells on the isolated emulator, then requires a real shot, both charges consumed, changed board and cleared pulse. It covers 21 pairs. The separate cup fixture emits 22 visual drops across five lanes at two speeds, with no extra score from rendering. It does not measure natural spell frequency or prove a wallet transfer. Run `python3 -B Tools/GBA09/verify_guest.py "$CAPTURE"` on the raw capture tree. Screenshot checks only verify dimensions and PNG integrity. Review visuals and language separately.

In case of host ADB transport instability use a single shell instead of multiple short sessions. Confirm the authorized dedicated SM-G998B, logical 1080×2400 display, Guest window, initial Boss 6 QA practice state and the current controls first. Do not use on other layouts. Keep the handset exclusive. Android checks the package, process and focused window before each injection.

```sh
adb -d shell -T sh -s < Tools/GBA09/device_soak.sh > "$RUN.stream" 2> "$RUN.err"
python3 -B Tools/GBA09/soak_seals.py --parse "$RUN.stream" "$RUN" > "$RUN.json"
```

Use a fresh output stem per attempt. The parser separates PSS, frame and unique Retry receipts. Require a clean exit, 1,200 seconds of monitoring, uninterrupted process, 17/17/16 retries on stages 6/12/18 and two memory samples per retry. Do not combine partial series. Intervals are deduplicated across overlapping SurfaceFlinger windows. The first window is excluded and observation coverage is reported separately. The peak is a sampled value.

The final single-shell Samsung series ran 1,203.18 s from first guard through DONE, with 50/50 verified Retry actions and 200 shots in one process. At the unchanged system setting 1080×2400, 71,593 frame intervals covered 1,199.45 s. Observed 59.69 FPS, 16.82 ms P95, 111 intervals above 50 ms and 66.71 ms maximum. Across 100 PSS samples, median 239.80 MiB and peak 245.02 MiB stayed under 300 MiB. The device has a 1440×3200 panel. That setting and the store build with ad SDKs were not measured. Earlier host-side attempts stopped on ADB errors after 8 and 25 retries and are excluded. No user settings were changed. The Guest process was stopped after the dedicated run.

The emulator also completed regular Tết 1 three times from the map without granted spells, restarting the app between wins. The same seven touches with the same swaps and earned pair produced identical per-shot cells and fingerprints, 4,380 points and 2 stars. The first settlement was +8 (first clear and one daily), the next +6 (two new dailies), then no new reward. Stage 2, all paid mission flags and the first treasure persisted across relaunch. On the way to this touch trace, the regular-stage bot's nominal angles mapped to different cells at turn 2 (32 instead of 31) and, after retargeting, turn 3 (36 instead of 25). Keep this as a cross-input discrepancy to investigate. The Android trace is independent of the bot solution. Neither test establishes general angle parity for regular stages. Old chamber checkpoints were verified in isolated Play Mode, without installing F2 on a personal device.
