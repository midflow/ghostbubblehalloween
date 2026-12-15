# Level design
Keep Resources/Levels/1.txt through 99.txt byte-stable. Author 11 × 70 staggered XML. GM 0/1 selects Vertical/Rounded, COLORS 2–5, LMT positive, STAR1 < STAR2 < STAR3 positive. Tile 0 is vacant, 6 samples the palette. See TECHNICAL_ARCHITECTURE for other codes. Never author runtime wax damage codes. Use one 7 only for Rounded and at least six top targets for Vertical. Opening shots are comma-separated colors present on the board.

LegacyLinks.txt records level, original disconnected count and zero-based empty cells to fill with tile 6 after palette selection. The 25 sparse layouts contain 1,430 initially unanchored tiles. The additive repair uses 201 connectors on paths from anchored cells to isolated components. Original XML remains the rollback reference. Review levels 27, 41, 51 and 52 especially for pacing and remaining budget. For each new level validate the original and effective layout, check markers and unlocks, then replay seeded wins without boosts, blind playtest, and tune failed openings. No solver claim from connectivity.

S05 target chapters in order are Pumpkin Village, Moonlight Forest, Ghost Mansion, Witch’s Candleworks, Stone Graveyard, Haunted Clocktower, Forbidden Library, Frozen Hollow, Midnight Carnival and Shadow Kingdom. Introduce a rule safely, require it, then combine it with familiar pressure. Carry forward the first five lessons, wax at 56 and stone at 70. Require editor round-trip, solver traces, chapter rewards and campaign completion tests before expansion.

## Mode boards

Each line in Assets/SweetHalloween/Resources/ModeBoards.txt contains mode, stage, compatibility route ID, cover cells (comma-separated or a dash), and slash-separated rows of eleven cells. A dot is empty. Digits 1–5 are fixed colors. The stable route ID selects vertical scene metadata and replay filenames. It does not select campaign geometry. Any geometry change needs new contact checks. Keep the historical Rescue 12 fixture separate.

- Rescue places three captives along independent hanging columns. Vary the depth of each web and the accessible cuts above it.
- Precision alternates ramps, notches and narrow openings. Medal par follows a verified seed-1729 win plus one introductory shot of margin on stages 1–17. The 12-shot limit stays fixed.
- Boss uses mirrored wings around a deeper core. Shield pressure accelerates at half health. Review counterplay before increasing health.
- Endless alternates rising and falling ridges, with denser later boards. Wave 31 returns to mask 1 under the tighter budget. Track survival beyond two rotations before signoff.

## Draft calibration

Run Tools/DraftBalance.py in three fresh Builds subdirectories with default options, --limited and --holdout. Run Tools/RateDrafts.py FULL LIMITED --apply after the first two and before the holdout. Group their filtered outputs under full, limited and holdout, then run Tools/CheckBalance.py on the parent. Run Tools/ReplayLosses.py with a fresh Builds host path and the limited folder before CheckBalance.py. Preserve the original non-win exits. Run Tools/DraftCadence.py with a fresh Builds path and the full folder. Preserve every loss. The deliberately restricted policy uses a five-degree grid without swaps or special casts. It is a sensitivity test. It does not estimate a human win rate.

Require identical cumulative scores on every turn of each search/replay pair. Keep the first medal reachable, use the fifth sorted sample for three stars and cap the middle band at the midpoint. Use the settled total including the campaign spare-shot bonus. A Hard tag means at least two restricted losses, or one loss with both wins finishing within one shot of the limit. Review 133, 135, 140 and 149 with players before promotion.

## Original campaign ratings v1

The XML budget, first star and score formula are fixed. New attempts on IDs 1–99 load CampaignStars.txt. A checkpoint without a version uses the XML thresholds until the next attempt. Never recompute historical bests. Additional modes and draft ratings are independent.

For each level sort wins from strategies 0 and 4 on seeds 1729, 42 and 2026. Use index floor(2(n−1)/3), rounded down to 50, for three stars. Preserve the opening tutorial cap of 15000. Two stars cost 75% of that threshold rounded down to 50. No boosts from inventory. Policy 8 uses five-degree increments, no swap or special. It is a contrast group, excluded from fitting. Inspect CAMPAIGN_STARS.csv for sparse wins and tight spreads. A three-star witness is a reachability check only. Compare first attempts and retries from human players before release.

Reproduce from a clean licensed host with private packs and UNITY_EDITOR set. Use empty output folders. For each p in 0, 4, 8, run `python3 -B Tools/StarTrials.py Builds/sample/p$p $p 1729,42,2026 --legacy` after creating the sample parent. The optional two-argument calibration invocation (script and sample root) rewrites thresholds and report. For verification use fresh replay and hold parents, then run:

```sh
for p in 0 4 8; do
  python3 -B Tools/StarTrials.py Builds/replay/p$p "$p" 1729,42,2026 Builds/sample/p$p || exit 1
done
for p in 2 8; do
  python3 -B Tools/StarTrials.py Builds/hold/p$p "$p" 1337,314159 || exit 1
done
python3 -B Tools/CalibrateStars.py Builds/sample Builds/replay Builds/hold
```

A batch containing exhausted shots returns Unity exit 1. The trial verifier requires the full terminal set, exact exit status and zero exceptions or contact drift. It compares every replay input, board hash, bank count and running score. Keep failures alongside successes.

### Expanded sample for rare awards

The first pass (09353714) flagged the IDs with no three on policy 2 at seeds 1337 and 314159. StarFollowup.py runs alternate strategies on those IDs, then five fresh seeds for the remaining group and two strategies on ten fixed seeds for the last four. STAR_STUDY_V1.csv reports this **adaptive** sample. Counts differ by ID. Do not treat it as a player success rate.

StarStudy.csv freezes 121 wins on 31, 55, 76 and 83. Where the first threshold yielded fewer than 10% threes in at least 30 full-policy wins, use that larger cohort with the same order statistic. Only 55 and 76 qualify. Seeds 1337 and 314159 are now controls, not independent validation for these two. Run `python3 -B Tools/StarValidation.py Builds/post` for 12 disjoint seeds per corrected stage. Keep all results. StarWitnesses.py takes the evidence stars folder and a CSV destination to index a winning sequence per ID. Each input contains angle in degrees, swap flag and special slot mask separated by slashes.
