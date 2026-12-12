# Asset source

- Asset: Dark Wood (`dark_wood`)
- Publisher: Poly Haven; author(s): Dario Barresi (baking), Dimitrios Savva (photography), Rico Cilliers (tiling)
- Source page: https://polyhaven.com/a/dark_wood
- License: CC0 1.0 Universal; https://polyhaven.com/license
- Source maps: official API `https://api.polyhaven.com/files/dark_wood?resolution=1k`, JPG.
- Physical reference size: 2 m wide.
- Imported `albedo.jpg` and `normal.jpg` are byte-identical to the official 1K Diffuse and OpenGL Normal maps.
- Imported `mask.png` was checked pixel-by-pixel against the official `arm` map: output R=source B (Metal), G=source R (AO), B=0, A=255−source G (Roughness).

## Source map hashes (SHA-256)

- `albedo` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/dark_wood/dark_wood_diff_1k.jpg` — SHA-256 `d68da31655bf47024af893156a6a01a6c95bb60f55d97e2dc9bdd47be320e5b5`
- `normal` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/dark_wood/dark_wood_nor_gl_1k.jpg` — SHA-256 `c42541f1bda0a14b39f120c24407eeba699af8ac85b371c7cef98ffd7d7b13bf`
- `arm` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/dark_wood/dark_wood_arm_1k.jpg` — SHA-256 `01553cfe4659fa391ca05e0baf6e4f7f239927715ae2fd2cebec1413a69da1d6`

## Imported output hashes (SHA-256)

- `albedo.jpg` — `d68da31655bf47024af893156a6a01a6c95bb60f55d97e2dc9bdd47be320e5b5`
- `normal.jpg` — `c42541f1bda0a14b39f120c24407eeba699af8ac85b371c7cef98ffd7d7b13bf`
- `mask.png` — `9f662fa1da62bf7523df57932bc3328a54ba320a6ecac6d6b310e02475bc78fa`
