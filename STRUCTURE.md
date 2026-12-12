# Project Structure — Módulo 236 FICCT

This document defines the official directory layout of the repository and where new code, assets, and documentation belong.

## Root Directory

- `Assets/` — All Unity project assets (code, scenes, prefabs, materials, shaders).
- `Packages/` — Unity Package Manager manifest and lockfile.
- `ProjectSettings/` — Unity project configuration (URP, Input System, Physics, etc.).
- `tools/` — External helper scripts and Python validation tests (`tools/tests/`).
- `Builds/` — Compiled Linux player output (gitignored).
- `Logs/` — Unity editor/compiler logs (gitignored).
- `Screenshots/` — Reference photos (`Reference/`), UI captures (`UI/`), and model renders (`ModelRenders/`) (gitignored).
- `docs/` — Internal design plans and handoff notes (gitignored).
- `README.md` — Project overview, controls, and build/run instructions.
- `CONTRIBUTING.md` — Issue tracking, branching, and Unity/PR guidelines.
- `STRUCTURE.md` — This architecture & folder map.
- `play.sh` — Launcher script for the compiled Linux build.

## `Assets/` Layout

- `Assets/Scripts/Architecture/` — Procedural campus & building generation:
  - `Builders/` — Modular builders (`ExteriorBuilder`, `CampusSiteBuilder`, `CampusEnvironmentBuilder`, `CampusFoliageBuilder`, `VehicleModelBuilder`, etc.).
  - `Materials/` — Procedural `MaterialLibrary`, `TextureGenerator`, and theme switcher.
  - `Environment/` — Runtime environment scripts (e.g., `WaterZone`).
  - `Core/` — Shared specs, anchors, and layout data.
- `Assets/Scripts/Interaction/` — Runtime gameplay:
  - `Player/` — First/third-person controller, view, and locomotion.
  - `Vehicles/` — `DriveableVehicle`, chase camera, audio, and visuals.
  - `UI/` — `PlayerHUD`, `VehicleHUD`, `CanvasHUDBuilder`, and theme constants.
  - `Input/` — `UnifiedInputProvider` (New Input System).
- `Assets/Scripts/Editor/` — Editor-only tools (`FicctSceneGenerator`, `FicctArchitecturalSeamTests`, `FicctSanityTest`, `FicctUrpPipelineSetup`).
- `Assets/Art/External/` — Third-party open-source packs (Quaternius, Kenney, Duhgless, ARST_SchoolAssets), each with `Processed/` prefabs and `Source/` references.
- `Assets/Generated/` — Procedurally generated materials, meshes, and textures.
- `Assets/Resources/` — Runtime-loaded assets (`CampusAssets/`, `PBR/`, `VehicleVisuals/`).
- `Assets/Scenes/` — Main Unity scene (`Modulo236_FICCT.unity`).
- `Assets/Settings/URP/` — Universal Render Pipeline assets.
- `Assets/Shaders/` — Custom shaders (`UrpCampusWater.shader`, etc.).

## Where to Place New Work

- **New building/campus geometry** → `Assets/Scripts/Architecture/Builders/`
- **New gameplay/UI/vehicle script** → `Assets/Scripts/Interaction/<Area>/`
- **New Editor menu or test** → `Assets/Scripts/Editor/`
- **New third-party pack** → `Assets/Art/External/<Author>/<Pack>/` (keep large `.zip` archives out of Git)
