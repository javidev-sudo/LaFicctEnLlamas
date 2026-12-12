import hashlib
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class CampusPbrAssetsTests(unittest.TestCase):
    def test_campus_pbr_replacements_have_verified_sources_and_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        replacements = {
            "CampusRoadSurface": ("Clean_Asphalt", "clean_asphalt", "new Vector2(1.90f, 1.90f)"),
            "CampusPavement": ("Concrete_Pavement_02", "concrete_pavement_02", "new Vector2(1.67f, 1.67f)"),
        }
        for material, (folder_name, asset_id, tiling) in replacements.items():
            mapping = f'{{ "{material}", new PbrDefinition {{ ResourcePath = "PBR/{folder_name}", Tiling = {tiling}'
            self.assertIn(mapping, switcher)
            asset = ROOT / "Assets/Resources/PBR" / folder_name
            for filename in ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"):
                self.assertTrue((asset / filename).is_file(), f"{folder_name}/{filename}")
            source = (asset / "SOURCE.md").read_text(encoding="utf-8")
            self.assertIn(f"https://polyhaven.com/a/{asset_id}", source)
            self.assertIn("CC0", source)

        self.assertIn('{ "AsphaltRoad", new PbrDefinition { ResourcePath = "PBR/Clean_Asphalt"', switcher)
        self.assertIn('{ "WhiteConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG"', switcher)
        self.assertTrue((ROOT / "Assets/Resources/PBR/Asphalt_Road").is_dir())
        self.assertTrue((ROOT / "Assets/Resources/PBR/Concrete_White").is_dir())

    def test_legacy_landscape_mappings_use_verified_sources(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        replacements = {
            "GrassGreen": ("Grass001_AmbientCG", "new Vector2(24f, 24f)", False),
            "FoliageGreen": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "FoliageDark": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "FoliageSunlit": ("LeafSet018_AmbientCG", "new Vector2(4f, 4f)", True),
            "PalmTrunk": ("Palm_Bark_PolyHaven", "new Vector2(1f, 8f)", False),
            "TreeTrunk": ("Bark_Brown_02_PolyHaven", "new Vector2(1f, 4f)", False),
            "DirtParking": ("Dirt_PolyHaven", "new Vector2(10f, 24f)", False),
            "PalmCrownshaft": ("LeafSet018_AmbientCG", "new Vector2(1f, 2f)", False),
            "PalmFrond": ("LeafSet018_AmbientCG", "new Vector2(2f, 8f)", True),
            "SoilBed": ("Dirt_PolyHaven", "new Vector2(4f, 4f)", False),
            "GardenBushVariegated": ("LeafSet018_AmbientCG", "new Vector2(3f, 3f)", True),
            "GardenBushFlowering": ("LeafSet018_AmbientCG", "new Vector2(3f, 3f)", True),
        }
        for material, (folder_name, tiling, alpha_clip) in replacements.items():
            mapping_start = f'{{ "{material}", new PbrDefinition {{ ResourcePath = "PBR/{folder_name}", Tiling = {tiling}'
            mapping_end = "AlphaClip = true" if alpha_clip else "}"
            mapping = next((line for line in switcher.splitlines() if mapping_start in line), "")
            self.assertTrue(mapping, f"Missing verified mapping for {material}")
            if alpha_clip:
                self.assertIn(mapping_end, mapping, f"Missing alpha clipping for {material}")
            else:
                self.assertNotIn("AlphaClip = true", mapping, f"Unexpected alpha clipping for {material}")

        self.assertNotIn('ResourcePath = "PBR/Foliage_Leaves"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Grass_Lawn"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Palm_Bark"', switcher)
        self.assertNotIn('ResourcePath = "PBR/Soil_Ground"', switcher)

        assets = {
            "Grass001_AmbientCG": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "LeafSet018_AmbientCG": ("albedo.png", "normal.jpg", "mask.png", "SOURCE.md"),
            "Palm_Bark_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "Bark_Brown_02_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
            "Dirt_PolyHaven": ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"),
        }
        for folder_name, filenames in assets.items():
            asset = ROOT / "Assets/Resources/PBR" / folder_name
            for filename in filenames:
                self.assertTrue((asset / filename).is_file(), f"{folder_name}/{filename}")
            source = (asset / "SOURCE.md").read_text(encoding="utf-8")
            self.assertIn("CC0", source)

        leaf_source = (ROOT / "Assets/Resources/PBR/LeafSet018_AmbientCG/SOURCE.md").read_text(encoding="utf-8")
        leaf_import = (ROOT / "Assets/Resources/PBR/LeafSet018_AmbientCG/albedo.png.meta").read_text(encoding="utf-8")
        self.assertIn("Opacity map in alpha", leaf_source)
        self.assertIn("alphaIsTransparency: 1", leaf_import)
        self.assertIn("mipMapsPreserveCoverage: 1", leaf_import)

    def test_initial_surface_mappings_use_provenanced_sources(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        replacements = {
            "WhiteConcrete": "Concrete014_AmbientCG",
            "WarmWall": "Concrete014_AmbientCG",
            "LightGreyConcrete": "Concrete014_AmbientCG",
            "RedBrickPlaza": "Brick_Plaza",
            "TileFloor": "Tiles001_AmbientCG",
            "BathroomTile": "Tiles001_AmbientCG",
            "AsphaltRoad": "Clean_Asphalt",
            "WoodBrown": "Wood_Dark",
            "DarkWoodDoor": "Wood_Dark",
            "CorrugatedRoof": "Metal_Roof",
            "CampusBlueRoof": "Metal_Roof",
        }
        for material, folder in replacements.items():
            mapping = next((line for line in switcher.splitlines() if f'{{ "{material}",' in line), "")
            self.assertIn(f'ResourcePath = "PBR/{folder}"', mapping, f"Unexpected PBR source for {material}")

        for unverified in ("Concrete_White", "Tiles_Corridor", "Asphalt_Road"):
            self.assertTrue((ROOT / "Assets/Resources/PBR" / unverified).is_dir(), f"Legacy folder removed: {unverified}")
            self.assertNotIn(f'ResourcePath = "PBR/{unverified}"', switcher)

        verified_legacy = {
            "Brick_Plaza": ("Red Brick Pavers", "red_brick_pavers"),
            "Wood_Dark": ("Dark Wood", "dark_wood"),
            "Metal_Roof": ("Corrugated Iron 02", "corrugated_iron_02"),
        }
        for folder, (asset_name, asset_id) in verified_legacy.items():
            source = (ROOT / "Assets/Resources/PBR" / folder / "SOURCE.md").read_text(encoding="utf-8")
            self.assertIn(f"Asset: {asset_name}", source)
            self.assertIn(f"{asset_id}", source)
            self.assertIn("CC0", source)

        assets = (
            "Concrete014_AmbientCG",
            "Tiles001_AmbientCG",
            "Clean_Asphalt",
        )
        for folder in assets:
            asset = ROOT / "Assets/Resources/PBR" / folder
            for filename in ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"):
                self.assertTrue((asset / filename).is_file(), f"Missing {folder}/{filename}")
            self.assertIn("CC0", (asset / "SOURCE.md").read_text(encoding="utf-8"))

        for folder in ("Concrete014_AmbientCG", "Tiles001_AmbientCG"):
            asset = ROOT / "Assets/Resources/PBR" / folder
            self.assertTrue((asset.with_suffix(".meta")).is_file(), f"Missing folder meta for {folder}")
            source = (asset / "SOURCE.md").read_text(encoding="utf-8")
            output_hashes = {}
            for line in source.splitlines():
                if line.startswith("- `"):
                    parts = line.split("`")
                    if len(parts) == 5:
                        output_hashes[parts[1]] = parts[3]
            self.assertEqual(set(output_hashes), {"albedo.jpg", "normal.jpg", "mask.png"})
            for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
                self.assertEqual(
                    output_hashes.get(filename),
                    hashlib.sha256((asset / filename).read_bytes()).hexdigest(),
                    f"Incorrect output hash for {folder}/{filename}",
                )
                self.assertTrue((asset / f"{filename}.meta").is_file(), f"Missing importer meta for {folder}/{filename}")

            albedo_import = (asset / "albedo.jpg.meta").read_text(encoding="utf-8")
            normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
            mask_import = (asset / "mask.png.meta").read_text(encoding="utf-8")
            self.assertIn("sRGBTexture: 1", albedo_import)
            self.assertIn("sRGBTexture: 0", normal_import)
            self.assertIn("textureType: 1", normal_import)
            self.assertIn("sRGBTexture: 0", mask_import)

    def test_cork_board_uses_provenanced_cork_without_changing_procedural_material(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "CorkBoard",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Cork001_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/Cork001_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.956766f, 1.063511f, 0.859731f)',
            mapping,
        )
        self.assertEqual(sum('{ "CorkBoard",' in line for line in switcher.splitlines()), 1)
        self.assertIn('GetOrCreate("CorkBoard", new Color(0.72f, 0.54f, 0.35f), 0.10f, 0.0f)', material_library)
        for unrelated in ("DarkMetal", "MetalGrate", "WhiteboardWriting", "RoyalBlue"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Cork 001", source)
        self.assertIn("https://ambientcg.com/view?id=Cork001", source)
        self.assertIn("CC0", source)
        self.assertIn("54e845caae513c86d244fefe794e27140317eb91642f88937afedfded2032c82", source)
        self.assertIn("AmbientOcclusion", source)
        self.assertIn("no metalness map", source)
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / filename).is_file(), f"Missing {filename}")
            expected_line = next((line for line in source.splitlines() if line.startswith(f"- `{filename}` — ")), "")
            self.assertTrue(expected_line, f"Missing recorded hash for {filename}")
            expected_hash = expected_line.split("`")[3]
            self.assertEqual(hashlib.sha256((asset / filename).read_bytes()).hexdigest(), expected_hash)

        albedo_import = (asset / "albedo.jpg.meta").read_text(encoding="utf-8")
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        mask_import = (asset / "mask.png.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 1", albedo_import)
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", mask_import)

    def test_building225_grey_uses_concrete_only_on_facade_corner(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "Building225Grey",' in line), "")
        source = (ROOT / "Assets/Resources/PBR/Concrete014_AmbientCG/SOURCE.md").read_text(encoding="utf-8")

        self.assertIn(
            'ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.612307f, 0.629534f, 0.689937f)',
            mapping,
        )
        self.assertEqual(sum('{ "Building225Grey",' in line for line in switcher.splitlines()), 1)
        self.assertIn('GetOrCreate("Building225Grey", new Color(0.25f, 0.27f, 0.30f), 0.20f, 0.02f)', material_library)
        self.assertFalse(any('{ "Sign_225",' in line for line in switcher.splitlines()))
        self.assertIn("https://ambientcg.com/view?id=Concrete014", source)
        self.assertIn("CC0", source)

    def test_old_building_wall_uses_provenanced_plaster_without_changing_procedural_material(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "OldBuildingWall",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Plaster001_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/Plaster001_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(1.008389f, 0.990165f, 0.944876f)',
            mapping,
        )
        self.assertEqual(sum('{ "OldBuildingWall",' in line for line in switcher.splitlines()), 1)
        self.assertIn('GetOrCreate("OldBuildingWall", new Color(0.85f, 0.82f, 0.77f), 0.10f, 0.0f)', material_library)
        for unrelated in ("DarkMetal",):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))
        self.assertIn('{ "WhiteConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG"', switcher)
        self.assertIn('{ "LightGreyConcrete", new PbrDefinition { ResourcePath = "PBR/Concrete014_AmbientCG"', switcher)

        self.assertIn("Asset: Plaster 001", source)
        self.assertIn("https://ambientcg.com/view?id=Plaster001", source)
        self.assertIn("CC0", source)
        self.assertIn("944b4831016e42ace4a89422e4e7190912ca2f7fed6f561354c48ec7bb54d3a4", source)
        self.assertIn("no AO or metalness map", source)
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / filename).is_file(), f"Missing {filename}")
            expected_line = next((line for line in source.splitlines() if line.startswith(f"- `{filename}` — ")), "")
            self.assertTrue(expected_line, f"Missing recorded hash for {filename}")
            expected_hash = expected_line.split("`")[3]
            self.assertEqual(hashlib.sha256((asset / filename).read_bytes()).hexdigest(), expected_hash)

        albedo_import = (asset / "albedo.jpg.meta").read_text(encoding="utf-8")
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        mask_import = (asset / "mask.png.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 1", albedo_import)
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", mask_import)

    def test_granite_speckled_uses_provenanced_granite_without_changing_procedural_material(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "GraniteSpeckled",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Granite002A_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/Granite002A_AmbientCG", Tiling = new Vector2(4f, 4f), Tint = new Color(0.530973f, 0.548114f, 0.584664f)',
            mapping,
        )
        self.assertEqual(sum('{ "GraniteSpeckled",' in line for line in switcher.splitlines()), 1)
        self.assertIn('Textures.GetGraniteTexture(), new Vector2(4f, 4f), 0.75f, 0.10f', material_library)
        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Granite 002 A", source)
        self.assertIn("https://ambientcg.com/view?id=Granite002A", source)
        self.assertIn("CC0", source)
        self.assertIn("551e8b2a0fac2b41eaa83e111d8f9d462c2e4d1271280746beb175fbc1981b9a", source)
        self.assertIn("no AO or metalness map", source)
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / filename).is_file(), f"Missing {filename}")
            expected_line = next((line for line in source.splitlines() if line.startswith(f"- `{filename}` — ")), "")
            self.assertTrue(expected_line, f"Missing recorded hash for {filename}")
            expected_hash = expected_line.split("`")[3]
            self.assertEqual(hashlib.sha256((asset / filename).read_bytes()).hexdigest(), expected_hash)

        albedo_import = (asset / "albedo.jpg.meta").read_text(encoding="utf-8")
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        mask_import = (asset / "mask.png.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 1", albedo_import)
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", mask_import)

    def test_portico_gray_uses_curated_concrete_without_changing_original_material(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "PorticoGray",' in line), "")

        self.assertIn(
            'ResourcePath = "PBR/Concrete014_AmbientCG", Tiling = new Vector2(2f, 2f), Tint = new Color(0.69f, 0.70f, 0.74f)',
            mapping,
        )
        self.assertIn('GetOrCreate("PorticoGray", new Color(0.28f, 0.30f, 0.32f)', material_library)
        self.assertIn("https://ambientcg.com/view?id=Concrete014", (ROOT / "Assets/Resources/PBR/Concrete014_AmbientCG/SOURCE.md").read_text(encoding="utf-8"))

    def test_chrome_metal_uses_provenanced_metal045a_without_broadening_metal_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "ChromeMetal",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Metal045A_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8")

        self.assertIn('ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one', mapping)
        self.assertIn('GetOrCreate("ChromeMetal", new Color(0.92f, 0.94f, 0.96f)', material_library)
        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Metal 045 A", source)
        self.assertIn("https://ambientcg.com/view?id=Metal045A", source)
        self.assertIn("CC0", source)
        self.assertIn("Metal045A_1K-JPG.zip", source)
        self.assertIn("fb24e1e935344917a72d63a6864fc32e8eb4a7cfccbce6eb89e36244a4ba7e0e", source)
        self.assertIn("no AO map", source)

        output_hashes = {}
        for line in source.splitlines():
            if line.startswith("- `"):
                parts = line.split("`")
                if len(parts) == 5:
                    output_hashes[parts[1]] = parts[3]
        self.assertEqual(set(output_hashes), {"albedo.jpg", "normal.jpg", "mask.png"})
        self.assertTrue((asset.with_suffix(".meta")).is_file())
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / f"{filename}.meta").is_file())
            self.assertEqual(output_hashes[filename], hashlib.sha256((asset / filename).read_bytes()).hexdigest())

        self.assertIn("sRGBTexture: 1", (asset / "albedo.jpg.meta").read_text(encoding="utf-8"))
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", (asset / "mask.png.meta").read_text(encoding="utf-8"))

    def test_study_table_terracotta_uses_provenanced_concrete_without_changing_procedural_material(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "StudyTableTerracotta",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/BrushedConcrete03_PolyHaven"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/BrushedConcrete03_PolyHaven", Tiling = Vector2.one, Tint = new Color(1.815645f, 1.230222f, 1.099053f)',
            mapping,
        )
        self.assertEqual(sum('{ "StudyTableTerracotta",' in line for line in switcher.splitlines()), 1)
        self.assertIn('GetOrCreate("StudyTableTerracotta", new Color(0.76f, 0.45f, 0.33f), 0.12f, 0.0f)', material_library)
        for unrelated in ("CreamElevatorDoor", "ElevatorInterior"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Brushed Concrete 03", source)
        self.assertIn("https://polyhaven.com/a/brushed_concrete_03", source)
        self.assertIn("CC0", source)
        self.assertIn("2 m", source)
        self.assertIn("R=Metalness (ARM B), G=AO (ARM R), B=0, A=1−roughness (ARM G)", source)
        output_hashes = {}
        for line in source.splitlines():
            if line.startswith("- `"):
                parts = line.split("`")
                if len(parts) == 5:
                    output_hashes[parts[1]] = parts[3]
        self.assertEqual(set(output_hashes), {"albedo.jpg", "normal.jpg", "mask.png"})
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / filename).is_file(), f"Missing {filename}")
            self.assertTrue((asset / f"{filename}.meta").is_file(), f"Missing importer for {filename}")
            self.assertEqual(output_hashes[filename], hashlib.sha256((asset / filename).read_bytes()).hexdigest())

        self.assertTrue(asset.with_suffix(".meta").is_file())
        self.assertIn("sRGBTexture: 1", (asset / "albedo.jpg.meta").read_text(encoding="utf-8"))
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", (asset / "mask.png.meta").read_text(encoding="utf-8"))

    def test_entrance_steel_frame_uses_scoped_dark_metal_pbr(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        facility = (ROOT / "Assets/Scripts/Architecture/Builders/FacilityInteriorBuilder.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "EntranceDoorSteelFrame",' in line), "")
        source = (ROOT / "Assets/Resources/PBR/Metal041A_AmbientCG/SOURCE.md").read_text(encoding="utf-8")

        self.assertIn(
            'ResourcePath = "PBR/Metal041A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.224f, 0.233f, 0.259f)',
            mapping,
        )
        self.assertIn(
            'GetOrCreate("EntranceDoorSteelFrame", new Color(0.16f, 0.17f, 0.19f), 0.48f, 0.68f)',
            material_library,
        )
        self.assertIn("https://ambientcg.com/view?id=Metal041A", source)
        self.assertIn("CC0", source)

        frame_start = facility.index("// 2. Entrance Glass Doors and Steel Frame")
        frame_end = facility.index("// Glass Panels", frame_start)
        frame = facility[frame_start:frame_end]
        self.assertEqual(frame.count("_mats.EntranceDoorSteelFrame"), 3)
        for component in ("Marco_Izq", "Marco_Der", "Marco_Dintel"):
            self.assertIn(f'MeshHelper.CreateBox("{component}"', frame)
        self.assertNotIn("_mats.DarkMetal", frame)
        self.assertIn("_mats.DarkMetal", facility[:frame_start] + facility[frame_end:])

        for unrelated in ("DarkMetal", "AluminumMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

    def test_balcony_railing_uses_scoped_silver_pbr_without_remapping_global_aluminum(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        exterior = (ROOT / "Assets/Scripts/Architecture/Builders/ExteriorBuilder.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "BalconyRailingAluminum",' in line), "")
        source = (ROOT / "Assets/Resources/PBR/Metal045A_AmbientCG/SOURCE.md").read_text(encoding="utf-8")

        self.assertIn(
            'ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one, Tint = new Color(1.044f, 1.113f, 1.215f)',
            mapping,
        )
        self.assertIn(
            'GetOrCreate("BalconyRailingAluminum", new Color(0.82f, 0.84f, 0.86f), 0.65f, 0.35f)',
            material_library,
        )
        self.assertIn("https://ambientcg.com/view?id=Metal045A", source)
        self.assertIn("CC0", source)

        method_start = exterior.index("private void BuildBalconyRailing(")
        method_end = exterior.find("\n        private ", method_start + 1)
        method = exterior[method_start:method_end]
        self.assertEqual(method.count("_mats.BalconyRailingAluminum"), 2)
        self.assertIn("_mats.WoodBrown", method)
        self.assertNotIn("_mats.AluminumMetal", method)
        self.assertIn("_mats.AluminumMetal", exterior[:method_start] + exterior[method_end:])

        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

    def test_bronze_plaque_uses_provenanced_metal008_without_broadening_metal_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "BronzePlaque",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Metal008_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/Metal008_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.634f, 0.668f, 0.313f)',
            mapping,
        )
        self.assertIn('GetOrCreateTextured("BronzePlaque",', material_library)
        self.assertIn('Textures.GetBronzePlaqueTexture(), Vector2.one, 0.45f, 0.40f', material_library)
        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Metal 008", source)
        self.assertIn("https://ambientcg.com/view?id=Metal008", source)
        self.assertIn("CC0", source)
        self.assertIn("Metal008_1K-JPG.zip", source)
        self.assertIn("d8f6b8492944cfdcb9044016b7a73f2a7e7d8c36009778585bd2f88570ca0ba2", source)
        self.assertIn("NormalGL", source)
        self.assertIn("no AO map", source)
        self.assertIn("Official API dimensions: 0 × 0 × 0", source)

        output_hashes = {}
        for line in source.splitlines():
            if line.startswith("- `"):
                parts = line.split("`")
                if len(parts) == 5:
                    output_hashes[parts[1]] = parts[3]
        self.assertEqual(set(output_hashes), {"albedo.jpg", "normal.jpg", "mask.png"})
        self.assertTrue(asset.with_suffix(".meta").is_file())
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / f"{filename}.meta").is_file())
            self.assertEqual(output_hashes[filename], hashlib.sha256((asset / filename).read_bytes()).hexdigest())

        self.assertIn("sRGBTexture: 1", (asset / "albedo.jpg.meta").read_text(encoding="utf-8"))
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", (asset / "mask.png.meta").read_text(encoding="utf-8"))

    def test_water_fountain_steel_reuses_metal045a_without_broadening_metal_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "WaterFountainSteel",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Metal045A_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8")

        self.assertIn(
            'ResourcePath = "PBR/Metal045A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.993f, 1.060f, 1.159f)',
            mapping,
        )
        self.assertIn('GetOrCreate("WaterFountainSteel", new Color(0.78f, 0.80f, 0.82f)', material_library)
        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Metal 045 A", source)
        self.assertIn("https://ambientcg.com/view?id=Metal045A", source)
        self.assertIn("CC0", source)
        self.assertIn("no AO map", source)

    def test_wrought_iron_uses_provenanced_metal041a_without_broadening_metal_mappings(self):
        switcher = (ROOT / "Assets/Scripts/Architecture/Materials/TextureThemeSwitcher.cs").read_text(encoding="utf-8")
        material_library = (ROOT / "Assets/Scripts/Architecture/Materials/MaterialLibrary.cs").read_text(encoding="utf-8")
        mapping = next((line for line in switcher.splitlines() if '{ "WroughtIron",' in line), "")
        asset = ROOT / "Assets/Resources/PBR/Metal041A_AmbientCG"
        source = (asset / "SOURCE.md").read_text(encoding="utf-8") if (asset / "SOURCE.md").is_file() else ""

        self.assertIn(
            'ResourcePath = "PBR/Metal041A_AmbientCG", Tiling = Vector2.one, Tint = new Color(0.168f, 0.178f, 0.191f)',
            mapping,
        )
        self.assertIn('GetOrCreate("WroughtIron", new Color(0.12f, 0.13f, 0.14f)', material_library)
        for unrelated in ("AluminumMetal", "DarkMetal", "MetalGrate"):
            self.assertFalse(any(f'{{ "{unrelated}",' in line for line in switcher.splitlines()))

        self.assertIn("Asset: Metal 041 A", source)
        self.assertIn("https://ambientcg.com/view?id=Metal041A", source)
        self.assertIn("CC0", source)
        self.assertIn("Metal041A_1K-JPG.zip", source)
        self.assertIn("81a973d9ef9b0627fb9240438c1d6f26b916683de23ae5a00cb6e990b9fdc895", source)
        self.assertIn("1−roughness", source)
        self.assertIn("AO map", source)

        output_hashes = {}
        for line in source.splitlines():
            if line.startswith("- `"):
                parts = line.split("`")
                if len(parts) == 5:
                    output_hashes[parts[1]] = parts[3]
        self.assertEqual(set(output_hashes), {"albedo.jpg", "normal.jpg", "mask.png"})
        self.assertTrue((asset.with_suffix(".meta")).is_file())
        for filename in ("albedo.jpg", "normal.jpg", "mask.png"):
            self.assertTrue((asset / f"{filename}.meta").is_file())
            self.assertEqual(output_hashes[filename], hashlib.sha256((asset / filename).read_bytes()).hexdigest())

        self.assertIn("sRGBTexture: 1", (asset / "albedo.jpg.meta").read_text(encoding="utf-8"))
        normal_import = (asset / "normal.jpg.meta").read_text(encoding="utf-8")
        self.assertIn("sRGBTexture: 0", normal_import)
        self.assertIn("textureType: 1", normal_import)
        self.assertIn("sRGBTexture: 0", (asset / "mask.png.meta").read_text(encoding="utf-8"))
