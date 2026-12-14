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
