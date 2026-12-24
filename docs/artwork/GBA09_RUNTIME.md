# Tết QA and integration

Use Unity 6000.3.28f1. Stage approved local inputs per README, including the package in [the contract](GBA09/START_HERE_VI.md). Keep all reference images private. In a Bash shell set UNITY_EDITOR and JAVA_HOME per the Android tools. Use a recent Python 3 with Pillow and PyYAML. Set ART08 to the validated private GBA08 art root, GEMINI to the original 06C ZIP and SDK to the existing isolated PlayIntegration SDK checkout. The reference generator also reads the four Guest layout captures under Builds/G17/avtest. Use a fresh folder for every run.

```bash
OUT="$PWD/Builds/G09/review"
mkdir -p "$OUT"
python3 -B Tools/GBA09/design.py "$ART08" "$GEMINI" "$OUT/Design"
python3 -B Tools/GBA09/prove.py "$OUT/solver" seek 2
python3 -B Tools/GBA09/prove.py "$OUT/solver" verify "$OUT/solver/host/Builds/WinSearch/60x2"
python3 -B Tools/GBA09/check.py "$OUT"
bash Tools/GBA08/qa.sh "$SDK" "$OUT/qa" "$ART08" "$GEMINI"
```

The fourth argument stages 49 pinned slots in a private Guest host. The regular 45-sprite check still runs. Run ProgramChecks.Run and CampaignSmokeCheck.Run on a separate, unmodified Editor host. The discovery host contains an instrumented Editor driver. Use its traces only for Tết. No XML changes or extra ammo. Time Attack searches prove a simulated timing path only. Replay one chapter with varying random seeds and real input before approving balance.

## Runtime contract

- A season is a UTC interval with an explicit chapter list. The proposed window is 23 January to 19 February 2027 inclusive in Vietnam. For each return create a new interval including every old chapter and the new chapter. No Gregorian recurrence for a lunar date.
- Presence of a skin only enables discovery. A QA-only preview opens this chapter in the side-by-side Guest build. Outside that build require a live season or ownership. Original and legacy Christmas remain available as before. Choice is separate from a temporary stage binding. At expiry return to the previous theme on menu entry. A stage in progress can finish. There is no mid-shot save. Completed stages, stars, best points and treasures remain.
- Tet2027.txt fields are mode, mechanics tier, event stage, cover cells or rune list, and 11-column rows. Route by event stage, never by mechanics tier. Stage order controls district and treasure IDs. Stage 6, 12 and 18 are bosses. The first four wins on distinct assigned stages in each district reveal its four treasures. First clear pays five local coins. Live daily goals award three coins once per goal for one win, two wins and four accumulated medals. Midnight is UTC+7. Clock uses local UTC in this prototype. Never treat client time as transaction authority.
- Confirm the next asset batch offline with `python3 -B Tools/GBA09/tet_art.py verify /absolute/path/to/batch`. Hand check licensing, icons, cup rims and readability before importing. Keep optional downloads separate from access. Final art, delivery over Play and actual purchases are not enabled here.

## Commerce release boundary

Use one non-consumable per chapter. The proposed first ID is gba_tet_2027. No SKU was created. A bundle has an explicit immutable list of grants. Reject overlapping paid grants. Use Play-eligible regional offers for returning owners on missing chapters. Do not synthesize prices or discounts. Bind the library on authenticated account changes, supply verified complete inventories only, refresh prices and offer handles immediately before checkout and reject a stale quote. The adapter still needs approved product IDs, a trusted account binding, an authoritative full purchase and revocation feed and durable offline receipts before release. Persist entitlements before acknowledgment. No consumable wallet credits from season ownership. An empty verified inventory revokes, a network failure does not. Preserve guest progress on conflict. Local tests cover these decision rules, not a live purchase.
