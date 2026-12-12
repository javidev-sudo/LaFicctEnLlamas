# Módulo 236 FICCT — Master Visual Realism & Graphics Overhaul Specification

> **Target Audience:** Next AI Agent / Senior Graphics Engineer  
> **Project:** *Terror en la FICCT* (Unity 6000.6.7f1, Universal Render Pipeline)  
> **Status:** Authoritative Architectural Blueprint & Implementation Specification  
> **Language Contract:** Specification in English; user-facing dialogue in user's language.

---

## 1. Executive Summary & Root Cause Analysis

### 1.1 The Problem
The current procedural implementation relies on geometric primitives (spheres, boxes, cylinders) with generated pixel-noise textures. While structurally sound per architectural blueprints and campus photographs, the visual outcome looks primitive and unpolished ("low-poly tech demo / prototype"). 

### 1.2 Root Causes
1. **Geometric Primitives instead of Micro-detailed Meshes:**
   - Trees built with spheres and cylinders lack authentic branch nodes, bark crevices, bark peeling, and irregular organic growth.
   - Foliage leaves lack alpha-cutout geometry, vertex color wind animation, and translucency.
   - Vehicles and furniture have hard 90-degree polygonal corners without edge bevels, chamfers, or sub-surface detail.
2. **Absence of High-Fidelity PBR Texture Maps:**
   - Only basic Albedo textures with procedural noise exist. Real PBR rendering requires:
     - High-definition Albedo (BC7/PNG, 2K/4K).
     - Tangent-space Normal maps (DXT5nm / BC5) for surface micro-roughness, cracks, brick mortar, and wood/bark fissures.
     - Packed Mask Maps: `R` = Metallic, `G` = Ambient Occlusion, `B` = Detail Map, `A` = Smoothness.
     - Height/Displacement maps for parallax occlusion mapping on brick pavers and cobblestone.
3. **Missing Specialized Shaders:**
   - **Foliage:** Leaves look like solid plastic balls because they lack Two-Sided Subsurface Scattering (SSS) and Transmission. In real life, tropical sunlight transmits through palm fronds and ficus leaves.
   - **Glass:** Current windows and doors are semi-transparent colored boxes without Fresnel reflectance, chromatic refraction, roughness maps, or grime/dirt gradients.
   - **Mirrors:** Restroom mirrors are flat grey/white textures with no real-time planar reflection or cubemap probing.
4. **Crude Graphics Settings Interface:**
   - The current settings switcher is an IMGUI debug HUD or primitive switcher overlay rather than a full AAA in-game settings modal view with tabs, sliders, live resolution scaling, and saved preferences.

---

## 2. In-Game Graphics Settings Menu (The "HUB")

The user explicitly requested replacing the current crude switcher with a modern, authentic in-game settings view.

### 2.1 UI Architecture
* **Technology:** Use the existing Unity UI (`UnityEngine.UI` / uGUI Canvas) as the single UI stack for this redesign. Do not mix UI Toolkit into the same menu; evaluate any framework migration as separate work.
* **Trigger:** Accessible via the `ESC` key / Pause menu, or a dedicated "Settings" button from the main title/pause screen.
* **UX Behavior:**
  * Freezes or blurs the background gameplay view (via Depth of Field / Post-processing blur).
  * Smooth tab transitions: **[Display]**, **[Graphics & Quality]**, **[Post-Processing]**, **[Controls]**, **[Audio]**.
  * Dynamic apply button with a 15-second "Revert to Previous Settings" countdown on display mode / resolution changes.
  * Preferences saved persistently to `PlayerPrefs` or `Application.persistentDataPath/graphics_settings.json`.

