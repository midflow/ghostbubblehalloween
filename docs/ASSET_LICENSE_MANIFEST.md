# Commercial asset register · GB-FINAL-CLOSURE

**OWNER_APPROVED_AI_ARTWORK** · GB-RELAUNCH-01 approves the supplied AI artwork for game integration and store use. This supersedes the earlier Development-only gate. VillageImport still checks pack integrity and import fidelity. No separate grant to publish editable assets in Git. Third-party music, fonts, legacy content, plugins and SDKs remain separate.

[Inventory](assets.csv) is the path, size, importer, dimension and GUID index. Compared 731/731 non-meta inputs, sizes and unique GUIDs with the installed tree. All 81 local pack PNG hashes matched, zero tracked pack PNGs. File identity establishes provenance only. An inventory item may be excluded by Unity stripping. Verify inclusion against a future release build report.

**OWNER_APPROVED_AI_ARTWORK** is recorded above. **APPROVED** means the named source grant permits integration subject to obligations below. Final notice delivery remains to be verified. **BLOCKED** means commercial rights and required attribution are unresolved unless specified. **REPLACE_REQUIRED** means keep the prototype out of RC and deliver the specified replacement. No status grants public redistribution of editable source files. Evidence paths are repository-relative. S = `Assets/SweetHalloween/`, R = S + `Resources/`, T = S + `Textures/`, TMP = `Assets/TextMesh Pro/`. Counts below partition all 731 inputs.

## Presentation and content

