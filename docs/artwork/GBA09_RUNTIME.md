# Tết QA and integration

GBA-09F2 supersedes seven rows. [Run the fixed-queue gate](../GBA09F2.md) alongside the eleven regular stages below. The 18-stage mixed-mode scores further down are historical. A released seasonal run now saves each resolved seal action independently of ordinary campaign saves.

Use Unity 6000.3.28f1. Stage approved local inputs per README, including the package in [the contract](GBA09/START_HERE_VI.md). Keep all reference images private. In a Bash shell set UNITY_EDITOR and JAVA_HOME per the Android tools. Use a recent Python 3 with Pillow and PyYAML. Set ART08 to the validated private GBA08 art root, GEMINI to the original 06C ZIP and SDK to the existing isolated PlayIntegration SDK checkout. The reference generator also reads the four Guest layout captures under Builds/G17/avtest. Use a fresh folder for every run.

```bash
OUT="$PWD/Builds/G09/review"
mkdir -p "$OUT"
python3 -B Tools/GBA09/design.py "$ART08" "$GEMINI" "$OUT/Design"
python3 -B Tools/GBA09/prove.py "$OUT/solver" seek 2
python3 -B Tools/GBA09/prove.py "$OUT/solver" verify "$OUT/solver/host/Builds/WinSearch/60x2"
python3 -B Tools/GBA09/check.py "$OUT"
bash Tools/GBA09/Seals/run.sh "$OUT/seals"
bash Tools/GBA08/qa.sh "$SDK" "$OUT/qa" "$ART08" "$GEMINI"
```

The fourth argument stages 49 pinned slots in a private Guest host. The regular 45-sprite check still runs. Run ProgramChecks.Run and CampaignSmokeCheck.Run on a separate, unmodified Editor host. The discovery host contains an instrumented Editor driver. Use its traces only for Tết. No XML changes or extra ammo. Time Attack searches prove a simulated timing path only. Replay one chapter with varying random seeds and real input before approving balance.

## Runtime contract

- A season is a UTC interval with an explicit chapter list. The proposed window is 23 January to 19 February 2027 inclusive in Vietnam. For each return create a new interval including every old chapter and the new chapter. No Gregorian recurrence for a lunar date.
- Presence of a skin only enables discovery. A QA-only preview opens this chapter in the side-by-side Guest build. Outside that build require a live season or ownership. Original and legacy Christmas remain available as before. Choice is separate from a temporary stage binding. At expiry return to the previous theme on menu entry. A stage in progress can finish. There is no mid-shot save. Completed stages, stars, best points and treasures remain.
- Tet2027.txt fields are mode, mechanics tier, event stage, cover cells or rune list, and 11-column rows. Route by event stage, never by mechanics tier. Stage order controls district and treasure IDs. Stage 6, 12 and 18 are bosses. The first four wins on distinct assigned stages in each district reveal its four treasures. First clear pays five local coins. Live daily goals award three coins once per goal for one win, two wins and four accumulated medals. Midnight is UTC+7. Clock uses local UTC in this prototype. Never treat client time as transaction authority.
- Confirm the next asset batch offline with `python3 -B Tools/GBA09/tet_art.py verify /absolute/path/to/batch`. Hand check licensing, icons, cup rims and readability before importing. Keep optional downloads separate from access. Final art, delivery over Play and actual purchases are not enabled here.

## Commerce release boundary

Use one non-consumable per chapter. The proposed first ID is gba_tet_2027. No SKU was created. A bundle has an explicit immutable list of grants. Reject overlapping paid grants. Use Play-eligible regional offers for returning owners on missing chapters. Do not synthesize prices or discounts. Bind the library on authenticated account changes, supply verified complete inventories only, refresh prices and offer handles immediately before checkout and reject a stale quote. The opt-in Internal adapter keeps a signed, account-scoped receipt. Release still requires approved product IDs, trusted verification, real purchase and revocation tests, and review of offline behavior. Persist entitlements before acknowledgment. No consumable wallet credits from season ownership. An empty verified inventory revokes, a network failure does not. Preserve guest progress on conflict. Local tests cover these decision rules, not a live purchase.

## Guest evidence · 24 December 2026

Runtime 8b6985682a9c087042448c64218f8d0020984385. Side-by-side Guest 12, 56,832,901 bytes. SHA-256 1a197587b4032f3c369de5644b3b721bec5a06f5ddc7af4594f3cb6700a2a7de matched installed base.apk. Each of the 95 replay inputs matched in the two Unity sessions. Stage shot counts were 8, 5, 3, 8, 5, 3, 3, 3, 9, 3, 6, 3, 5, 9, 3, 6, 9, 4. ProgramChecks, CampaignSmokeCheck, Validate-Campaign, 11 GBA08 tooling tests, package lock, inventory, release export, signing and alignment checks returned zero. No hosted runner was used.

The private delivery contains 134 members including a checksum index. SHA-256 9445d2851446d0ffe33f7c73b2f26976ebe690897e01476080fc935436126804, 99,048,053 bytes. Verified every listed digest and the archive again after cleanup. Open OWNER_REVIEW.html offline. Pass the Design directory only to the design team.

A dry run followed by allowlisted cleanup removed this run's disposable exports, intermediate APK, isolated emulator, temporary validator and isolated build intermediates. 9,167,412,118 logical bytes removed. Free bytes 189,710,929,920 → 197,381,337,088 at cleanup. Retained the final Guest APK, ZIP, raw evidence, private references, original releases and shared caches.

## Seasonal sandbox and balance runs

Read the [Tech Lead handoff](../GBA09_TECH_LEAD_VI.md) for the release boundaries. Use a fresh isolated directory under Builds/G09 with the same environment as above. Never run these commands on the production checkout host itself. SDK is the existing private SDK input. Only its public Play licensing material is staged as verification data. No signing or uploading in this step.

```bash
RUN="$PWD/Builds/G09/fresh"
python3 -B Tools/GBA09/balance.py "$RUN" full
python3 -B Tools/GBA09/balance.py "$RUN" restricted
python3 -B Tools/GBA09/balance.py "$RUN" swap
python3 -B Tools/GBA09/analyze.py "$RUN"
bash Tools/GBA08/internal.sh "$SDK" "$RUN/internal" "$ART08" "$GEMINI"
```

The fourth argument to internal.sh selects the isolated Tết 15 build. The three-argument route retains the previous host. Guest qa.sh does not stage the checkout adapter. Editor checks use synthetic receipts. Only a Play-installed build with a license tester and a verified test instrument can exercise the actual store path. Test account eligibility is external to the app. This binary is unsigned and has no automatic publication route. Never promote it to Production.

Each strategy uses a dedicated host. Full runs replay actual winning inputs. A recorded control loss returns a nonzero Editor exit and remains visible in evidence. Only complete control runs whose exit code and results agree are tabulated. The comparison report requires every first-attempt full run to win, even if alternate strategies find solutions. Do not reuse old results after changing any input.