### 2.2 Settings Options Matrix
| Category | Control | Options / Range | Technical Implementation |
|---|---|---|---|
| **Display** | Window Mode | Fullscreen Exclusive, Borderless Window, Windowed | `Screen.fullScreenMode` |
| **Display** | Resolution | Dropdown populated from `Screen.resolutions` | `Screen.SetResolution(w, h, mode)` |
| **Display** | V-Sync | Disabled, Every V-Blank (60Hz), Every Second V-Blank (30Hz) | `QualitySettings.vSyncCount` |
| **Display** | Frame Rate Cap | 30 FPS, 60 FPS, 120 FPS, 144 FPS, Unlimited | `Application.targetFrameRate` |
| **Quality** | Overall Preset | Low, Medium, High, Ultra, Custom | Applies pipeline asset tiers |
| **Quality** | Texture Quality | Full Resolution, Half, Quarter | `QualitySettings.globalTextureMipmapLimit` |
| **Quality** | Anisotropic Filtering | Off, 2x, 4x, 8x, 16x | `QualitySettings.anisotropicFiltering` |
| **Quality** | Anti-Aliasing | Off, FXAA, SMAA, TAA (Temporal Anti-Aliasing) | `UniversalAdditionalCameraData.antialiasing` |
| **Lighting** | Shadow Quality | Off, Hard Shadows, Soft Shadows | `UniversalRenderPipelineAsset.shadowSupport` |
| **Lighting** | Shadow Resolution | 1024, 2048, 4096 | `UniversalRenderPipelineAsset.mainLightShadowmapResolution` |
| **Lighting** | Shadow Distance | 30m, 60m, 100m, 150m | `UniversalRenderPipelineAsset.shadowDistance` |
| **Foliage** | Grass Density | Off (0%), Low (30%), Medium (60%), High (100%) | Toggles density of instantiated grass tufts / buffers |
| **Foliage** | Wind Sway | Enabled / Disabled | Sets global shader variable `_WindStrength` |
| **Post-Process**| Ambient Occlusion | Off, Low, High (SSAO Radius & Intensity) | `ScreenSpaceAmbientOcclusion` feature in URP |
| **Post-Process**| Bloom | Off, Subtle, Cinematic | Toggles `Bloom` volume component |
| **Post-Process**| Motion Blur | Off, Low, High | Toggles `MotionBlur` volume component |
| **Post-Process**| Depth of Field | Off, Cinematic Bokeh | Toggles `DepthOfField` volume component |

---

## 3. Shaders & Rendering Pipeline Specification

### 3.1 Two-Sided Foliage & Subsurface Scattering (SSS) Shader
* **Shader Graph / HLSL:** `Universal Render Pipeline/Custom/Foliage_SSS`
* **Features:**
  * Double-sided rendering (Cull Off).
  * Transmission / Subsurface Scattering: Back-lit sunlight penetrates leaves with a warm yellow-green tint (`_TransmissionColor`).
  * Vertex Animation (Wind Displacement): Smooth sine-wave sway driven by wind direction and amplitude, masked by UV coordinates (leaf tips sway, stems stay anchored).
  * Alpha-cutoff with Dithered LoD crossfade support.

### 3.2 Physically-Based Architectural Glass Shader
* **Shader Graph / HLSL:** `Universal Render Pipeline/Custom/Architectural_Glass`
* **Features:**
  * Surface Type: Transparent with Blended Alpha or Additive Fresnel.
  * Schlick's Fresnel Approximation: High reflectivity at grazing angles, high transparency when viewed perpendicularly.
  * Micro-roughness map for dust, fingerprint smudges, and rain streaks.
  * Subtle chromatic aberration and tinted edge refraction for double-glazed commercial window panes (Photos 01, 49, 58).

### 3.3 Planar Reflection / Restroom Mirror Shader
* **Shader Graph / HLSL:** `Universal Render Pipeline/Custom/Planar_Mirror`
* **Features:**
  * Planar reflection camera script (`MirrorReflectionCamera.cs`) attached to mirror planes.
  * Renders inverted camera view to a `RenderTexture` (1024x1024).
  * Metallic = 1.0, Smoothness = 0.98.
  * Subtle silvering edge tarnish / oxidation mask around the borders for authentic campus mirrors.

### 3.4 Wet Surface & Rain Puddle Decal Shader
* **Shader Graph / HLSL:** `Universal Render Pipeline/Custom/WetDecal`
* **Features:**
  * Smoothness boost (0.95+) with darkened Albedo (water absorption) in low areas.
  * Normal map flattening in puddles to create perfect water-surface mirrors.
  * Animated rippling normal map for outdoor rain and drainage gutters (Photos 58, 68).

---

## 4. Materials & Texture Assets Inventory

Each material requires high-resolution PBR channels (Albedo, Normal, Mask Map [Metallic/AO/Detail/Smoothness]):

