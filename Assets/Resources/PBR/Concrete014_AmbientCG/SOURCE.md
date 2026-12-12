# Asset source

- Asset: Concrete 014 (`Concrete014`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Concrete014
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Concrete014_1K-JPG.zip`; SHA-256 `444d0bcb4800729a124d5e7f6b4c623ff47b20517be3eb316ed878a9796df1a8`
- Source maps: 1K JPG `Color`, `NormalGL`, and `Roughness`; the archive contains no AO or metallic map.
- Physical reference size: not stated on the official page; keep the existing per-surface tiling and evaluate it at final visual acceptance.
- Imported `albedo.jpg`: source `Color` map (sRGB).
- Imported `normal.jpg`: source `NormalGL` map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=0 metallic, G=1 (no AO source), B=0 detail mask, A=1−roughness.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `c6b9940186dd90323167a69571c766143d4e3fd67b390511a1d2c36a5995b499`
- `normal.jpg` — `9df7d4bd6f594284ae73397088797308e209503ee1cc5bc6bff6869783e680c6`
- `mask.png` — `73add024988e7eb189ac43e13fa90df164b90df327314fcca7265b69dcf6c2ff`
