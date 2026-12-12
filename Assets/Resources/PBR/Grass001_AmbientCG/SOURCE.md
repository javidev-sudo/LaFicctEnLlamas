# Asset source

- Asset: Grass 001 (`Grass001`)
- Publisher: ambientCG
- Source: https://ambientcg.com/view?id=Grass001
- License: CC0 1.0 Universal; https://docs.ambientcg.com/license/
- Source archive: `Grass001_1K-JPG.zip` (1K JPG)
- Source archive SHA-256: `902f447a64171c8099589642d5bf2d1d6e52c40e94d957eb78eae722084b0cfb`
- Source dimensions: approximately 1.4 m × 1.4 m
- Downloaded: 2026-11-27

## Imported maps

- `albedo.jpg`: source `Grass001_1K-JPG_Color.jpg`.
- `normal.jpg`: source `Grass001_1K-JPG_NormalGL.jpg` (OpenGL convention).
- `mask.png`: URP Lit mask packed as R=0 (metallic), G=ambient occlusion, B=0, A=1−roughness (smoothness), from the source AO and roughness maps.

Displacement and the DirectX normal map are not imported. Unity import settings keep the albedo in sRGB and import normal/mask data as linear.
