# Original · Pumpkin Village

Reference commit `813f8cdf47cc17d8cd268812a2120afb4330ed13`. Compare the isolated checkout to the archived `Builds/R11/final/sdk/Assets/SweetHalloween` and the incoming GBA05 tree `ffd2b8b6d1eb17e326a2cd863591ea6639f4d610`. The archived scripts matched the reference. Scenes, prefabs, materials and fonts were unchanged in the comparison. The legacy resource PNGs (GlossyV02/03/04) survived. The ART03 import lost the capsule's 90 px left/right borders. Original recreates the sliced sprite over the existing texture and destroys the view-owned sprite on teardown. No PNG replacement.

All ref*.png in the review come from a fresh Android Guest reconstruction on the 16 KiB API 35 emulator using the archived presentation and isolated QA dependencies. Reference APK SHA-256 e48d675cb63b8af240ec3672bcbae7cc5e3ff488ff2c4071af8824145158838e. No Play install or signing material used. Reference seed unpinned. Compare composition and anchors, not frame identity or rewards. Original keeps the old village, chapter tiles, pumpkin shooter, capsule, Boo, rail, symbols, popups and score art. Home adds Themes and a Guest-only QA shortcut. Flame, Boss, help, pause, progression and fast Retry remain on current code. Original chapter navigation now respects campaign length. Other skins keep their map. Reference vs QA stills include EN/VI, 720×1280, 720×1600 and 960×1280, with ads disabled. Changes in HUD text, seed, transient tips and unlocked state are expected.

## Design handoff

`Resources/GlossyV04/score_cup_pumpkin.png` SHA-256 2cac0174359b335b39b0bf961204d3636887f896027e0f7f631171ef0dc813ab. The five icons are anchored to separate labels and values are live. There is no physical scoring mouth. Read CUP_ANCHORS.json and the SVG legend before drawing. Left-to-right columns 0–1, 2–3, 4–6, 7–8, 9–10 select the lane on both row parities before animation. GameSession.DropScore applies 100/500/1000/500/100, double base from combo 6, then 25 × min(combo,3). BoardView.Fall accounts for the award. DropTo ends at pot + 0.32 world units up. Catch animates feedback without crediting again. Do not use the old collider bounds as an aperture or stretch spacing to match art. The proposed mouth and ground guide are design estimates only. Use catchPoint as cup.fx_anchor. Center spans describe logical columns and do not define continuous physics.

Use an optional Resources/Adventure/season_slots.txt with one theme:slot=ResourcesRelativePath per line, excluding extension. IDs classic, halloween, lunar_new_year, original remain stable. Check VillageArt.Semantic for normal.*, special.*, rail, shooter, mascot, panel and button.primary/secondary. Additional slots include assist.*, next, swap, ground, ground.contact_shadow, walls, booster, boss, hud, obstacle.*, ambient, victory, defeat, pop and vfx.*. Cup UI order is back, inner, front, base, plate, glow under cup.* then live labels. Optional layers are not shipped as finished art. Existing world drops are behind the UI. True split depth around the falling ball, per-skin ground contact, independent layout presets and a configurable FX offset remain open. No Christmas option or speculative art.

## Migration and rollback

No choice, empty or unknown ID resolves to Original. Read Adventure.Theme without writing on boot. Retain valid explicit choices. Home validates the candidate after one frame and rejects stale dialogs before persisting. Invalid source data is left intact. Adventure.ColorAssist uses a separate key. Select the previous theme at Home to revert. For code rollback use a separate checkout of ffd2b8b6 and its matching guest art. Never clear the Play profile or downgrade over it.

## Emulator Guest reference captures · SHA-256

```
ac93a38bc3c9bc1e4add189467dc3e865bea2ba1817af68ae6d1ed091e59a982 ref_720x1600_game.png
5272a00f8c07789e09c096b8c092f95c07fe3bc58c5f858023cd7e6e56cc27b2 ref_720x1600_home.png
5c2d37fbf03e7be6861acf8a390fd0f1b9ee84ae5665681387030d08c9160afc ref_720x1600_map.png
908e3c29eddd0311819d63dd418949129c5b3ca7ec1b4c69aec660595f54c63c ref_960x1280_game.png
793de7a56f66a351bf4a221a8a25b9557086cbaf2d56884ab0116b5fb6cb483d ref_960x1280_home.png
ed57d90d1a356fde587c8026c5a3489038d324e5ab9b2aca896a9e5fb472c3be ref_960x1280_map.png
ca0a1d4004fe275ccf3b6271c7f003464f8147c8a4a012ae22262aaa25255e6c ref_vigame.png
558de033475127eda41c9d227f40fbf40772de62d4b50adf14927de25f28e62f ref_vihome.png
cbe67eeabcbaac661310e808575c547e848eeedc7ed72bbf8e643497713bed96 ref_vipause.png
0f1c8c2ba14ba0fd4832a36a4ac0d8e184864a707cbb27f1bcbff373c430c857 ref_visettings.png
b3866c70f2e2a70e00cba6d113d8e4f32d5b9162bc1386db2feee2691bc65d10 refgame.png
94ec918012378829ea7465e993d09dd89ce8f8795ce92d839bf668fb2f6bef54 refhome.png
f7cdf89978544c635ed24449412964c87e8df9f5d1ade5b3ba785e0c749889b8 refmap.png
f3e07a051e034d41a8ada1a13f61887f51e1a41aee051d24d8d4c86ddfea44ff refpause.png
379c908b4a74e3a047908831b03b4dce01c0270fd0f7a931654f5ed03b870b6c refsettings.png
```
