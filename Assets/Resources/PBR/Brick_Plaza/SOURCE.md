# Asset source

- Asset: Red Brick Pavers (`red_brick_pavers`)
- Publisher: Poly Haven; author(s): Amal Kumar
- Source page: https://polyhaven.com/a/red_brick_pavers
- License: CC0 1.0 Universal; https://polyhaven.com/license
- Source maps: official API `https://api.polyhaven.com/files/red_brick_pavers?resolution=1k`, JPG.
- Physical reference size: 1.8 m wide.
- Imported `albedo.jpg` and `normal.jpg` are byte-identical to the official 1K Diffuse and OpenGL Normal maps.
- Imported `mask.png` was checked pixel-by-pixel against the official `arm` map: output R=source B (Metal), G=source R (AO), B=0, A=255−source G (Roughness).

## Source map hashes (SHA-256)

- `albedo` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick_pavers/red_brick_pavers_diff_1k.jpg` — SHA-256 `50567d36dd6d9bbf4ef9b76f83ed08fcfc8faa0d2bdfe1c2de81de5978d851db`
- `normal` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick_pavers/red_brick_pavers_nor_gl_1k.jpg` — SHA-256 `2fc96080344b4053a1df3142a42d50bc29673b21b2b3ad48053d1ec9d37fb3b8`
- `arm` `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick_pavers/red_brick_pavers_arm_1k.jpg` — SHA-256 `3831a976e98395b464d0e36b3f584382cab571a850369704d8336d6b4b92541c`

## Imported output hashes (SHA-256)

- `albedo.jpg` — `50567d36dd6d9bbf4ef9b76f83ed08fcfc8faa0d2bdfe1c2de81de5978d851db`
- `normal.jpg` — `2fc96080344b4053a1df3142a42d50bc29673b21b2b3ad48053d1ec9d37fb3b8`
- `mask.png` — `3bafd885f380ed812ea243bdb83c9a2204b016bda14d7ac8bc3927543a23ee67`
