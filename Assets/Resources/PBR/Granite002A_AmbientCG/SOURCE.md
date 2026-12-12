# Asset source

- Asset: Granite 002 A (`Granite002A`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Granite002A
- Download endpoint: https://ambientcg.com/get?file=Granite002A_1K-JPG.zip
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Granite002A_1K-JPG.zip`; SHA-256 `551e8b2a0fac2b41eaa83e111d8f9d462c2e4d1271280746beb175fbc1981b9a`
- Archive maps: 1K JPG `Color`, `Displacement`, `NormalDX`, `NormalGL`, and `Roughness`; no AO or metalness map. Only Color, NormalGL, and Roughness were selected; the package also contains non-texture project/preview files.
- Selected source map dimensions: 1024 × 1024.
- Physical reference size: not listed on the asset page. Keep the existing material's 4 × 4 UV tiling provisionally and defer visual scale acceptance to phase 8.
- Source Color mean: approximately `(0.708204, 0.694341, 0.677404)` in normalized image RGB. Existing procedural GraniteSpeckled mean: approximately `(0.376038, 0.380578, 0.396054)`; tint `(0.530973, 0.548114, 0.584664)` is a channel mean-matching starting point, not final visual acceptance.
- Source Roughness mean: approximately `0.022725`; smoothness is packed as `1 - roughness`.
- Imported `albedo.jpg`: exact source Color map (sRGB).
- Imported `normal.jpg`: exact source NormalGL map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=0 (dielectric), G=1 (no AO map), B=0 (detail mask), A=1−roughness.
- The PBR profile maps only `GraniteSpeckled`; its generated procedural material remains unchanged.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `4fd1615d6122bc62e609dfacb59aa9ced01f104e10f5569a2224dad2c9ff13ae`
- `normal.jpg` — `d3c6e8e250198d326d9ba77a07031062b765a7e57e6266c43ed5fb4d60daecc8`
- `mask.png` — `d7e0c8482345809ca68bc6863f52e3eaf9a2a7c6d5793d044d45bc0fe3d0f88d`
