# Asset source

- Asset: Plaster 001 (`Plaster001`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Plaster001
- Download endpoint: https://ambientcg.com/get?file=Plaster001_1K-JPG.zip
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Plaster001_1K-JPG.zip`; SHA-256 `944b4831016e42ace4a89422e4e7190912ca2f7fed6f561354c48ec7bb54d3a4`
- Archive maps: 1K JPG `Color`, `Displacement`, `NormalDX`, `NormalGL`, and `Roughness`; no AO or metalness map. Only Color, NormalGL, and Roughness were selected; non-texture project/preview files were not imported.
- Selected source map dimensions: 1024 × 1024.
- Physical reference size: not listed on the asset page. Keep 4 × 4 UV tiling provisionally; `MeshHelper.CreateBox` uses normalized primitive-cube face UVs, so this fixed per-material tiling does not guarantee equal world-space texture scale across facade and stair meshes. Defer visual scale acceptance to phase 8.
- Source Color mean: approximately `(0.842929, 0.828145, 0.814922)` in normalized image RGB. Existing procedural `OldBuildingWall` color: `(0.85, 0.82, 0.77)`; tint `(1.008389, 0.990165, 0.944876)` is a channel mean-matching starting point, not final visual acceptance.
- Source Roughness mean: approximately `0.790247`; smoothness is packed as `1 - roughness`.
- Imported `albedo.jpg`: exact source Color map (sRGB).
- Imported `normal.jpg`: exact source NormalGL map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=0 (dielectric), G=1 (no AO map), B=0 (detail mask), A=1−roughness.
- The PBR profile maps only `OldBuildingWall`; its generated procedural material remains unchanged.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `d3fe43282859ab7293ad41f2fa3c29f02df077e5bc326cf90a65cc588a4ac5a4`
- `normal.jpg` — `ea293c335a0b9243f0a825573b81304b8f99e60b2c067e493d0792adf96dfc72`
- `mask.png` — `e58f522a261756c8606153332099110f1a8cdacc06350c6747b4da5deb4b33d0`
