# Asset source

- Asset: Tiles 001 (`Tiles001`)
- Publisher: ambientCG
- Source page: https://ambientcg.com/view?id=Tiles001
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Tiles001_1K-JPG.zip`; SHA-256 `d434b16c7deeebeb76fece547f12a5f4348b40da17d9b3fed33a22727381a0c4`
- Source maps: 1K JPG `Color`, `NormalGL`, and `Roughness`; the archive contains no AO or metallic map.
- Physical reference size: not stated on the official page; keep the existing per-surface tiling and evaluate it at final visual acceptance.
- Imported `albedo.jpg`: source `Color` map (sRGB).
- Imported `normal.jpg`: source `NormalGL` map (OpenGL normal convention).
- Imported `mask.png`: URP Lit Mask Map packed as R=0 metallic, G=1 (no AO source), B=0 detail mask, A=1−roughness.

## Imported output hashes (SHA-256)

- `albedo.jpg` — `6f8be2ade173fc1fd8cf71669438f578e70cb3ba1f31e911d5f0843a0f30ca0d`
- `normal.jpg` — `8d57ad98b599a0a41c61d8b64ecc82e19c300d8969b9300891edd48ffc616bdc`
- `mask.png` — `01473eae4cd4a2d0852a70d539276e9a3c7a283247e59f1a7b26f43a87749cce`
