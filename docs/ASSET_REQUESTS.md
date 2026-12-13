# Art batches · v1.3
Deliver separate sRGB PNG layers with straight alpha, centered pivot (0.5, 0.5) unless specified. Include source, commercial grant and attribution. Keep text live. IDs separated by commas denote distinct assets sharing the same spec.

|IDs and names|Use|Pixels and ratio|Alpha and states|Priority and dependency|
|---|---|---|---|---|
|B01 moon, B02 leaf, B03 heart, B04 star, B05 sun|Board, aim and reserve|512×512 1:1, identical visible diameters|Yes, base and shine overlay|P0 replace reference bubbles|
|C01 Boo, C02 Luna, C03 Jack, C04 Ember, C05 Frosty, C06 Shadow|Companions and album|1024×1024 1:1|Yes, idle, blink, cast, cheer, sad|P0 Boo, P1 others after Boo|
|L01 launcher body, L02 front lip|Layer around shot|1024×1024 1:1 pivot at mouth (0.5,0.75)|Yes, load, recoil, return|P0 B01 scale|
|S01 Bomb, S02 Rocket, S03 Thunder, S04 Rainbow, S05 Ghost, S06 Inferno|Pouch and cast|512×512 1:1|Yes, ready, selected, burst. Rocket points right|P0 B01 palette|
|U01 primary, U02 secondary, U03 modal, U04 status, U05 socket|9-slice button faces, panels and slots|512×256 2:1, 64 px borders. Socket 256×256 1:1|Yes, normal, pressed, disabled, focus|P0 HUD readability|
|U06 pause, U07 swap, U08 sound, U09 settings, U10 star, U11 gem, U12 life, U13 coin|HUD and settings|256×256 1:1|Yes, normal, off where applicable|P0 U04|
|W01 village sky, W02 skyline, W03 foreground, W04 trail|Playfield and map layers|1440×3200 9:20|Sky opaque, others transparent, static|P1 B01 contrast and launcher clearance|
|O01–10 per obstacle matrix, F01 hit, F02 fall, F03 chain|Tile covers and effect frames|512×512 1:1|Yes, intact, damaged, break or 8-frame burst|P1 specials silhouette review|
|P01 icon, P02 feature art|Store drafts|512×512 1:1 and 1024×500 256:125|Opaque static|P2 cleared Boo and branding|