### 4.1 Architectural Materials
| Material Key | Real Photo Reference | Visual Description & Technical Parameters |
|---|---|---|
| `PrecastFacadeConcrete` | Photos 01, 15, 58 | Light beige/grey precast concrete panels with subtle formwork seams, tie-holes, and slight rainwater runoff weathering. Roughness: 0.72. |
| `DarkFacadeFrame` | Photos 01, 58 | Charcoal dark painted concrete portico portal frame. Matte finish, micro-spall at base. Smoothness: 0.25. |
| `CorridorLimeGreen` | Photos 20, 24, 27 | Iconic FICCT lime-green corridor accent wall paint (hex `#88A636` to `#9EC842`). Semi-gloss washable latex paint. Smoothness: 0.55. |
| `TerrazzoCorridorFloor` | Photos 20, 24, 28 | 40x40cm polished terrazzo tiles with marble aggregates, brass divider strips, and high specular reflection. Smoothness: 0.85. |
| `AcousticCeilingDrop` | Photos 20, 27, 47 | 60x60cm mineral fiber acoustic suspended ceiling tiles with white aluminum T-bars and recessed LED panel diffusers. |
| `RestroomWhiteWallTile` | Photos 22, 23 | 20x30cm glazed white ceramic subway tiles with grey grout joints. Smoothness: 0.90, Metallic: 0.05. |
| `RestroomGraniteCounter` | Photos 22 | Solid black and grey speckled polished granite vanity countertop with undercut beveled edge. Smoothness: 0.92. |
| `CorrugatedZincRoof` | Photos 53, 54, 64 | Galvanized trapezoidal corrugated sheet metal with zinc spangle crystallization and subtle oxidation spots. Metallic: 0.85. |
| `SolarLouverAluminum` | Photos 01, 58 | Anodized white horizontal aluminum sun louvers (quiebrasoles). Metallic: 0.60, Smoothness: 0.45. |

### 4.2 Site & Grounds Materials
| Material Key | Real Photo Reference | Visual Description & Technical Parameters |
|---|---|---|
| `RedBrickPaver` | Photos 34, 36, 66, 67 | Herringbone / basketweave baked red terracotta pavers. Mortar joints, surface chips, moss/efflorescence stains. Normal map + Height map. |
| `AsphaltRoad` | Photos 55, 58, 71 | Weathered asphalt with bitumen tar patches, coarse gravel aggregate, and faint fading yellow centerlines. Roughness: 0.85. |
| `YellowSafetyCurb` | Photos 58, 64 | Vivid industrial yellow safety paint on concrete curb with tire rubber scuff marks and chipped edges showing grey concrete beneath. |
| `CampusLawnTurf` | Photos 68, 71 | Patchy tropical carpet grass (Gramillón / Bermuda) with varying green and sun-baked yellow-brown patches, clover, and dandelions. |
| `DarkCompostSoil` | Photos 34, 66 | Dark rich organic planter soil with wood chips, peat moss, and moisture-darkened hollows. Roughness: 0.95. |

### 4.3 Foliage Materials
| Material Key | Real Photo Reference | Visual Description & Technical Parameters |
|---|---|---|
| `PalmTrunkRinged` | Photos 34, 66 | Royal Palm trunk with alternating horizontal ring ridges (frond scars), grey-brown fibrous bark, and basal swell. |
| `PalmCrownshaftGreen` | Photos 34, 66 | Glossy emerald green crownshaft sheath at the top of the trunk. High smoothness (0.75), subtle wax sheen. |
| `PalmFrondAlpha` | Photos 34, 66 | Realistic feathered pinnate palm fronds with individual leaflets on an alpha cutout texture. SSS transmission enabled. |
| `CraggyBarkFurrow` | Photos 55, 71 | Deeply fissured, weathered bark for Ficus and Tajibo trees with vertical ridges, knot hollows, and green lichen flecks. |
| `FicusLeafClustered` | Photos 55, 68, 71 | Glossy oval tropical leaves with pointed tips, deep green core tones, and chartreuse sunlit tips with SSS transmission. |

---

## 5. Geometry & 3D Pieces Overhaul

### 5.1 Vehicles & Mobility Models
Replace current primitive box models with bevel-chamfered detailed models or imported optimized meshes:
1. **Sedan & SUV:**
   * Curved aerodynamic body panels with realistic shut lines (door/trunk/hood gaps).
   * Double-wishbone suspension assembly with visible coil springs and disc brake rotors with painted Brembo calipers.
   * Multi-spoke alloy wheels with radial tire tread geometry, side wall lettering, and tire valve stems.
   * Headlight assemblies: Chrome parabolic reflector buckets, projector lenses, amber turn signal lenses, and LED daytime running light strips.
   * Curved tinted glass windshield and windows with black perimeter frit border.
   * Interior: Dashboard, steering wheel, driver/passenger bucket seats with headrests, rear-view mirror.
