import unittest
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class CampusAssetCatalogContractTests(unittest.TestCase):
    def test_catalog_requires_unique_approved_asset_provenance_and_placement_metadata(self):
        catalog_path = ROOT / "Assets/Scripts/Architecture/CampusAssetCatalog.cs"
        if not catalog_path.is_file():
            self.fail("CampusAssetCatalog has not been implemented.")

        catalog = catalog_path.read_text(encoding="utf-8")
        self.assertIn('[CreateAssetMenu(menuName = "FICCT/Campus/Campus Asset Catalog")]', catalog)
        self.assertIn("class CampusAssetCatalog : ScriptableObject", catalog)
        self.assertIn("CampusAssetDefinition ResolveApproved(string assetId)", catalog)
        self.assertIn("void ValidateCatalog()", catalog)
        self.assertIn("ValidateForApproval()", catalog)
        self.assertIn("HashSet<string>", catalog)
        self.assertIn("CampusAssetStatus.Approved", catalog)

        for required_field in (
            "AssetId", "Prefab", "Category", "StyleId", "SourceUrl", "Author", "LicenseId",
            "LicenseUrl", "SourceVersion", "SourceFormat", "SourceSha256", "AttributionRequired",
            "AttributionText", "NominalDimensionsMeters", "SourceForwardAxis", "LocalBounds",
            "WrapperOffset", "Anchor", "AnchorOffset", "AllowedPlacementModes", "AllowedYawDegrees",
            "AllowedScaleRange", "ZoneIds", "MaterialProfileId", "LodPolicy", "ColliderPolicy",
            "GameplayAdapterTypeName", "Status",
        ):
            self.assertIn(required_field, catalog, f"Missing catalog field: {required_field}")

        for fail_closed_rule in (
            "source hash", "source url", "license", "unknown campus asset id", "not approved",
        ):
            self.assertIn(fail_closed_rule, catalog.lower(), f"Missing fail-closed rule: {fail_closed_rule}")

        self.assertTrue((ROOT / "Assets/Scripts/Architecture/VehicleVisualCatalog.cs").is_file())

    def test_script_metadata_has_a_unique_unity_guid(self):
        meta_path = ROOT / "Assets/Scripts/Architecture/CampusAssetCatalog.cs.meta"
        self.assertTrue(meta_path.is_file(), "CampusAssetCatalog.cs is missing its Unity metadata file.")

        meta = meta_path.read_text(encoding="utf-8")
        match = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.MULTILINE)
        self.assertIsNotNone(match, "Unity metadata must contain one 32-character lowercase GUID.")
        catalog_guid = match.group(1)

        for other_meta in (ROOT / "Assets").rglob("*.meta"):
            if other_meta == meta_path:
                continue
            other = other_meta.read_text(encoding="utf-8", errors="replace")
            other_match = re.search(r"^guid: ([0-9a-f]{32})$", other, re.MULTILINE)
            if other_match:
                self.assertNotEqual(catalog_guid, other_match.group(1), f"Duplicate Unity GUID in {other_meta}")


if __name__ == "__main__":
    unittest.main()
