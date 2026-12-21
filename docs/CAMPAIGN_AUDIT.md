# Campaign workshop and model audit

Use **Tools → Ghost Bubble → Campaign workshop** to load linked boards 1–99 or staged drafts 100–150, paint cells, validate, step, swap and solve. Export creates a new XML file only. The staged boards stay outside Resources and the map. The 99 original level files remain the campaign source.

[Candidate data](../Tools/Campaign/Candidates.tsv) contains one title and playtest intent per ID. Forbidden Library ends with 100–105, followed by Frozen Hollow 106–120, Midnight Carnival 121–135 and Shadow Kingdom 136–150. Each slash separates 11-cell rows from the top. A dot means empty, 1–5 are colors, 6 draws a color, 7 anchors Orbit, a–e encode wax and # is stone. Empty trailing rows pad to 70. The loader checks each new silhouette against earlier effective boards. Budgets allow five extra shots over the longest sampled winning run, three for Hard, with a ten-shot floor. The third star initially tracks the best sampled pop score. Revisit these estimates with independent seeds and human testers before promotion.

Run **Tools → Ghost Bubble → Audit campaign** or use Unity batch method `GhostBubble.Campaign.CampaignAudit.Run`. Inspect `Builds/CampaignAudit/audit.csv`, `summary.txt` and the per-layout seed traces. The audit rejects disconnected drafts, invalid stars, a modified replay and shooting beyond 58°. It round-trips normalized XML and checks the resulting board and phase after replay. Traces record angle, swap, color, snap cell, bank count, before/after hashes, cumulative pop score and phase.

## Standalone model results

Unity-bundled Roslyn and Mono, seeds 1729, 42 and 2026. Greedy search retries up to 32 deterministic perturbations on failure. Every run uses zero inventory.

| Layout | Model wins | Budget exhausted |
| --- | ---: | ---: |
| 99 effective boards | 280/297 | 17 |
| 25 affected originals before links | 68/75 | 7 |
| Same 25 with links | 66/75 | 9 |
| 51 staged drafts | 153/153 | 0 |

The 25 disconnected boards had 1,430 detached cells before 201 links. Levels 33 and 41 lost a model win at seed 1729 after linking. Prioritize those for device comparison. Effective 32, 38, 48 and 53 exhausted all three budgets. Levels 33 and 37 missed 1729 and 2026, and 41 missed 1729. Compare authored TXT with archived TMX for 1, 24 and 28 before using archives as references. Only 55 IDs had a TMX to compare.

All 525 traces replayed in the reference model. Search failures leave solvability open. The simulation uses a settled viewport, integer angles, up to two banks and approximate rotation. It excludes in-flight movement, pot bonuses, inventory, new covers and extra goals. Unity Play Mode, Android input parity, lesson clarity, real score thresholds and difficulty remain unverified by this audit.

## Budget sensitivity
After the normal audit, set UNITY_SCRIPTING to the Editor Contents/Resources/Scripting folder and run `bash Tools/Campaign/Study.sh`. It probes only failed IDs on eight seeds, retains 33 strategies and replays each winning trace in a separate model with up to 40 extra moves. See Builds/BudgetStudy/results.csv. Original budgets and canonical gate results are unchanged.

|ID|Authored|Sampled winning moves|Within budget / 8|
|---|---:|---:|---:|
|32|25|28–48|0|
|33|25|13–37|5|
|37|25|16–36|3|
|38|25|34–51|0|
|41|25|15–26|5|
|48|10|9–25|2|
|53|25|31–48|0|

Prioritize opening and reachability reviews for 32, 38 and 53. These ranges describe the search and do not establish minimum solutions or justify changing the live budgets.

Run CampaignSmokeCheck.Run in a dedicated batch Editor without -quit, adding -campaignSeed 1729 and one of the following flags. Run normal QA separately.

* `-compareTrace` requires fresh CampaignAudit CSVs. It drives the actual launcher and swap callback until the first unequal color, cell, board hash or phase per level. It exits nonzero for any mismatch. It does not compare score or bank count.
* `-castMatrix` runs all singles and unordered pairs on alternating obstacle boards 56 and 70. It checks single consumption, board change, pulse and cleanup. Aiming at an obstacle does not guarantee that the shot hit that obstacle. Audio, haptics and all cover combinations need separate validation.

## Physics-backed replay

Use `UNITY_EDITOR=/path/to/Unity bash Tools/ReplayParity.sh` from a dedicated checkout after restoring the private art and TMP resources. This **additional** test uses the reference Editor viewport, seed 1729, and the seven immutable CSVs in Tools/Campaign/ReplayInputs from the b7ab0f13 audit. The input contract is the full ordered angle and swap sequence, with a settled launcher. Other columns in those historical files describe the old geometric estimates. Do not rewrite those files to bless a run.

