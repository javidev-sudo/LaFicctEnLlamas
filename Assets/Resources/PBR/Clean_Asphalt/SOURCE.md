# Source: Clean Asphalt

- Asset page: https://polyhaven.com/a/clean_asphalt
- Author: Dimitrios Savva
- License: CC0 (verified on https://polyhaven.com/license)
- Download: 1K JPG maps (1024 × 1024).
- Source tile width: 2.1 m.
- Maps: Poly Haven Diffuse → `albedo.jpg`; Normal (GL) → `normal.jpg`; AO/Rough/Metal (ARM) → URP Lit mask `mask.png`.
- ARM conversion: output R=Metallic, G=AO, B=0, A=1−Roughness; `mask.png` is a derived linear mask, not a source map.
- Unity import: albedo uses sRGB; normal uses Normal Map / OpenGL green orientation; mask is linear.

## Downloaded source map SHA-256
- `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/clean_asphalt/clean_asphalt_diff_1k.jpg` — `ddf9224e9cfa3eb2998d9097e4cd34bd3630c85e0e6798e5a0a000415a684083`
- `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/clean_asphalt/clean_asphalt_nor_gl_1k.jpg` — `99cdf6b6f0b8a319d206e1d561bf2a5d9933d8d33e1d685f8e25388101d21310`
- `https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/clean_asphalt/clean_asphalt_arm_1k.jpg` — `dedb9a28ebadd2848856af8672eeabed1286b5729c3387c0734efa66819dbed3`

## Imported map SHA-256
- `albedo.jpg` — `ddf9224e9cfa3eb2998d9097e4cd34bd3630c85e0e6798e5a0a000415a684083`
- `normal.jpg` — `99cdf6b6f0b8a319d206e1d561bf2a5d9933d8d33e1d685f8e25388101d21310`
- `mask.png` — `8781de8e9d1d28bbf8e71eb0594db629f369e5025c620357051498a8db374a7d`
