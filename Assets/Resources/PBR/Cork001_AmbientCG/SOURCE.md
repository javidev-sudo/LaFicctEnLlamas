# Asset source

- Asset: Cork 001 (`Cork001`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Cork001
- Download endpoint: https://ambientcg.com/get?file=Cork001_1K-JPG.zip
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Cork001_1K-JPG.zip`; SHA-256 `54e845caae513c86d244fefe794e27140317eb91642f88937afedfded2032c82`
- Archive maps: 1K JPG `AmbientOcclusion`, `Color`, `Displacement`, `NormalDX`, `NormalGL`, and `Roughness`; no metalness map. Only AmbientOcclusion, Color, NormalGL, and Roughness were selected; project/preview files were not imported.
- Selected source map dimensions: 1024 × 1024.
- Physical reference size: not listed on the asset page. Keep 4 × 4 UV tiling provisionally and defer scale acceptance to phase 8; the material is shared by boards with different dimensions and primitive-cube UVs are normalized per face.
- Source Color mean: approximately `(0.752535, 0.507752, 0.407104)` in normalized image RGB. Existing procedural `CorkBoard` color: `(0.72, 0.54, 0.35)`; tint `(0.956766, 1.063511, 0.859731)` is a channel mean-matching starting point, not final visual acceptance.
- Source AmbientOcclusion mean: approximately `0.934751`; source Roughness mean: approximately `0.671570`; smoothness is packed as `1 - roughness`.
- Imported `albedo.jpg`: exact source Color map (sRGB).
- Imported `normal.jpg`: exact source NormalGL map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=0 (dielectric), G=source AO, B=0 (detail mask), A=1−roughness.
- The PBR profile maps only `CorkBoard`; its generated procedural material remains unchanged.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `c0c1740aac1928fb543cc0bba2310fe1a8c4df830b0a2df021337a0bdcbd308e`
- `normal.jpg` — `99d3000c0883973237eeb14bcca419870bd2ee337083f28c1c0b9f033b284d7e`
- `mask.png` — `7fecbf43dd4e1155f3a5ec2ca4f98c570dc764970845de6704fb43fb4f5abaff`