1. With -compareTrace -physicsReplay, the Editor waits for the existing launch animation to settle. It copies colliders, material, pose, scale and layers into an isolated PhysicsScene2D before each shot. A bounded simulation predicts the first contact and side-wall count. It uses the live board for nearest-cell lookup. A separate CampaignSolver initialized from the linked XML evolves its own seeded colors, occupancy, match, fall, target credits and session. It logs its forecast **before** the real launch. Failure anywhere aborts certification. The copied scene has no score, inventory or reward handlers.
2. With -compareTrace -verifyForecast a second Editor uses the saved predictions, without a probe or new solver. It checks original angles and swaps, turn sequence, color, pre/post fingerprints, exact attachment, side-wall count and phase. CheckPhysicsReplay.py verifies both log streams including order and total shots. Both processes must exit 0. Never use a leftover file after a failed run.
3. A result of Ready at the end of an input sequence is an incomplete attempt. A prediction that matches a loss is still a loss. Neither is completion evidence. Pop score excludes moving bonus objects and pot scores. Exact score parity is outside this test.

The fast standalone Cast still estimates collision and projection. Its model results, including apparent wins, are proposals. The original -compareTrace diagnostic remains available to measure its errors. Physics-backed certification requires an actual Unity scene and does not certify different viewports, arbitrary animation timing, other seeds, portals, live rotations or complex objectives. Only the QA Editor runs the probe. No runtime colliders are resized.

The first successful independent replay on f17feb0 is pinned in Tools/Campaign/PhysicsBaseline. Future runs compare every forecast row against this separate baseline, even if both new Editors agree. A drift requires reviewing the first changed transition, never an automatic baseline refresh. The CSV banks column counts side-wall contacts only. Target rail attachment is terminal for a shot. The legacy reward flag is kept separate.

|Level|Shots|Swaps|Side contacts|Model result|Unity result|
|---|---:|---:|---:|---|---|
|32|25|14|6|Lose|Lose|
|38|25|6|8|Lose|Lose|
|48|10|5|3|Lose|Lose|
|53|25|12|4|Lose|Lose|
|33|21|8|9|Win|Ready|
|37|25|9|9|Lose|Lose|
|41|22|6|10|Win|Ready|

The launch animation changes a projectile's collision scale. The QA player waits until that animation finishes on each shot. No animation is skipped or forced. In the original test, level 32 started with radius near 0.27, compared with 0.15 after settling. The original layer check also reflected the aim line off the vertical top border. The corrected preview stops there, as the launcher does.

## Unity winning inputs

Run `bash Tools/VerifyWins.sh` with the same dedicated Editor as ReplayParity. This gate always replays the CSVs without planning. For discovery use the same Unity invocation with `-seekWins` instead of `-verifyWins`. Optional `-winLevels 33,41` limits a diagnostic run and `-strategy 1` perturbs candidate rankings. Only winning discoveries write to Builds/WinSearch. Use a clean output directory and check the run log before promoting any file. Never regenerate the frozen parity inputs from these.

The closed-loop search samples integer angles from −60 to 60 in a local Physics2D scene with a fresh body per ray. It ranks swaps, matches, detached groups, objectives and earned casts on a scratch board. Only the live session advances the state. This heuristic targets these seven vertical boards without covers. It cannot certify general solvability or human difficulty.

At seed 1729 discovery and independent replay agreed on 87 real launches. First 33 (9/25), 41 (14/25), then 32 (22/25), 38 (23/25), 48 (4/10), 53 (11/25), 37 (4/25). No grants or purchases. The initial variable-frame 41 trace diverged at turn 8 (43 vs 54). Vertical scrolling stops on a frame boundary. These fixtures use Editor capture delta 1/60 and time scale 2. Variable cadence and device equivalence remain open.

Tools/Campaign/UnityWins CSV columns in order are degrees from vertical, swap bit, selected slot mask, color, opening hash, attached or cast cell, wall contacts, resulting hash, credited targets, packed inventory, remaining shots, phase. CheckWins cross-checks live SHOT events, actual angles, earned inventory, opening fingerprints, objective and XML budgets. The batch enters the normal launch method directly. Touch acquisition is outside this test.

The planner's proposed impact cell matched 85/87 times. Two special shots selected a neighboring bubble in live play (41 turn 10 predicted 31, observed 30 and 32 turn 11 predicted 180, observed 169). Both verification processes reproduced the live values and all subsequent hashes. The raw physics estimate should not be used as an offline certificate. Compare a successful search and a separate replay with `python3 -B Tools/CheckDiscovery.py Builds/Program/discovery.log Builds/Program/wins.log`. Both logs need matching .exit files. Run `python3 -B Tools/CheckCasts.py Builds/Program/casts.log` against a separate batch with `-campaignSeed 1729 -castMatrix` to check the controlled grants. Those fixtures cannot be counted as earned wins.

## Same-step Special contacts

The old probe saw 31,31,30 on level 41 turn 10 and 180,180,169,169,169 on level 32 turn 11. A projectile and bubble can each have several colliders. The live scene chose 30 and 169. Callback arrival order is not a reliable tie-break across separately constructed physics scenes.

