# Art batches · v1.3

v0.4 supersedes earlier requests for the combined logo, two village backdrops, six specials, cup, blue bonus, rail and two chapter faces at candidate quality. Still provisional pending rights and device review. Request a continuous shallow rail without a painted collision line, separate foreground lanterns, high-resolution chapter layers and a clean portrait result panel. Keep existing dynamic stars and the complete matched five-color set until replacements arrive.

Deliver separate sRGB PNG layers with straight alpha, centered pivot (0.5, 0.5) unless specified. Include source, commercial grant and attribution. Keep text live. IDs separated by commas denote distinct assets sharing the same spec.

|IDs and names|Use|Pixels and ratio|Alpha and states|Priority and dependency|
|---|---|---|---|---|
|P12.clock, bomb, line, prism, curse, chain|On-board badges replacing temporary star, spell art and K/! marks. Keep underlying color visible|512×512 1:1|RGBA idle, primed, break|P0 pressure HUD and rune tutorial|
|P12.rail, danger|Feed and danger-line caps and repeating strip|1024×128 8:1|RGBA idle and warning|P0 Endless and counterattacks|
|P12.boss|Shield, enraged and attack portrait|1024×1024 1:1|RGBA idle, tell, hit and recover|P1 phase warnings|
|B01 moon, B02 leaf, B03 heart, B04 star, B05 sun|Board, aim and reserve|512×512 1:1, identical visible diameters|Yes, base and shine overlay|P0 replace reference bubbles|
|C01 Boo, C02 Luna, C03 Jack, C04 Ember, C05 Frosty, C06 Shadow|Companions and album|1024×1024 1:1|Yes, idle, blink, cast, cheer, sad|P0 Boo, P1 others after Boo|
|L01 launcher body, L02 front lip|Layer around shot|1024×1024 1:1 pivot at mouth (0.5,0.75)|Yes, load, recoil, return|P0 B01 scale|
|S01 Bomb, S02 Rocket, S03 Thunder, S04 Rainbow, S05 Ghost, S06 Inferno|Pouch and cast|512×512 1:1|Yes, ready, selected, burst. Rocket points right|P0 B01 palette|
|U01 primary, U02 secondary, U03 modal, U04 status, U05 socket|9-slice button faces, panels and slots|512×256 2:1, 64 px borders. Socket 256×256 1:1|Yes, normal, pressed, disabled, focus|P0 HUD readability|
|U06 pause, U07 swap, U08 sound, U09 settings, U10 star, U11 gem, U12 life, U13 coin|HUD and settings|256×256 1:1|Yes, normal, off where applicable|P0 U04|
|W01 village sky, W02 skyline, W03 foreground, W04 trail|Playfield and map layers|1440×3200 9:20|Sky opaque, others transparent, static|P1 B01 contrast and launcher clearance|
|O01–10 per obstacle matrix, F01 hit, F02 fall, F03 chain|Tile covers and effect frames|512×512 1:1|Yes, intact, damaged, break or 8-frame burst|P1 specials silhouette review|
|P01 icon, P02 feature art|Store drafts|512×512 1:1 and 1024×500 256:125|Opaque static|P2 cleared Boo and branding|

## v0.2 gap batch · all provisional
The supplied 16 UI components are candidates. Retain them for QA while production variants are prepared. The 9 gameplay sprites still require clearance or replacement. The current type treatment uses Be Vietnam Pro, and the prior night background remains temporary.

|ID and name|Use|Pixels and ratio|Pivot, alpha, states|Priority and dependency|
|---|---|---|---|---|
|V01 title lockup|Replace TMP title proxy|1600×800 2:1|Center, transparent, static with optional bat layers|P0 approved menu|
|V02 open purple tile, V03 completed tile|Distinct open and cleared levels, current gold reused today|512×512 1:1|Center, transparent, idle and pressed, no stars baked|P0 chapter grid|
|V04 portrait parchment, V05 banner crest|Victory content and separate ornamental top|1200×1500 4:5, 1200×400 3:1|Center, transparent, static and reveal|P0 Victory, separate corner pumpkins|
|V06 Play, V07 gamepad, V08 gear, V09 book, V10 Home, V11 calendar, V12 arrows, V13 check, V14 life|Replace live text markers, absent navigation glyphs and heart bubble|256×256 1:1 each|Center, transparent, enabled and disabled|P0 U01–05|
|V15 village sky, V16 street, V17 chapter trail|Replace interim Night, keep aim corridor clear|1440×3200 9:20|Center, sky opaque, other layers transparent, static|P0 W01–04|
|V18 score cups, V19 bonus creature|Replace legacy score labels and moving bonus art|384×256 3:2, 384×384 1:1|Center, transparent, idle and hit|P1 pot and bug scoring|
|V20 type family|Latin and Vietnamese UI and numerals|Scalable OTF or TTF, ratio and pivot inapplicable|SDF alpha, bold and extra bold|P1 font grant and mobile legibility|
|V21 earned slot, V22 combo badge|Separate gameplay charges from legacy consumables|512×256 2:1, 256×256 1:1|Center, transparent, empty, selected, full|P1 S03–06 and U05|
V06 glyph candidates integrated locally. Logo, backgrounds, portrait Victory panel and remaining 3D art stay provisional pending review and clearance.

## Closure batch · conditional replacements

Use [commercial register](ASSET_LICENSE_MANIFEST.md) to clear existing files first. Keep the approved composition, glossy shading and legibility. Match each current replacement to its GUID and [source dimensions](assets.csv), preserving pivots and borders. Do not publish editable originals. P0 items below apply if grants are missing.

|ID and name|Use|Size and format|Pivot, alpha, states|Dependency|
|---|---|---|---|---|
|R01 adaptive icon|Launcher and legacy icon fallback|1254×1254 PNG master at 1:1, export 72×72 fallback and separate foreground/background|Center, transparent character and opaque background, static|P0 cleared P01 and Boo|
|R02 inherited UI and map|Legacy controls and chapter navigation still referenced by scenes|Per-file PNG or layered PSD at inventory width, height and aspect, high-resolution source|Match existing pivot, alpha, pressed, disabled and selected variants|P0 U01–13, V02–17|
|R03 glyph fallback|Replace any retained third-party emoji dependency|256×256 RGBA PNG per used symbol, 1:1|Center, static. Verify TMP fallback and text layout|P0 V20|
|R04 music|Village background loop matching current duration and loop points|Stereo WAV master, 48 kHz, 24-bit|No pivot or alpha, clean loop|P0 recording and composition grants|
|R05 sound bank|22 one-shot replacements for S/Audio excluding music|Mono WAV masters, 48 kHz, 24-bit, match individual cue duration|No pivot or alpha, preserve attack and tail|P0 cue map and licensed source|
|R06 inherited FX and clips|Obstacle, character and special animations|Per-frame RGBA PNG at existing aspect and source dimensions, Unity animation clips at existing timing|Preserve attachment pivots, events and transitions, include reduced-motion pose|P0 O01–10, F01–03, C01–06|

### GBA-05 • Companion portraits
One ART03 batch for Luna, Pumpkin Jack, Ember, Frosty and Shadow. Proposed IDs companion_luna, companion_pumpkin_jack, companion_ember, companion_frosty, companion_shadow. Each 512 × 512 square transparent RGBA PNG, centred pivot, matching Boo lighting, readable silhouette at 119 UI units, neutral and selected poses. P1 for album and detail. Requires cleared character designs. Keep the existing spell icons until delivery.