|Paths and count|Source, supplier and evidence|License, commercial use and credit|Status|
|---|---|---|---|
|R/GlossyV02 (25)|[v0.2 manifest](VisualPack/manifest.json), owner reference crops including five bubbles, Boo, shooter, bomb and rocket, plus 16 generated UI cuts including buttons, badges, panels and HUD|Approved for the app and store by Owner, GB-RELAUNCH-01. Keep source pack private.|OWNER_APPROVED_AI_ARTWORK|
|R/GlossyV03 (34)|Owner glyph delivery, [file hashes](../Tools/GlossyV03/hashes.json), normal and disabled icons|Approved for the app and store by Owner, GB-RELAUNCH-01. Keep source pack private.|OWNER_APPROVED_AI_ARTWORK|
|R/GlossyV04 (22)|[Consolidated v0.4](VisualPack/v04.json), supplied generated title, village backgrounds, six specials, cups, creature, rail, tiles, alternate controls and characters|Approved for the app and store by Owner, GB-RELAUNCH-01. Keep source pack private.|OWNER_APPROVED_AI_ARTWORK|
|R/GlossyControls (9)|Project prefabs including Glyph, Tile and Parchment, imported through VillageImport|Approved for the app and store by Owner, GB-RELAUNCH-01. Keep source pack private.|OWNER_APPROVED_AI_ARTWORK|
|R/Village/Night.png (1)|Project-generated prototype per [register](ASSET_MANIFEST.md)|No commercial grant documented. Use cleared V15–17 equivalent|REPLACE_REQUIRED|
|T/icons (2)|Repository branding. BestHalloweenBubbleShooter.png (1254²) selected by CampaignAndroidBuild, icon_72.png legacy. Creator unknown|No icon grant evidenced. Require launcher and listing rights including depicted character|BLOCKED|
|T/backgrounds, characters, balls, bonuses (41)|Inherited game art, author unknown. See S/Sweet Halloween Description.pdf for project context|No verified template entitlement or derivative rights|BLOCKED|
|T/menu, map and five loose T PNGs (101)|Inherited UI, maps, text graphics, logo and buttons, author unknown|No verified commercial or marketing grant|BLOCKED|
|T/effects, S/Materials, R/Particles, S/Animation (86)|Inherited FX sheets, particle prefabs, materials, 36 clips and seven controllers, author unknown|No verified commercial license for animation or components|BLOCKED|
|S/Audio/music_background.mp3 (1)|Repository soundtrack. Composer and recording owner unknown|Need composition, recording and game distribution rights and credits|BLOCKED|
|Other S/Audio (22)|Repository effects, 18 MP3, three OGG, one WAV, creators unknown|No verified sound library license. Include UI, flame warning, shot, chain and result cues|BLOCKED|
|S/Fonts and T/Font (30)|Inherited fonts, bitmaps and atlases including Cooper Black, FONTH__, BorisBlackBloxx, Goonies, Helvetica Inserat and digitals. File names do not identify the rights holder reliably|No verified app embedding or raster derivative grants. Use V20 if unresolved|BLOCKED|
|R/Village/BeVietnamPro-ExtraBold.ttf and OFL.txt (2)|The Be Vietnam Pro Project Authors, 2021. [Source](https://github.com/google/fonts/tree/main/ofl/bevietnampro). VillageScreen loads this face|[SIL OFL 1.1](https://openfontlicense.org/open-font-license-official-text/), bundling permitted with copyright and full OFL. Preserve font naming terms|APPROVED|
|R/Levels, R/4.txt and R/LegacyLinks.txt (156)|Legacy campaign, map data and project overlays. Authorship mixed, see level IDs in inventory|Verify underlying template and map grants. No release approval for drafts|BLOCKED|
|R/CampaignStars.txt, ModeBoards.txt, PressureStages.txt, VillagePuzzles.txt (4)|Project-authored tables per inventory|Project source. Confirm rights to underlying layouts before distribution, including credits|BLOCKED|
|S/Prefabs, R/Prefabs and S/Scenes (35)|Project and legacy scene composites including board objects, UI and obstacle visuals|Dependent on cleared source art, effects, fonts and template|BLOCKED|
|S/Scripts, S/Editor and S/Sweet Halloween Description.pdf (84)|Mixed project and inherited code, effects, game rules, template documentation. Original supplier unverified|Need template license including use of embedded code. Exclude source documentation from player distribution|BLOCKED|

## Imported resources and plugins

|Paths and count|Source and evidence|License, commercial use and credit|Status|
|---|---|---|---|
|TMP/Fonts (2)|Liberation Sans, Google and Red Hat, adjacent LiberationSans - OFL.txt|OFL 1.1, commercial bundling conditional on copyright and full license. Observe reserved names on modified fonts|APPROVED|
|TMP/Sprites and TMP/Resources/Sprite Assets (4)|EmojiOne sample and asset. EmojiOne Attribution.txt directs users to the vendor|Sample attribution alone supplies no confirmed commercial terms for the bundled version. Replace or verify before shipping|BLOCKED|
|TMP/Shaders and remaining TMP/Resources (31)|Unity uGUI Essential Resources, including SDF variants, styles and line breaking|Check Unity license and included third-party terms, plus OFL obligations for Liberation Sans derivatives. Preserve all notices|BLOCKED|
|Assets/Plugins/Pixelplacement/iTween/iTween.cs (1)|Bob Berkebile 2011 and Robert Penner 2001. Embedded notices at lines 1–33|Commercial use permitted under MIT and BSD terms. Include both complete notices, conditions and disclaimers with binaries. No endorsement|APPROVED|
|Remaining Assets/Plugins/Pixelplacement (6)|iTween readme and samples|No independent sample-art clearance, keep demonstrations outside release|BLOCKED|
|Assets/Plugins/SmartLevelsMap and Assets/Plugins/Editor/SmartLevelsMap (31)|Scripts, demo and Smart2DLevelsMap_V1.3.pdf. Original entitlement unknown|Verify asset purchase account, use and attribution. Keep demo and authoring tools out of runtime|BLOCKED|
|Assets/Plugins/Android/AndroidManifest.xml (1)|Inherited project manifest|Project configuration. Verify template provenance and provider dependencies|BLOCKED|

## Packages and SDKs outside inventory

Inspect package-local LICENSE.md and Third Party Notices.md where present in the resolved package cache. The SDK host is disposable and has a separate lockfile. The player notice bundle has not been verified. These are conservative release holds pending entitlement or notice review.

|Location and supplier|Evidence and obligations|Status|
|---|---|---|
|Unity 6000.3.28f1, Packages/packages-lock.json (17 packages)|Unity Technologies, 15 built-in modules 1.0.0 under Unity terms, 2D Sprite 1.0.0 under Unity Package Distribution License, uGUI 2.0.0 under Unity Companion License. Confirm commercial plan eligibility, Unity-dependent use and vendor credits|BLOCKED|
|Guest Packages/packages-lock.json, Unity additions|unitywebrequesttexture 1.0.0, Services Core 1.19.1, Deployment 1.7.2 and Deployment API 1.1.3 under Unity terms, Purchasing 5.6.2 under IAP service terms, nuget.newtonsoft-json 3.2.2 under Unity Companion with Newtonsoft MIT notice. Retain package Third Party Notices for Purchasing, Deployment and JSON|BLOCKED|
|Guest Assets/GooglePlayGames and ExternalDependencyManager|Google plugin 2.3.0 archive pinned by Tools/PlayIntegration/CheckPlay.sh. Apache 2.0 header in PlayGamesPlatform.cs and ExternalDependencyManager/Editor/LICENSE. Retain license, change statements and applicable notices. Check individual embedded libraries separately|BLOCKED|
|Guest Android Gradle dependencies|Google Ads 25.6.0, UMP 4.0.0, Games v2 22.1.0, Nearby 18.5.0, Billing 9.0.0, AndroidX and transitives. See Guest.gradle, AuditGuest.py and resolved debugRuntimeClasspath. Verify commercial SDK terms, collect per-library licenses and notices from the final release graph. QA configuration excluded from publication|BLOCKED|
|LegacyArchive, Tools/ArtReview, docs/ArtStarter, external concepts and audio candidates|Outside runtime. LegacyArchive/README.md preserves retired store notices. [Art Starter](ArtStarter/manifest.json) records reference derivation. No independent commercial grant for external candidates|BLOCKED|

## Clearance evidence

For each blocked group map the exact files and hashes to a dated grant, supplier, license version, permitted Android distribution, alteration, marketing scope and required credit text. Keep invoices and private evidence off GitHub. Treat public hosting separately. For substitutions use the [single request batch](ASSET_REQUESTS.md). Recheck GUID bindings, dimensions, alpha, pivots, nine-slice borders and EN/VI rendering. Verify accessible license texts in the candidate and compare the packaged dependency list before revising any release gate.
