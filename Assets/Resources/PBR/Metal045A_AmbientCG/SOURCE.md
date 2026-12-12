# Asset source

- Asset: Metal 045 A (`Metal045A`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Metal045A
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Metal045A_1K-JPG.zip`; SHA-256 `fb24e1e935344917a72d63a6864fc32e8eb4a7cfccbce6eb89e36244a4ba7e0e`
- Source maps: 1K JPG `Color`, `NormalGL`, `Metalness`, and `Roughness`; the archive contains no AO map.
- Source map dimensions: 1024 × 1024.
- Physical reference size: not stated on the official page; T23 starts at one UV repeat and defers visual assessment to phase 8.
- Imported `albedo.jpg`: source `Color` map (sRGB).
- Imported `normal.jpg`: source `NormalGL` map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=metalness, G=1 (no AO source), B=0 detail mask, A=1−roughness.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `920bc08dddd98051ad98ee878e65d43208cbda842c305589d5c9b4e0f031fbb4`
- `normal.jpg` — `bfc6fe54c520cdc308951176e57a73a582805a29ff4f5873b5f03f94abeeabc6`
- `mask.png` — `bc8d37b8dd634045c96620fc1eb0b0b1de01db3d7eded6cd442e105eb94f69c3`
