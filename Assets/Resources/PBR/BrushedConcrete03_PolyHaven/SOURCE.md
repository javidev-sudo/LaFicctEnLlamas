# Asset source

- Asset: Brushed Concrete 03 (`brushed_concrete_03`)
- Publisher/author: Poly Haven / Amal Kumar
- Source page: https://polyhaven.com/a/brushed_concrete_03
- Source file API: https://api.polyhaven.com/files/brushed_concrete_03
- License: CC0; https://polyhaven.com/license
- Source resolution: 1K JPG (1024×1024); physical reference: 2 m wide.
- Source appearance: brown, brushed, weathered outdoor concrete. Chosen for the shared heavy-concrete study table and outdoor seat caps, not for unrelated furniture or doors.
- Source maps: `brushed_concrete_03_diff_1k.jpg` (Diffuse), `brushed_concrete_03_nor_gl_1k.jpg` (OpenGL Normal), and `brushed_concrete_03_arm_1k.jpg` (AO/Roughness/Metalness).
- Source map SHA-256:
  - Diffuse: `1b76a9867b410e295e5df09fe2b667a9280ac1145bf4b66e96015594421fc6a0`
  - NormalGL: `f937e4832f18737b73f98c601344796765669038b00a0f6d5d4f567fd4aeb661`
  - ARM: `04dfd236edcb0ad18f52ca6b604da835b83f29596c4012ae358bea0853292a88`
- Imported `albedo.jpg`: exact copy of the source Diffuse map (sRGB).
- Imported `normal.jpg`: exact copy of the source NormalGL map (OpenGL convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=Metalness (ARM B), G=AO (ARM R), B=0, A=1−roughness (ARM G).
- Source mean albedo (sRGB): `(0.418584, 0.365788, 0.300259)`; source mean AO/Roughness/Metalness: `(0.895136, 0.854278, 0.003520)`.
- `StudyTableTerracotta` tint: Gamma `(1.815645, 1.230222, 1.099053)`, ratio of the procedural color `(0.76, 0.45, 0.33)` to the source albedo mean. This mean match is approximate; red-channel clipping is below 1% of source pixels.
- Tiling: 1×1 provisional. The 2 m reference is a reasonable starting point for the 2.05 m tabletop, but the shared cube UVs are normalized per face and do not preserve consistent world scale on all table/seat pieces. Confirm scale at phase 8.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `1b76a9867b410e295e5df09fe2b667a9280ac1145bf4b66e96015594421fc6a0`
- `normal.jpg` — `f937e4832f18737b73f98c601344796765669038b00a0f6d5d4f567fd4aeb661`
- `mask.png` — `04ecd370f633fc760ae1ed9760e0e70e7e77190ddd90b96d597d86ba346a12d6`