For a Special, collect the first contacting fixed step only. An occupied cell takes precedence over the ceiling. The smallest stable occupied ID wins ties, independent of callback order or duplicates. Flush before another physics step or before Update resolves the session. Normal shots keep the existing contact and nearest-empty attachment path. No radius, velocity or grid changes.

With the Editor closed and UNITY_EDITOR configured, use fresh directories under Builds.

```bash
bash Tools/VerifyContacts.sh Builds/ContactRegression
bash Tools/ContactMatrix.sh Builds/ContactMatrix
bash Tools/ReplayContacts.sh Builds/ContactMatrix
```

The first command checks the 87 frozen inputs with predictions enabled, then searches and verifies new routes in separate processes. VerifyWins.sh remains the probe-free gate. The matrix tests 41 and 32 at seeds 1729, 42 and 2026, capture steps 1/30, 1/60 and 1/120 seconds, time scale 1. These are simulated intervals. Each search may explore three distinct deterministic rankings in fresh sessions with the original budget. Only a terminal loss permits another attempt. All failed trajectories stay in the evidence and their predictions must match too. ReplayContacts reads the newly discovered routes under Builds/WinSearch before another search can overwrite them. It requires the winning steps to match exactly at the corresponding cadence. Never promote generated CSVs over UnityWins automatically.

The new seven-board search uses the same three-ranking bound. Its 133 transitions include two 25-shot losses on 38. The remaining 83 shots replayed independently. CheckContacts validates losses before extracting winning sequences. The historical 85/87 result above predates this change. The original two errors now cause the audit to fail.

|Seed|41 shots at 30 / 60 / 120 Hz|32 shots at 30 / 60 / 120 Hz|
|---|---|---|
|1729|18 / 18 / 18|14 / 14 / 14|
|42|6 / 6 / 8|12 / 12 / 12|
|2026|15 / 15 / 15|21 / 18 / 24|

All 410 search predictions matched the observed cells and wall counts. Six losses occurred on 32/2026 before the third ranking won at each cadence. All 260 winning inputs then matched independently. Three of six board/seed combinations used different routes across cadences. For example, on 41/1729 turn 6, the rail was at 6.2769, 6.2488 and 6.2773. The corresponding selected angles were 29°, 27° and 29°. Each landed at 65. This comparison includes independently chosen inputs. It does not measure replay of a single input stream across different rates.

For a combined QA bundle, use the clean Run-QA output directory as the parent of contacts/ and place the VerifyContacts output in contacts/regression and both matrix outputs in contacts/matrix. After device capture and the existing replay and casts gates, include the contacts argument in BundleQA.py. The bundler checks raw contact logs locally and exports selected events, replay CSVs and verdicts. The original pins remain in Git.

## Cross-cadence replay

Use `bash Tools/CrossCadence.sh Builds/CrossCadence` with a dedicated Editor and a fresh directory. Tools/Campaign/CadenceInputs holds six frozen 30 Hz winners from the fb94b20 runtime. The script uses these same files for every cadence. It never loads per-rate search output. Keep these, the older UnityWins and PhysicsBaseline independent. Never regenerate fixtures to dismiss a regression.

At bb042c1 the unchanged 30 Hz routes failed in four of nine Editor processes. At 60 Hz on 41/1729 turn 9 the attachment changed from 41 to 53 despite an identical resulting hash. At 120 Hz on 41/42 turn 4 it changed from 12 to 24. At both 60 and 120 Hz on 32/2026 turn 13 it changed from 32 to 43. Failed processes stop on the first difference.

Vertical scrolling used the first rendered sample beyond the rail stop. The corrected path computes the terminal fraction once from the legacy 30 Hz curve, then interpolates to that fixed endpoint using elapsed game time. The 30 Hz choice preserves established positions, including 60 Hz capture at time scale 2. It does not change the fixed physics step or impose a rendering cap. The gate compares the entire shot row, predicted contact, wall count, actual angle, launcher and rail. Logged positions are rounded to four decimals. This is Editor cadence simulation with time scale 1. Device performance, screen changes during a shot and touch precision are separate tests.

At 83f2336 all 258 launches reproduced the frozen rows. Within each seed all reported aim, contact-plan, shot and result lines matched exactly, including rounded launcher and rail coordinates. Shots used on 41 / 32 were 18 / 14 at seed 1729, 6 / 12 at seed 42 and 15 / 21 at seed 2026. The same counts apply at all three cadences. TestCadence rejects changes to rail, origin, swap, contact, angle, cadence, budget, earned award and planning mode. This result supersedes the previous differing-cadence limitation for these fixtures only.

For packaging use a fresh cadence/ directory under the QA run as the CrossCadence output. Include the cadence argument to BundleQA.py. Optional cadence/before/ logs must have a source SHA and identical input hashes. The archive verifies each captured fixture digest against the repository.
