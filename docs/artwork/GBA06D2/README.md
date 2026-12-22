# GBA-06D2 · Gemini v1 · Guest

Approved input `GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip`, SHA-256 `696ab5ee9d7aad0b96a838197ea3d29735808b9a6ae5854bd1f4e65f36508a3a`. Keep the ZIP private. Its docs/THEME_ASSET_MANIFEST.json is nested by theme. It has 44 images per world and five shared symbol masks. Use only the pinned adapter. Do not edit an approval flag or run Python from the ZIP.

1. Follow the D1 isolated Guest host setup. Keep production credentials and Play services out of the host. Prepare ART03 privately, including the template GlossyV02/bubble_blue_moon.png.meta. Ensure the disposable project is closed, with no Seasons resource tree. The previous D1 input is unnecessary for this build.
2. With Pillow and PyYAML available, run `bash Tools/GBA06D2/guest.sh /absolute/path/to/GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip d2c` in that workspace. Use a fresh d2 name each run. The script stages only verified PNGs. Unity composes the five symbols over the corresponding color in each world before export. The editor validates five choices, metadata, openings and 49 bindings per seasonal set. The exit trap moves generated resources under Builds/G06/d2c/fixture and restores Guest sources.
3. Run `python3 -B Tools/GBA06D2/inspect_assist.py Builds/G06/d2c/fixture`. The signed Guest is Builds/G06/d2c/GhostBubbleQA.apk. Never submit this APK to Play.
4. In an empty evidence folder on a new read-only Android emulator on port 5586 (16 KiB pages), dismiss the immersive tutorial. Run `bash /absolute/path/to/Tools/GBA06D2/device.sh /absolute/path/to/GhostBubbleQA.apk`. This resets only the emulator Guest profile between groups. Use `python3 -B Tools/GBA06D2/verify.py /path/to/D1/final /path/to/D2/results` with the seven D1 captures and traces. Review the video as well as telemetry. The fixture bypasses scoring and is separate from input replay.

## Presentation

Original stays the default and has no seasonal profile. Christmas appears when its seasonal profile is installed. Christmas reuses Classic navigation and campaign artwork where the supplied pack provides gameplay only. Themes are selected at Home. QA preview overrides are temporary. Keep background, ground and rail separate, with bottom pivot on ground. Draw the ground on the sky sorting layer immediately above the sky and behind CanvasPots.

|Theme|Interior center|Radii|Hidden center Y|
|---|---|---|---|
|Classic|252,94|115,40|281|
|Halloween|256,122|135,41|302|
|Lunar New Year|256,94|125,35|282|
|Christmas|256,180|182,105|389|

Coordinates are measured in the untrimmed 512×512 back sprite, origin at top left. The front images begin below the visible rim. CupLip reproduces the front arc using UVs of the original back texture. Keep that sprite full rect and unpacked. CupDepth fits the board clearance and moves the visual copy toward the aperture before vertical descent. Lane assignment, world pots, collisions and scoring remain owned by gameplay. The five captions use live scores. Reduced motion suppresses the extra pulse.

## On-device checks

On the same emulator after device.sh use `bash /absolute/path/to/Tools/GBA06D2/menus.sh` from the evidence folder. This taps the actual picker, enables assist, selects Christmas, starts fresh processes, enters four modes and exercises Pause/Resume. Inspect the PNGs. The snippets alone do not prove interactivity or visual correctness.

For each world, decode the 720×1280 video on macOS with `swift Tools/GBA06D2/frames.swift VIDEO FRAMES/WORLD` into an existing empty folder. Run `python3 -B Tools/GBA06D2/aperture.py FRAMES SCREENSHOTS`. The 0.1 s samples use the first continuous crossing in the slow pass, before score feedback. The offset is a video estimate at one scanline per cup. It is not a measurement of hitboxes or all drop paths.

Keep the Flame textures unpacked. Their left region contains the status icon. The right side has a baked sample fill, so only the icon UVs are displayed beside the live Flame meter.
