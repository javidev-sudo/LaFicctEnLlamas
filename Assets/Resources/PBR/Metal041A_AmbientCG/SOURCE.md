# Asset source

- Asset: Metal 041 A (`Metal041A`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Metal041A
- Download endpoint: https://ambientcg.com/get?file=Metal041A_1K-JPG.zip
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Metal041A_1K-JPG.zip`; SHA-256 `81a973d9ef9b0627fb9240438c1d6f26b916683de23ae5a00cb6e990b9fdc895`
- Archive map inventory: 1K JPG `Color`, `Displacement`, `Metalness`, `NormalDX`, `NormalGL`, and `Roughness`; no AO map. Only `Color`, `NormalGL`, `Metalness`, and `Roughness` are used. The archive also includes source/project and preview files that are not imported.
- Selected source map dimensions: 1024 × 1024.
- Selected source map hashes (SHA-256):
  - `Color`: `7119e5e3dc31e38ce7ba685053c34c66708e9461af94863a672a8ff61b8edcb0`
  - `NormalGL`: `866d5fc5d5bda6956e0e47d6e1d8434272a35b405eb8034b1ba0519180eb5966`
  - `Metalness`: `6df56e2542d86e07aa2845eb6cee59d0b8579d29f42e55ddabd9adac0025fce4`
  - `Roughness`: `6e6699a0008f2c0a393baa01f0251b0059e4c350686b10783d9772f94730ce54`
- Physical reference size: not stated on the official page; start with one UV repeat and defer visual acceptance to phase 8.
- Color treatment: the source Color map's measured mean is approximately `(0.7153, 0.7300, 0.7330)` in normalized image RGB. In this Gamma-color-space project, tint `(0.168, 0.178, 0.191)` brings its average near the existing procedural WroughtIron color `(0.12, 0.13, 0.14)`; this is a data-based starting point, not final visual acceptance.
- Imported `albedo.jpg`: source `Color` map (sRGB).
- Imported `normal.jpg`: source `NormalGL` map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=metalness, G=1 (no AO source), B=0 detail mask, A=1−roughness.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `7119e5e3dc31e38ce7ba685053c34c66708e9461af94863a672a8ff61b8edcb0`
- `normal.jpg` — `866d5fc5d5bda6956e0e47d6e1d8434272a35b405eb8034b1ba0519180eb5966`
- `mask.png` — `32d5d414d6af849e6157b2334a549e59ed0bab02491b47aa7ea6d5615e12349e`
