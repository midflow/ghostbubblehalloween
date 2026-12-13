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
