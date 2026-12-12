# Quaternius Ultimate House Interior Pack

- Creator: Quaternius.
- Pack page: https://quaternius.com/packs/ultimatehomeinterior.html
- Author-hosted mirror: https://opengameart.org/content/lowpoly-house-interior-pack (author shown as `quaternius`; license shown as CC0).
- License: CC0, as listed on the official pack page and the author-uploaded mirror. The downloaded archive itself does not include a separate license text file.
- Original archive: `ultimate_house_interior_pack_-_june_2020.zip`.
- Archive SHA-256: `e59e14f0c2f57c6e5d3a057a77deeb7416c4fe3a6bdc5f27c8431f8a0bd7bbbb`.
- Archive inventory: 123 FBX, 123 OBJ, 123 Blend files, 123 MTL files, and one preview image; the archive contains 497 entries including directories.
- Selection status: the files below are import candidates only; no prefab or catalog entry is approved until isolated scale, pivot, materials, and placement checks pass.

## Bathroom fixture import candidates

| Source member | Extracted path | Bytes | SHA-256 |
|---|---|---:|---|
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Sink.fbx` | `ImportCandidates/FBX/Bathroom_Sink.fbx` | 23036 | `5c845efc13e012e19c45406440058172fb41c54940ca30c0f528764342de52e6` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Toilet.fbx` | `ImportCandidates/FBX/Bathroom_Toilet.fbx` | 22268 | `2bcd3d5e4543b904becbbadca78c50c134e0f4a87f85a6182e8e64519f60aac5` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Toilet2.fbx` | `ImportCandidates/FBX/Bathroom_Toilet2.fbx` | 21020 | `7fd341620f15e66b31f0234f09154a4ce4bcfbef9854638b8e9ee602f13b2739` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Mirror1.fbx` | `ImportCandidates/FBX/Bathroom_Mirror1.fbx` | 15340 | `eb97bf073be126f337ebf13835107ac9b9a31aeba037a60c45d63e42272a18a7` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_Mirror2.fbx` | `ImportCandidates/FBX/Bathroom_Mirror2.fbx` | 16492 | `74c0fb0223b23179d500b1a0806f2af44d1c04439fc5d58a9fa5377546cda0f8` |
| `Ultimate House Interior Pack - June 2020/FBX/Bathroom_ToiletPaper.fbx` | `ImportCandidates/FBX/Bathroom_ToiletPaper.fbx` | 22524 | `84038ff2a0743816ba28a831c8ea03a1f77d1af67cf8b6206a119f076b44655b` |

## Excluded from the first bathroom candidate set

Bathtub, shower, washing-machine, towel, and toilet-paper-pile models remain in the source archive but are not extracted as campus restroom candidates.

## Isolated prefab candidates

Four fixtures/accessories were normalized and registered for technical evaluation only:

| Asset ID | Prefab | Source dimensions (m) | Normalized bounds (m) | Material slots |
|---|---|---:|---:|---|
| `quaternius.ultimate-house-interior.bathroom-sink` | `Processed/QuaterniusBathroomSinkVisual.prefab` | 1.389 × 1.447 × 0.815 | 0.6945 × 0.7235 × 0.4075 | `White` → `CeramicWhite`; `Grey` → `ChromeMetal` |
| `quaternius.ultimate-house-interior.bathroom-toilet` | `Processed/QuaterniusBathroomToiletVisual.prefab` | 1.197 × 1.901 × 1.691 | 0.5985 × 0.9505 × 0.8455 | `White` → `CeramicWhite` |
| `quaternius.ultimate-house-interior.bathroom-mirror1` | `Processed/QuaterniusBathroomMirror1Visual.prefab` | 0.64808 × 0.92966 × 0.10198 | 0.32404 × 0.46483 × 0.05099 | `Black` → `DarkMetal`; `Mirror` → `ChromeMetal` |
| `quaternius.ultimate-house-interior.bathroom-toiletpaper` | `Processed/QuaterniusBathroomToiletPaperVisual.prefab` | 0.29994 × 0.34440 × 0.17488 | 0.14997 × 0.17220 × 0.08744 | `Brown` → `WoodBrown`; `White` → `CeramicWhite`; `LightMetal` → `AluminumMetal` |

The imported FBX root has a local scale of 100. It is preserved beneath an outer `SourceModel` wrapper at uniform scale 0.5; the wrapper recenters X/Z and brings the lowest point to Y=0. Do not set the imported FBX root itself to 0.5, because that discards its imported 100× scale. The catalog stores measured normalized bounds and wrapper offsets.

`Assets/Resources/CampusAssets/CampusAssetCatalog.asset` records these four entries as `Candidate`, with CC0 provenance, source hashes, bathroom-only zones, anchors, and no collider policy. The mirror and toilet-paper holder use wall-mount anchors; the sink/toilet use base anchors. The fail-closed `ResolveApproved` API cannot place them yet. All prefab builds reuse existing generated materials; no `.mat` asset was edited.

Diagnostic screenshots captured in the isolated Editor preview (not the FICCT scene):

- [Normalized sink](../../../../../../Screenshots/ModelRenders/t6_quaternius_bathroom_sink_normalized_2026-11-30_v3.png)
- [Normalized toilet](../../../../../../Screenshots/ModelRenders/t6_quaternius_bathroom_toilet_normalized_2026-11-30_v3.png)

These candidates remain unplaced and unapproved for production. The isolated renders show angular, stylized geometry; bathroom circulation, collision behavior, and integrated lighting remain for the planned final validation phase.

## Bathroom accessory curation (T37)

`Bathroom_Mirror1.fbx` and `Bathroom_ToiletPaper.fbx` passed isolated geometry/material checks and were added as fail-closed `Candidate` entries only. Their imported FBX roots preserve scale 100 beneath a `SourceModel` wrapper at 0.5×. Wrapper offsets center the mirror `(0, 0.00010, -0.00551)` and the toilet-paper holder `(-0.00790, -0.03697, 0)`; the catalog stores the measured normalized bounds above. Neither has a collider. No live scene placement was performed.

`Bathroom_Mirror2.fbx` was inspected from both sides but deliberately not cataloged: its front preview reads as a nearly solid black oval, while the reverse is a flat dark gray surface. It remains an extracted source candidate, not an approved asset. T37 selected only Mirror1 and ToiletPaper; gameplay/layout acceptance is deferred to phase 8.

Diagnostic isolated candidate previews (not the FICCT scene):

- [Bathroom mirror 1 candidate](../../../../../../Screenshots/ModelRenders/t37_quaternius_bathroom_mirror1_candidate_2026-11-30.png)
- [Toilet-paper holder candidate, final AluminumMetal mapping](../../../../../../Screenshots/ModelRenders/t37_quaternius_bathroom_toiletpaper_candidate_v2_2026-11-30.png)
- [Mirror 2 front view (excluded)](../../../../../../Screenshots/ModelRenders/t37_quaternius_bathroom_mirror2_isolated_2026-11-30.png)
- [Mirror 2 reverse view (excluded)](../../../../../../Screenshots/ModelRenders/t37_quaternius_bathroom_mirror2_back_2026-11-30.png)

## Library shelf candidate

| Source member | Extracted path | Bytes | SHA-256 |
|---|---|---:|---|
| `Ultimate House Interior Pack - June 2020/FBX/Bookshelf.fbx` | `ImportCandidates/FBX/Bookshelf.fbx` | 15676 | `6125bb56f3cb545d82498af9bc3f72d7b98a53b0360b327b99275ea0ce8c0bca` |

The imported FBX root has scale 100 and measures 2.32 × 4.44 × 0.76 m. The isolated visual wrapper preserves the source root and applies uniform scale 0.5 with offset `(0, 0.0117583, 0)`, producing 1.16 × 2.22 × 0.38 m bounds with its base at Y=0. The model has one renderer, one plain white source material, no books, and no collider. The candidate prefab uses the existing `DarkMetal` material without editing that material asset.

`Assets/Resources/CampusAssets/CampusAssetCatalog.asset` records this as `quaternius.ultimate-house-interior.library-bookshelf`, category Furniture, library-only, FloorProp, and status `Candidate`. The isolated geometry is a simple open rack; it supplies shelving only and does not improve the current generated book shapes. Do not treat it as an approved library replacement or a complete library asset until that remaining visual gap is solved.

Diagnostic isolated previews (not the live FICCT scene):

- [Imported source model](../../../../../../Screenshots/ModelRenders/t6_quaternius_bookshelf_isolated_2026-11-30.png)
- [Candidate prefab with the existing DarkMetal profile](../../../../../../Screenshots/ModelRenders/t6_quaternius_library_bookshelf_candidate_2026-11-30.png)

## Indoor plant curation (T38)

The eight indoor-plant FBX files were extracted from the local CC0 archive solely for isolated inspection. The imported root scale is `100`; the measured source bounds already correspond to plausible meter-scale models, so the selected prefabs preserve that root under a wrapper scale of `1.0` rather than halving the plants. None is placed in the live scene.

| Model | Bytes | SHA-256 | Curation outcome |
|---|---:|---|---|
| `Houseplant_1.fbx` | 23324 | `20029d8f49768d4276968a9b610c49da4d7fb5c7c4e4a8cbeab8a148ae5e1182` | Excluded: sparse single-leaf silhouette and very dark planter. |
| `Houseplant_2.fbx` | 25980 | `a3f7e609ffd06fa8e251525fde14b6ec42cb71b58c865e0955e59301b89055cb` | Excluded: spiny cactus form is too specific for the current interior zones. |
| `Houseplant_3.fbx` | 27820 | `3944056bbad95a80e914c1304d638cb04bc3b2b3fad66b20ef7f4c56782b3c0f` | Excluded: sparse cactus silhouette and dark planter. |
| `Houseplant_4.fbx` | 24316 | `90b4799fb67084c3a20226b295c441fce935c425b8f9c94194643862f38460b4` | Excluded: narrow, sparse leaf cluster reads as a placeholder at the inspected view. |
| `Houseplant_5.fbx` | 30188 | `e973c11cab4ce23df262abd5b3a3a0cfb7cb9241abaf8abcd4bd0d180f55cda0` | Excluded: highly drooped, loosely connected leaf silhouette. |
| `Houseplant_6.fbx` | 35548 | `8ae6238920b53bd04df4cfa39f58c9e1bd8ac712020db335fec4d616aafa7f75` | Candidate: medium floor plant for library/office corners. |
| `Houseplant_7.fbx` | 29660 | `7211512ae209dcca280c0f87a867b6e07870e23c7d3f8eb855cafbfeaf488583` | Candidate: broad-leaf floor plant for library/office corners. |
| `Houseplant_8.fbx` | 25132 | `bdff50a3ba001a52585886b8d1f9d23d13d4e5e3005eb5a92f53eca678bd79f0` | Excluded: bare branch/tree form has no decorative foliage mass. |

Selected candidate measurements use Unity's imported renderer bounds. `Houseplant_6` is `1.03989 × 0.95861 × 1.05010 m`, wrapper offset `(0.04510, -0.00142, 0.04594)`; source slots `Grey/Brown/Plant_Green` map to existing `CeramicWhite/SoilBed/FoliageGreen`. `Houseplant_7` is `1.16625 × 0.88186 × 1.22006 m`, wrapper offset `(0.04514, -0.00150, -0.02398)`; source slots `Black/Brown/Plant_Green` map to the same existing PBR materials. Both catalog entries are `Candidate`, base-anchored, collider-free, foliage-placement-only, and restricted to `library`/`office`. No existing `.mat` file was modified.

Diagnostic source previews (isolated, front view):

- [Houseplant 1](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant1_isolated_2026-11-30.png)
- [Houseplant 2](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant2_isolated_2026-11-30.png)
- [Houseplant 3](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant3_isolated_2026-11-30.png)
- [Houseplant 4](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant4_isolated_2026-11-30.png)
- [Houseplant 5](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant5_isolated_2026-11-30.png)
- [Houseplant 6](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant6_isolated_2026-11-30.png)
- [Houseplant 7](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant7_isolated_2026-11-30.png)
- [Houseplant 8](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant8_isolated_2026-11-30.png)

Selected prefab previews (four-view composite):

- [Houseplant 6 candidate](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant6_candidate_2026-11-30.png)
- [Houseplant 7 candidate](../../../../../../Screenshots/ModelRenders/t38_quaternius_houseplant7_candidate_2026-11-30.png)

The excluded models remain unapproved source files only. The selected candidates have not been placed, approved for production, or evaluated in integrated gameplay; phase 8 remains the visual acceptance boundary.

## Library chair and table curation (T39)

The seven local furniture FBX files below were inspected with isolated Unity previews. Only `Chair_3.fbx` passed as a nonredundant generic reading/office chair candidate. The three round tables are low occasional-table forms rather than suitable study/work desks; no table was added to the catalog. These are not academic desks, lab equipment, or auditorium seating.

| Source member | Bytes | SHA-256 | Curation outcome |
|---|---:|---|---|
| `Chair_1.fbx` | 17212 | `1e9ac9b362e04c1bd31a973d6511ee2e94d4690743c95b326354804b9ed60616` | Excluded: plain ladder-back variant without a seat cushion; less useful than the selected upholstered candidate. |
| `Chair_2.fbx` | 21468 | `dea497bca60d1b83ec6588a4d01db8e930bd060b2b56ab0539ede699d5497d8b` | Excluded: cushioned chair with a simpler horizontal-slat back, visually redundant with the selected chair family. |
| `Chair_3.fbx` | 22428 | `e9fadad7fb5a7eb873f615106856cd3aea700c4e0071da2a411bb5f5f88f76de` | Candidate: cushioned vertical-slat chair for library/office reading areas; only selected chair in this audit. |
| `Chair_4.fbx` | 18508 | `2be9c8fe38176886b46603b86eb623d888491df09b9238734e4954b8cad3fda2` | Excluded: plain vertical-slat chair without a cushion; redundant with the selected chair silhouette. |
| `Table_RoundLarge.fbx` | 23388 | `b6c452cdd0c9b5eef1585a241fd3391c16ba3a38b28442f9178ad5a2f122878c` | Excluded: long oval, dual-pedestal dining form; not a study/work desk. |
| `Table_RoundSmall.fbx` | 25356 | `851f51638b4282983d8e7aa611d911baecd2e7eae02b910bf851422d6acf2060` | Excluded: low single-pedestal occasional table; the inspected scale is unsuitable for general study/work use. |
| `Table_RoundSmall2.fbx` | 28524 | `191a27a1577c9b468b6f75ed8852fae1d926c366d6f40f9ffdd19a370e989946` | Excluded: low three-foot pedestal occasional table; it does not fill the academic desk gap. |

`Chair_3` keeps the imported FBX root scale `100` and its `270.02°` X-axis import conversion. Its visual wrapper uses a uniform `0.5` scale and offset `(0, 0.003277, 0.018947)`, producing measured base-anchored bounds of `0.380861 × 0.847019 × 0.418754 m`. Source slots map to existing materials only: `Wood_Dark` → `WoodBrown`; `Cushin` → `CharcoalGray`. The prefab has one renderer, no collider, `FloorProp` placement, `library`/`office` zones, exact scale range `1×`, and catalog status `Candidate`. No `.mat` was edited and no candidate was placed in the live scene.

The imported model's X-axis rotation is required for the chair to stand upright. Resetting it to identity tips the chair onto its side; the catalog seam explicitly verifies that the wrapper preserves the source import rotation.

Isolated source previews (diagnostic only):

- [Chair 1](../../../../../../Screenshots/ModelRenders/t39_quaternius_chair1_source_2026-11-30.png)
- [Chair 2](../../../../../../Screenshots/ModelRenders/t39_quaternius_chair2_source_2026-11-30.png)
- [Chair 3](../../../../../../Screenshots/ModelRenders/t39_quaternius_chair3_source_2026-11-30.png)
- [Chair 4](../../../../../../Screenshots/ModelRenders/t39_quaternius_chair4_source_2026-11-30.png)
- [Large round table](../../../../../../Screenshots/ModelRenders/t39_quaternius_roundlarge_source_2026-11-30.png)
- [Small round table](../../../../../../Screenshots/ModelRenders/t39_quaternius_roundsmall_source_2026-11-30.png)
- [Small round table variant](../../../../../../Screenshots/ModelRenders/t39_quaternius_roundsmall2_source_2026-11-30.png)
- [Chair 3 with reused PBR materials](../../../../../../Screenshots/ModelRenders/t39_quaternius_chair3_remap_preview_2026-11-30.png)
- [Selected library-chair candidate prefab](../../../../../../Screenshots/ModelRenders/t39_quaternius_library_chair3_candidate_2026-11-30.png)

These previews are not integrated visual acceptance. The candidate remains unapproved and unplaced; T6 still lacks verified academic desks, lab equipment, auditorium seating, and exterior vegetation models.

## Library sofa and armchair curation (T40)

The eight local sofa and armchair FBX files below were inspected with isolated Unity previews. Only `Couch_Medium1.fbx` and `Couch_Small1.fbx` passed as a cohesive, nonredundant lounge pair for library/office reading areas. None of these models are academic desks, lab equipment, or auditorium seating.

| Source member | Bytes | SHA-256 | Curation outcome |
|---|---:|---|---|
| `Couch_L.fbx` | 43868 | `4c61b06271e064063f692f2f239fcffdfae929b4587df654b1f1b25163aa7d0b` | Excluded: bulky L-shaped sectional form; oversized for library/office reading corners. |
| `Couch_Large1.fbx` | 44524 | `2b4117197f598b659c579dd8886cd7056ffd88ee4ce066661bbb4dafaba8ba29` | Excluded: dark red three-seat sofa, clashes with the selected cohesive pair. |
| `Couch_Large2.fbx` | 43644 | `e96c77438e710c61675a6a9b91d4db9d2028e92f62538f11988dcbbb56e6e343` | Excluded: flat/blocky beige variant. |
| `Couch_Large3.fbx` | 37276 | `97ebb6738907fcf25823fb6cea5c12e1d26e46dab8138e3e2adb4441c9b9f753` | Excluded: green sofa with unconvincing proportions. |
| `Couch_Medium1.fbx` | 35132 | `97234d176b72176d4d0dd9fd16b405f0d625b30d0910e096f91147dc65e926b5` | Candidate: two-seat lounge sofa for library/office reading areas. |
| `Couch_Medium2.fbx` | 32396 | `275af02517963c1599ce78dee896bdea5cae25eb7f422d3d9913292b4d0a7c1b` | Excluded: mustard/wood style incompatible with the selected pair. |
| `Couch_Small1.fbx` | 31852 | `5723b4ddd8d7d6801501eff40bb1989abf1c896b19f0a75a0c519acfefce8237` | Candidate: matching armchair for `Couch_Medium1` in library/office reading areas. |
| `Couch_Small2.fbx` | 23644 | `e88ade5fdd6869899112bbbc4347d0e4968a1002a22f45eeeef1db7f636c045a` | Excluded: dark beige armchair with low visual legibility. |

Both selected models keep the imported FBX root scale `100` and `270.02°` X-axis import conversion beneath a `0.3×` wrapper with offset `(0, 0.0039297, 0.024528)`, producing base-anchored bounds of `1.4064 × 0.5730 × 0.6610 m` (`quaternius.ultimate-house-interior.library-sofa-medium-1`) and `0.8656 × 0.5730 × 0.6610 m` (`quaternius.ultimate-house-interior.library-sofa-small-1`). Source slots map to existing materials only: `Couch_Blue` → `CharcoalGray`; `Black` → `DarkMetal`. Both prefabs have one renderer, no collider, `FloorProp` placement, `library`/`office` zones, exact scale range `1×`, and catalog status `Candidate`.

Isolated previews (diagnostic only):

- [Couch L](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_l_source_2026-11-30.png)
- [Couch Large 1](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_large1_source_2026-11-30.png)
- [Couch Large 2](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_large2_source_2026-11-30.png)
- [Couch Large 3](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_large3_source_2026-11-30.png)
- [Couch Medium 1](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_medium1_source_2026-11-30.png)
- [Couch Medium 2](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_medium2_source_2026-11-30.png)
- [Couch Small 1](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_small1_source_2026-11-30.png)
- [Couch Small 2](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_couch_small2_source_2026-11-30.png)
- [Sofa Medium 1 neutral candidate](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_library_sofa_medium1_neutral_2026-12-03.png)
- [Sofa Small 1 neutral candidate](../../../../../../Screenshots/ModelRenders/T40_Sofas/t40_quaternius_library_sofa_small1_neutral_2026-12-03.png)