2. **Touring Motorcycle:**
   * Steel tubular trellis frame with rear swingarm and monoshock.
   * Twin-cylinder engine block with cooling fins, chrome exhaust headers, and dual silencers.
   * Wire-spoke or cast alloy wheels with dual front drilled disc brakes.
   * Teardrop fuel tank, dual saddle seat, clip-on handlebars with mirrors, and dual hard touring side panniers.

### 5.2 Campus Foliage & Landscape Geometry
1. **Royal Palms (*Roystonea regia*):**
   * Curving, tapering column trunk with 32 ringed segments.
   * Top crownshaft sheath (1.2m tall).
   * 18-24 gracefully arching feathered fronds arranged in a spherical crown, drooping under gravity with distinct leaflets.
2. **Shade Trees (*Ficus benjamina / Tajibo / Toborochi*):**
   * Sprawling root buttresses flaring into the lawn.
   * Gnarled, asymmetrical trunk splitting into 5-7 major primary limbs, which divide into secondary and tertiary twigs.
   * Canopy assembled from branched leafy foliage cards (quads with cross-planes) instead of solid spheres or ellipsoids.
3. **Lawns & Undergrowth:**
   * Instantiated 3D grass blade clumps (500–1000 tufts per lawn patch) rendered via GPU instancing (`DrawMeshInstancedIndirect`) or clustered billboards with vertex sway.
   * Wildflower heads (white clover, yellow dandelion) interspersed naturally.
   * Brick seam weeds popping out of pavement expansion joints (Photos 55, 71).

### 5.3 Furniture & Interior Props
1. **Classrooms & Auditorium:**
   * Ergonomic molded blue polypropylene student chairs with ribbed backings and tubular steel sled frames.
   * Melamine laminate desks with steel book racks underneath and rubber foot caps.
   * Teacher's desk with locked drawer bank, power strip, and monitor cable grommet.
   * Projector mounted on an articulated ceiling bracket with lens reflection.
   * Auditorium presidential long table with dark skirt panel, desktop conference goose-neck microphones, and draped fabric Bolivian/Santa Cruz flags.
2. **Computer Labs (Floor 4):**
   * 40 individual workstation setups: Mid-tower PC chassis with front USB ports/power LED, 24" widescreen monitor with desktop stand, mechanical keyboard, optical mouse, and power/VGA cable harnesses.
   * Server rack cabinet in Floor 4 Data Center with glowing activity LEDs, patch panels, and cabling management.
