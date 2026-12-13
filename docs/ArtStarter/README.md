# Ghost Bubble Halloween — Art Starter v0.1

**Status: REFERENCE_DERIVED_PROTOTYPE**. Nine PNGs extracted from the user-supplied image, not newly generated or approved release art. Source resolution: 1254×1254. No enlargement. Minor detached alpha specks were excluded. Commercial-use rights must be verified before release.

## Art direction
Premium Glossy 3D Halloween: jewel-like translucent bubbles, saturated colors, distinctive symbols, smooth rounded forms, warm highlights, cheerful Halloween characters. Keep symbols legible at actual board size. Maintain consistent lighting from upper left. Darker quiet backgrounds should contrast with bubbles.

## Unity integration
- Copy PNGs and manifest to a new art folder; do not overwrite legacy assets or change their GUIDs.
- Texture Type: Sprite (2D and UI), Sprite Mode: Single, Alpha Is Transparency enabled, sRGB enabled, Read/Write disabled unless required. Use bilinear filtering, no mipmaps for fixed-size UI/board sprites unless device QA shows a need. Compare texture compression on device; avoid alpha halos and obvious blur.
- Five normal bubble PNGs have 416×416 canvases, similar visible diameters around 367–371 px; use consistent visual diameter, center pivot and existing grid/collision dimensions. Do not derive gameplay radius from transparent padding. Choose PPU using current scene world scale; do not change logical board cell sizes. Other sprites have 448×448 canvases with distinct proportions.
- Map colors by existing semantic BallColor enum, not by filename order. Keep launcher pumpkin, Boo, bomb and rocket distinct. Rocket art is diagonal: align visual rotation with effect direction, not gameplay geometry. These assets are static; animation frames, VFX and launcher layering are not included.
- Check the five normal colors in both Classic and Orbit at actual phone scale; capture game screenshots, verify sharpness, contrast, collision alignment and performance. If source rights are unverified, keep assets restricted to reference/internal evaluation where permitted; replace with cleared originals before any public release.
- Do not block independent gameplay engineering while final art is being prepared. Do not mark missing art as final. No package ID, signing, PGS production or paid changes are authorized by this pack.

See manifest.json for exact file names, source bounds and SHA-256 hashes.
