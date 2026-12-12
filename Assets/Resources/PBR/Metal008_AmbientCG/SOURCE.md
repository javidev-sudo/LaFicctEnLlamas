# Asset source

- Asset: Metal 008 (`Metal008`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Metal008
- Download endpoint: https://ambientcg.com/get?file=Metal008_1K-JPG.zip
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Metal008_1K-JPG.zip`; SHA-256 `d8f6b8492944cfdcb9044016b7a73f2a7e7d8c36009778585bd2f88570ca0ba2`
- Archive maps: 1K JPG `Color`, `Displacement`, `Metalness`, `NormalDX`, `NormalGL`, and `Roughness`; no AO map. The archive also includes USD/project/preview files that are not imported.
- Selected source map dimensions: 1024 × 1024.
- Official API dimensions: 0 × 0 × 0; no physical reference size is published. Start with one UV repeat and defer visual scale acceptance to phase 8.
- Selected source map hashes (SHA-256):
  - `Color`: `89e08ccdd93901f03556b37d6361e39dee1ce614b13a10a13c73030ba6375c59`
  - `NormalGL`: `dfcc55d39b25f85494292072d2f4fe11edc7e2379176f4f9ee30d2f1c3933fc2`
  - `Metalness`: `d53e5feef7383569fc6046f817288cf91dcce6b4440534f4e3ada807be4cd3a5`
  - `Roughness`: `29009aec9ca06b0e7a5699e1e78dd65f16583aeb12d6d597c6324ec50bf23c51`
- Color treatment: source Color mean is approximately `(0.6694, 0.5127, 0.3986)` in normalized image RGB. The existing generated BronzePlaque texture mean is approximately `(0.4244, 0.3424, 0.1247)` in the Gamma-color-space project; tint `(0.634, 0.668, 0.313)` is the mean-matching starting point, not final visual acceptance.
- Imported `albedo.jpg`: exact source `Color` map (sRGB).
- Imported `normal.jpg`: exact source `NormalGL` map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=metalness, G=1 (no AO source), B=0 detail mask, A=1−roughness.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `89e08ccdd93901f03556b37d6361e39dee1ce614b13a10a13c73030ba6375c59`
- `normal.jpg` — `dfcc55d39b25f85494292072d2f4fe11edc7e2379176f4f9ee30d2f1c3933fc2`
- `mask.png` — `69ebbb7b63159d1bf1bf6c8139ea75e23318c34a260a6e53b2a55c3c05de6909`
