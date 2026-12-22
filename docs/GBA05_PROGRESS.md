# GBA-05 · Evidence

Local and remote 03973fc agreed. Draft PR #3 open. Previous archive CRC and member digests verified. A clean git archive plus the restored private inputs passed the ART03 importer with 311 bindings. No physical ADB endpoint at intake. See GBA05_CAMPAIGN_REPORT.md for route scope.

The restored baseline passed offline host contracts, 7 winning Unity routes (87 shots), 11 rejection controls and both 153-shot replay passes. The changed presentation passed the 27 controlled cast cases and review captures including actual Flame loss, bank failure and pressure overflow. The fixed-cadence matrix on levels 41 and 32 matched all 258 shots in 18 wins. Variable cadence matched six wins across seeds 1729, 42 and 2026. These scripted Editor runs do not measure device frame rate.

The first guest APK exposed a null reference when starting level 7 directly from Home, before InitScript was initialized. Campaign shortcuts now enter the map first and use Launch after scene setup. The replacement debug APK identifies as Ghost Bubble QA 2.0.0 (12), com.midflow.ghostbubble.qa. The production profile was not installed or modified. Manifest inspection verified the sample ads identifier and absence of automatic Play Games initialization. The original project settings and the restored host settings compare equal.

Physical QA remains pending. On emulator, a locked Rescue shortcut was correctly blocked from saving scores, but that also suppressed Continue and displayed an irrelevant storage warning. The QA-only preview now skips the locked-stage record entirely. It neither opens levels nor grants medals or coins. In the revised guest APK a seven-shot timeout displayed the Flame reason, the preview notice and Continue. A 30-coin local aid restored 7/7 on the same board. The regular profile record guard remains unchanged.

## Guest bcb6bf5
Offline API 35 AVD evidence. Thirty theme switches matched Home references including persistence on cold launch. PSS peaked at 186.67 MiB during switching and 198.69 MiB across sampled states. No physical device conclusions. Classic 1 replay showed 14,610 points with no first-clear bonus. Survival earned two Rainbow slots and spent both, score 10,025 to 15,525. Line crossed on wave 10. Clear All exhausted ten shots and offered three. Time Attack expired and offered ten seconds. First launch of an earlier QA build on second AVD ended with signal 9, cause unresolved. Later launch succeeded. See acceptance matrix for remaining gates.

## Handoff
GhostBubbleAdventure_GBA05_QA_bcb6bf5a_20261222-0726.zip • 280,912,450 bytes • SHA-256 af2b53ca2b70f179acc03de3b19a3cc04606053075c3f0908f35f0fd9b6c957d. Extracted 1,066 entries, checked 1,065 digests and 229 gallery references. Of 45 views, 36 current touch captures, eight current renderer fixtures and one intermediate reference. Both temporary AVDs stopped. No Xiaomi access or release actions.

## Xiaomi checkpoint
Device PARTIAL. See GBA05_XIAOMI.md. Runtime unchanged. Replacement handoff GhostBubbleAdventure_GBA05_QA_bcb6bf5a_20261222-0747.zip, 311,027,927 bytes, SHA-256 4f6885f2d854926a29f8acee5cbd25e74637048eb2d018944c277a97eb671ddd. Checked 1,085 member hashes, 238 references and 45 views after extraction.

## Xiaomi continuous session
Guest run 4 passed 20 minutes and 50 retries. 53 checkpoints, no concatenation. See GBA05_XIAOMI.md. Superseding archive GhostBubbleAdventure_GBA05_QA_bcb6bf5a_20261222-0831.zip (336598511 bytes), SHA-256 a7f29100e5b18a8f4ee4652777f1748999834663b8e04789245ef3c2453697fd. Verified 1102 hashes and 242 relative references.

## Rescue fix handoff
Runtime 49bcee9a. GhostBubbleAdventure_GBA05_QA_49bcee9a_20261222-0916.zip, 350876846 bytes, SHA-256 7681e318f3920e5f47bfd8414ae20f08f58a3fe551bccc7f6c61d94dc99e064c. Verified 1129 digests and 246 links. APK SHA-256 bf24388ca776383fa2fcd13bf1827517d08a7c82b2bf6723977859ef2639bbd9. See GBA05_XIAOMI.md for interruptions and completed session. Unity casts and 52 offline platform tests passed.