3. **Restrooms:**
   * Wall-mounted white porcelain washbasins with chrome lever faucets and chrome P-traps underneath.
   * Commercial wall-hung urinals with chrome flushometers (in Men's restrooms).
   * Partition cubicle walls raised 15cm on stainless steel leg posts, doors with indicator privacy latches and coat hooks.
   * Wall-width mirrors with real planar reflection or probe mapping.

---

## 6. Implementation Roadmap for Next AI / Phase

```mermaid
flowchart TD
    Phase0["Phase 0: AI-Owned Classroom Pilot<br/>- Placement + geometry + materials + lighting<br/>- Source-to-verification workflow"] --> Phase1["Phase 1: Specialized URP Shaders<br/>- Foliage SSS + Wind<br/>- Architectural Glass<br/>- Planar Mirror Reflection"]
    Phase1 --> Phase2["Phase 2: In-Game Graphics Settings Menu<br/>- Canvas / UI Toolkit View<br/>- Quality / Resolution / Foliage Sliders<br/>- PlayerPrefs Persistence"]
    Phase2 --> Phase3["Phase 3: High-Res PBR Textures & Materials<br/>- Albedo, Normal, Mask Map 2K<br/>- Architectural, Site & Foliage Catalog"]
    Phase3 --> Phase4["Phase 4: High-Detail Geometry & Props<br/>- Beveled Furniture & Lab PCs<br/>- Detailed Vehicles & Motorcycle<br/>- Branched Trees & GPU Grass Tufts"]
    Phase4 --> Phase5["Phase 5: Lighting, Probes & Post-Processing<br/>- Reflection Probes per Room<br/>- URP Volumes: SSAO, Bloom, Color Grading"]
```

### 6.0 Phase 0: AI-Owned Classroom Vertical Slice

**Goal:** Prove one complete AI-led path from a visible defect to a root-cause correction and verified render before applying the workflow across the project.

**Scope:** Use `Screenshots/ModelRenders/render_12_classroom_whiteboard_desks.png` as the baseline for one classroom. Address the visible layout and placement of desks, chairs, and teaching fixtures, plus the geometry, materials, and lighting needed to meet the approved classroom reference. Leave other rooms, vehicles, campus foliage, and the graphics settings menu unchanged during this pilot.

**Ownership:** The AI traces each defect to its authoritative builder or configuration and changes that source rather than adding a camera-specific offset or one-off scene patch. The human supplies or approves the visual reference and makes the final acceptance decision; the human does not manually repair the pilot geometry. Do not hand-edit generated Unity scene or prefab YAML. If `RULES.md` prevents the AI from using a safe, authoritative edit path required by this pilot, resolve that ownership boundary before implementation rather than bypassing the YAML restriction.

**Workflow:**
1. Capture the current classroom view and record the exact reference image, camera, and relevant render settings.
2. Create a defect map: screenshot evidence → affected object/zone → owning builder or configuration → invariant and check that will prevent recurrence.
3. Fix one root-cause cluster at its source and add or extend a regression check. Declare intentional contacts or overlaps (for example, joined parts of one assembly) explicitly; do not treat them as accidental intersections.
4. Re-render the affected classroom camera and compare it with the same reference. Run the full screenshot capture and architectural sanity suite when closing the pilot, not after every small edit.
5. If the same acceptance check still fails after a correction batch, stop and re-map the source and diagnosis before editing again. Do not add another local offset to force one view to look correct.

**Acceptance gate:**
- Every visible pilot defect has an owning source and a corresponding regression check or documented visual criterion.
- Furniture and fixtures match the approved room layout; objects intended to rest on a surface are supported, and there are no unintended floating pieces, clipping, or broken seams. Any intentional overlap is explicitly listed.
- In the fixed classroom view, lighting preserves readable detail without blown-out fixtures, and visible materials and shapes pass the photographic comparison and Section 9 red-flag checklist.
- Focused placement checks pass, the full architectural sanity suite passes, and `FicctScreenshotTool.CaptureAll()` shows no new regression in other views.

Only after this gate is accepted should the same source-to-verification workflow be applied to the remaining visual overhaul phases.

### 6.1 Phase 1: Specialized Shaders (URP)
1. Implement `Foliage_SSS.shadergraph` or HLSL shader supporting two-sided rendering, transmission color, and vertex sway.
2. Implement `Architectural_Glass.shadergraph` with Fresnel reflectance, roughness, and subtle refraction.
3. Implement `PlanarReflection.cs` and `Planar_Mirror.shadergraph` for real-time restroom mirror reflections.

### 6.2 Phase 2: In-Game Graphics Settings Menu
1. Apply the reusable player-facing UI contract and component system defined in Section 10.
2. Build the pause/settings flow on the existing Unity UI Canvas path; keep screen composition separate from settings state and application logic.
3. Expose only implemented Display, Graphics, Foliage, Post-Processing, Audio, and Controls options, and bind each control to its real setting behavior.

### 6.3 Phase 3: PBR Textures & Material Library
1. Populate `Assets/Textures/PBR/` with authentic normal maps, smoothness maps, and albedo maps.
2. Update `MaterialLibrary.cs` to bind all normal maps and mask maps to URP Lit materials.

### 6.4 Phase 4: Mesh Geometry & Prop Detailing
1. Refactor `VehicleModelBuilder.cs` to add beveled edges, suspension, rims, headlight lenses, and dashboards.
2. Refactor `CampusFoliageBuilder.cs` to replace canopy sphere clusters with hierarchical branch-and-leaf-card assemblies.
3. Refactor `ClassroomModelBuilder.cs` to assemble realistic ribbed polypropylene chairs and workstation cabling.

### 6.5 Phase 5: Lighting, Probes & Verification
1. Place local box-projected `ReflectionProbe` in:
   - Ground Lobby Atrium.
   - Ground Restrooms & Mirador Restrooms.
   - Floor 4 Auditorium.
   - Covered Walkway.
2. Configure URP Global Volume profile with calibrated SSAO, Bloom, and ACES Tonemapping.
3. Run `FicctScreenshotTool.CaptureAll()` and verify all renders via multimodal image inspection.

---

## 7. Verification & Acceptance Checklist

| ID | Verification Requirement | Pass Criteria |
|---|---|---|
| **V1** | In-Game Graphics Menu | Pressing `ESC` opens settings view; changing grass density or shadow resolution instantly updates rendering. |
| **V2** | Restroom Mirrors | Player/environment visibly reflects in the restroom mirror without visual distortion. |
| **V3** | Window Glass | Glass exhibits Fresnel reflection at oblique angles; objects behind glass are clearly visible with subtle tint. |
| **V4** | Foliage SSS & Silhouette | Tree canopies have irregular leaf card edges (no spherical silhouettes) and glow with warm green transmission when backlit by the sun. |
| **V5** | Vehicle Fidelity | Cars and motorcycles exhibit separate alloy rims, rubber tires, headlight glass buckets, and realistic curves. |
| **V6** | Performance & Stability | Stable 60+ FPS on target Linux/Windows hardware with zero null-reference exceptions or shader compiler warnings. |
| **V7** | AI-Owned Classroom Pilot | Every visible classroom defect is mapped to its owning source and acceptance check; corrections are made at that source, not through view-specific offsets. |
| **V8** | Classroom Placement Integrity | Classroom furniture and fixtures follow the approved layout; no unintended floating objects, intersections, or broken seams remain. Intentional overlaps are documented. |
| **V9** | Classroom Visual Verification | The fixed `render_12` view is compared with its recorded reference; lighting, materials, and geometry pass the Section 9 checklist. The full sanity suite and screenshot capture show no regressions. |

---

## 8. Unity IPC & MCP Automation Workflow

To allow any autonomous AI agent to rebuild, modify, and inspect the project programmatically without human intervention, the project integrates a robust IPC bridge between the shell and the running Unity Editor.

### 8.1 IPC Architecture
* **Unity Package:** `com.ivanmurzak.unity.mcp` (Model Context Protocol server for Unity).
* **Transport:** Local Kestrel HTTP Server on `http://127.0.0.1:8080/`.
* **Protocol:** JSON-RPC 2.0 with stateful session management (`Mcp-Session-Id` header).
* **Bridge Script:** Located at `<appDataDir>/brain/<conversation-id>/scratch/mcp_unity.py`.

```
[AI Agent / Terminal] 
       │  (CLI / Python)
       ▼
[scratch/mcp_unity.py]
       │  HTTP POST (JSON-RPC 2.0: initialize -> Mcp-Session-Id)
       │  HTTP POST (tools/call: script-execute { csharpCode: "..." })
       ▼
[Unity Editor Kestrel Server (Port 8080)]
       │
       ▼
[com.IvanMurzak.CodeExec.CodeRunner]
       │  Compiles C# snippet in-memory via Roslyn / Mono
       ▼
[Unity Main Thread Execution] 
       (FicctSceneGenerator / FicctScreenshotTool / AssetDatabase)
```

### 8.2 Execution & Domain Reload Lifecycle
When modifying C# source code in `Assets/Scripts/`:
1. **Source Edit:** The AI edits C# files on disk.
2. **Compilation Trigger:** Unity automatically detects file timestamp changes or reacts to `UnityEditor.AssetDatabase.Refresh()`.
3. **AppDomain Reload Handling:**
   - During domain reload, running HTTP connections are severed or held.
   - **Crucial Rule:** The AI must monitor `Logs/Editor.log` for compilation completion (`Assembly reload finished` / `Tundra build success`).
   - Never send rapid sequential script execution requests while Unity is actively recompiling assemblies. Allow the domain reload to stabilize before issuing the next MCP call.

---

## 9. Screenshot Fidelity & Multimodal Visual Verification Protocol

> **CRITICAL DIRECTIVE FOR FUTURE AGENTS:**  
> Generating a screenshot file and reading it is NOT enough. An agent that captures a render, glances at it superficially, and asserts "visual quality verified" without rigorous critique produces substandard results. **You must inspect with the critical eye of an Art Director and Senior Graphics Engineer.**

### 9.1 Camera Render Pipeline (`FicctScreenshotTool.cs`)
The project contains 28+ pre-calibrated camera angles directly mapping to real campus photographs:
* `render_01`: Facade 3/4 front-right view (corresponds to Photos 01, 58).
* `render_03`: Covered walkway canopy looking north (corresponds to Photos 53, 54, 64).
* `render_04`: West outdoor study plaza, terracotta tables & royal palms (corresponds to Photos 34, 66).
* `render_08`: Ground floor lobby atrium & main stairs (corresponds to Photos 02, 41).
* `render_12`: Classroom whiteboard and desk/chair layout (use as the Phase 0 baseline; record the exact approved photographic reference before implementation).
* `render_18` / `18b` / `18c` / `18d`: Restroom granite vanities, cubicle partitions, and toilets (corresponds to Photos 22, 23, 26).
* `render_23`: Royal palm crown close-up (corresponds to Photo 34).
* `render_24`: Planter soil, Sansevieria sword plants, and fern fronds.
* `render_25`: Covered walkway hedge borders and boundary shrubs (corresponds to Photo 54).
* `render_26`: Campus shade tree buttress, organic canopy, and lawn turf (corresponds to Photos 67, 71).
* `render_28`: Rear building corridor lawn strip and foundation hedges (corresponds to Photo 68).

Execution command via IPC:
```bash
python3 <scratch_dir>/mcp_unity.py "FicctModulo236.Editor.FicctScreenshotTool.CaptureAll();"
```

### 9.2 The 4-Step Visual Inspection Protocol
Whenever you implement or modify geometry, materials, shaders, or lighting:

```
[1. Focused Render] ──> [2. Image Inspection] ──> [3. Objective Critique] ──> [4. Verdict]
(affected camera)       (available vision tool)   (Red Flag Checklist)        (Pass or Re-map)
```

1. **Step 1: Capture Renders:** During a correction cycle, capture the affected calibrated camera(s). Run `FicctScreenshotTool.CaptureAll()` at pilot or milestone closure to check for regressions across the project.
2. **Step 2: Image Inspection:** Inspect the output PNGs from `Screenshots/ModelRenders/` with the image-inspection capability available to the agent. Record which camera and reference were compared.
3. **Step 3: Objective Red Flag Checklist (Zero Tolerance):**
   * **Geometry Red Flags:**
     - ❌ Are any trees or bushes represented as smooth primitive spheres or ellipsoids? **REJECT.** Real foliage consists of branching wooden skeletons with irregular clusters of leaf cards.
     - ❌ Do vehicles, furniture, or architectural fixtures have razor-sharp 90-degree polygonal edges with zero bevels or chamfers? **REJECT.**
     - ❌ Are there floating meshes, geometry clipping through floors, or disjointed seams? **REJECT.**
   * **Material & Lighting Red Flags:**
     - ❌ Do textures look like flat procedural noise, Minecraft-style blocks, or solid uniform color fills? **REJECT.** Real materials must have distinct normal map depth, micro-scratches, and realistic roughness.
     - ❌ Is backlit foliage dark and opaque like plastic? **REJECT.** Foliage must have translucent light transmission (SSS).
     - ❌ Are mirrors or shiny surfaces completely flat grey without reflections? **REJECT.** Mirrors must render active planar reflections.
     - ❌ Is the scene evenly flat-lit without deep ambient occlusion in corners, crevices, and under furniture? **REJECT.**
   * **Ground Truth Photographic Alignment:**
     - Compare the render side-by-side with the real reference photos (Photos 01–71 in documentation).
     - Does this look like an actual university campus or a low-poly prototype? If it looks like a prototype, **do NOT claim it is finished**.
4. **Step 4: Refactor Loop:**
   - If ANY Red Flag is present, identify the specific owning builder, configuration, or shader responsible before editing.
   - Correct the root-cause cluster and its regression check; do not add a camera-specific placement patch.
   - Re-render the affected camera and re-evaluate. If the same criterion still fails after one correction batch, stop and re-map the cause before another edit.
   - Run the full capture at milestone closure. Only declare the milestone complete when its acceptance criteria and regression checks pass.

---

## 10. Reusable In-Game UI Design System

This section is the canonical design and implementation contract for all player-facing menus. It prevents each new screen from inventing its own visual language, copy style, component behavior, and test assumptions.

### 10.1 Player Experience Contract

- The interface must read as a playable game's pause/settings UI, not an administrative dashboard or security terminal. Horror tone may inform restrained visual accents, but must not obscure function or legibility.
- An in-game pause menu preserves the paused game as visual context, with dimming or blur as needed. A full opaque screen is reserved for title screens or explicit transitions.
- Separate Pause, Settings, Player Help, and Developer Diagnostics. Developer diagnostics do not appear in player-facing menus.
- Show only implemented features and real state. Do not add fictional status, telemetry, performance claims, or error alerts for decoration.
- Describe settings in terms of player outcomes, not implementation details. For example, prefer “Graphics Profile: Performance / Visual Quality” over shader, texture-source, or rendering-pipeline terminology.
- A normal setting row contains a concise label, its current value/state, and the control. Explanations are optional contextual help shown on request; do not place explanatory paragraphs in the default view.
- Keep destructive actions such as quitting or leaving a session out of the settings list and require a separate confirmation.

### 10.2 Screen Responsibilities

| Screen | Responsibility | Excluded content |
|---|---|---|
| Pause | Resume play and navigate to settings or help. | Technical status, diagnostics, and long manuals. |
| Settings | Change supported player preferences and show their current values. | Non-interactive explanations or controls that do not change a real setting. |
| Player Help | Show concise controls and contextual instructions. | Engine, shader, or material implementation notes. |
| Developer Diagnostics | Expose development-only telemetry when explicitly enabled. | Any content presented as player settings or game feedback. |

### 10.3 Shared Visual Tokens

All screens use one central `FicctUITheme` definition for semantic color roles, typography, spacing, control dimensions, focus/selection/disabled states, motion, and safe-area scaling. Define token values from the approved visual reference before broad UI migration. Avoid per-screen inline colors, font sizes, spacing, or panel styles; update a shared token or component instead of patching individual screens.

### 10.4 Reusable Component Contracts

| Component | Contract |
|---|---|
| `TabNavigation` | Shows the current category and supports mouse, keyboard, and gamepad focus/navigation. |
| `SettingRow` | Presents one concise label, current value/state, and one real control. |
| `SegmentedSelector` | Selects exactly one value from a small, explicit set of choices. |
| `Slider` | Shows its current value and supported range; changing it updates the bound setting. |
| `Toggle` | Clearly displays and changes one binary setting. |
| `KeyBindingRow` | Shows an action and its actual binding; offers rebinding only if rebinding is implemented. |
| `ConfirmDialog` | Confirms destructive actions and keeps them separate from routine settings. |

Components receive a stable semantic setting/action identifier and state; tests and other systems must not depend on a particular Transform path or GameObject name. Components report user intent to the owning screen/controller rather than embedding persistence or unrelated settings logic.

### 10.5 UI Composition, State, and Test Boundaries

- Keep the pause/menu shell, individual screen composition, reusable controls, and settings state/application logic as separate responsibilities. `PlayerHUD` may coordinate the flow, but must not become the monolithic owner of every screen's layout, copy, and setting behavior.
- The current redesign uses the existing uGUI Canvas path. Build on existing project tooling; do not add a second UI framework or generic UI framework solely for this work.
- Use semantic identifiers such as `graphics.profile` or `audio.master_volume` as stable contracts. Do not make direct child names such as `Opt1_ActualBtn` or a specific hierarchy path the product contract.
- Functional tests verify outcomes: selected values, applied settings, persistence/revert behavior, and input navigation. They should remain valid if a screen's internal hierarchy changes.
- Visual acceptance is separate from functional tests: capture each screen at a recorded resolution/aspect ratio, compare it with the approved reference, inspect legibility and focus states, and obtain human visual acceptance. Passing seam tests alone is not visual approval.

### 10.6 AI-Owned UI Workflow

1. Before a UI change, identify its screen responsibility, existing setting behavior, reference image, and relevant acceptance criteria.
2. Implement or improve a shared token/component first when multiple screens need the same pattern; do not duplicate custom styling across tabs.
3. Connect each visible control to real state and behavior. Remove unsupported features and explanatory copy rather than presenting them as finished settings.
4. Run functional tests, capture the affected screen, and compare it with the recorded reference. Run the full UI screenshot set at milestone closure.
5. Map each visual defect to its owning token, component, screen, or state behavior. Correct that source; do not add screenshot-specific layout offsets. If the same criterion still fails after one correction batch, re-map the diagnosis before editing again.
6. The AI owns code changes, tests, and render verification within the approved project edit boundaries. The human supplies or approves the visual direction and makes the final visual acceptance decision.

The first application of this system is the pause/settings flow. Once accepted there, reuse the same tokens, components, and test contracts for other in-game interfaces.

