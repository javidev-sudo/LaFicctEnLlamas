import hashlib
import re
import unittest
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/Art/External/Quaternius/UltimateHouseInterior/Source"
ARCHIVE = SOURCE / "ultimate_house_interior_pack_-_june_2020.zip"
PREVIEW = SOURCE / "Reference/Preview.jpg"
MANIFEST = SOURCE / "SOURCE.md"
IMPORT_CANDIDATES = SOURCE / "ImportCandidates/FBX"

ARCHIVE_SHA256 = "e59e14f0c2f57c6e5d3a057a77deeb7416c4fe3a6bdc5f27c8431f8a0bd7bbbb"
MODEL_SHA256 = {
    "Bathroom_Sink.fbx": "5c845efc13e012e19c45406440058172fb41c54940ca30c0f528764342de52e6",
    "Bathroom_Toilet.fbx": "2bcd3d5e4543b904becbbadca78c50c134e0f4a87f85a6182e8e64519f60aac5",
    "Bathroom_Toilet2.fbx": "7fd341620f15e66b31f0234f09154a4ce4bcfbef9854638b8e9ee602f13b2739",
    "Bathroom_Mirror1.fbx": "eb97bf073be126f337ebf13835107ac9b9a31aeba037a60c45d63e42272a18a7",
    "Bathroom_Mirror2.fbx": "74c0fb0223b23179d500b1a0806f2af44d1c04439fc5d58a9fa5377546cda0f8",
    "Bathroom_ToiletPaper.fbx": "84038ff2a0743816ba28a831c8ea03a1f77d1af67cf8b6206a119f076b44655b",
    "Bookshelf.fbx": "6125bb56f3cb545d82498af9bc3f72d7b98a53b0360b327b99275ea0ce8c0bca",
    "Chair_1.fbx": "1e9ac9b362e04c1bd31a973d6511ee2e94d4690743c95b326354804b9ed60616",
    "Chair_2.fbx": "dea497bca60d1b83ec6588a4d01db8e930bd060b2b56ab0539ede699d5497d8b",
    "Chair_3.fbx": "e9fadad7fb5a7eb873f615106856cd3aea700c4e0071da2a411bb5f5f88f76de",
    "Chair_4.fbx": "2be9c8fe38176886b46603b86eb623d888491df09b9238734e4954b8cad3fda2",
    "Couch_L.fbx": "4c61b06271e064063f692f2f239fcffdfae929b4587df654b1f1b25163aa7d0b",
    "Couch_Large1.fbx": "2b4117197f598b659c579dd8886cd7056ffd88ee4ce066661bbb4dafaba8ba29",
    "Couch_Large2.fbx": "e96c77438e710c61675a6a9b91d4db9d2028e92f62538f11988dcbbb56e6e343",
    "Couch_Large3.fbx": "97ebb6738907fcf25823fb6cea5c12e1d26e46dab8138e3e2adb4441c9b9f753",
    "Couch_Medium1.fbx": "97234d176b72176d4d0dd9fd16b405f0d625b30d0910e096f91147dc65e926b5",
    "Couch_Medium2.fbx": "275af02517963c1599ce78dee896bdea5cae25eb7f422d3d9913292b4d0a7c1b",
    "Couch_Small1.fbx": "5723b4ddd8d7d6801501eff40bb1989abf1c896b19f0a75a0c519acfefce8237",
    "Couch_Small2.fbx": "e88ade5fdd6869899112bbbc4347d0e4968a1002a22f45eeeef1db7f636c045a",
    "Houseplant_1.fbx": "20029d8f49768d4276968a9b610c49da4d7fb5c7c4e4a8cbeab8a148ae5e1182",
    "Houseplant_2.fbx": "a3f7e609ffd06fa8e251525fde14b6ec42cb71b58c865e0955e59301b89055cb",
    "Houseplant_3.fbx": "3944056bbad95a80e914c1304d638cb04bc3b2b3fad66b20ef7f4c56782b3c0f",
    "Houseplant_4.fbx": "90b4799fb67084c3a20226b295c441fce935c425b8f9c94194643862f38460b4",
    "Houseplant_5.fbx": "e973c11cab4ce23df262abd5b3a3a0cfb7cb9241abaf8abcd4bd0d180f55cda0",
    "Houseplant_6.fbx": "8ae6238920b53bd04df4cfa39f58c9e1bd8ac712020db335fec4d616aafa7f75",
    "Houseplant_7.fbx": "7211512ae209dcca280c0f87a867b6e07870e23c7d3f8eb855cafbfeaf488583",
    "Houseplant_8.fbx": "bdff50a3ba001a52585886b8d1f9d23d13d4e5e3005eb5a92f53eca678bd79f0",
    "Table_RoundLarge.fbx": "b6c452cdd0c9b5eef1585a241fd3391c16ba3a38b28442f9178ad5a2f122878c",
    "Table_RoundSmall.fbx": "851f51638b4282983d8e7aa611d911baecd2e7eae02b910bf851422d6acf2060",
    "Table_RoundSmall2.fbx": "191a27a1577c9b468b6f75ed8852fae1d926c366d6f40f9ffdd19a370e989946",
}


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for chunk in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


class QuaterniusFixtureSourceTests(unittest.TestCase):
    def test_source_archive_and_fixture_candidates_match_provenance_hashes(self):
        self.assertTrue(ARCHIVE.is_file())
        self.assertEqual(sha256(ARCHIVE), ARCHIVE_SHA256)
        self.assertTrue(PREVIEW.is_file())
        self.assertEqual(
            sha256(PREVIEW),
            "5327505a592381bdd50eb79eebebeb36c8186c079ea37a7ed910796f06cef42a",
        )

        manifest = MANIFEST.read_text(encoding="utf-8")
        self.assertIn("CC0", manifest)
        self.assertIn("https://quaternius.com/packs/ultimatehomeinterior.html", manifest)
        self.assertIn("https://opengameart.org/content/lowpoly-house-interior-pack", manifest)
        for filename, expected_hash in MODEL_SHA256.items():
            if filename.startswith(("Chair_", "Table_Round", "Couch_")):
                self.assertIn(filename, manifest)
                self.assertIn(expected_hash, manifest)

        with ZipFile(ARCHIVE) as archive:
            files = [name for name in archive.namelist() if not name.endswith("/")]
            self.assertEqual(len(files), 493)
            self.assertEqual(sum(name.lower().endswith(".fbx") for name in files), 123)
            for filename, expected_hash in MODEL_SHA256.items():
                source_members = [name for name in files if name.endswith("/FBX/" + filename)]
                self.assertEqual(len(source_members), 1, filename)
                candidate = IMPORT_CANDIDATES / filename
                self.assertTrue(candidate.is_file(), filename)
                self.assertEqual(sha256(candidate), expected_hash, filename)

        self.assertEqual(
            {path.name for path in IMPORT_CANDIDATES.glob("*.fbx")},
            set(MODEL_SHA256),
        )

    def test_unity_metadata_guids_are_present_and_unique(self):
        assets = [ARCHIVE, PREVIEW, MANIFEST]
        assets.extend(IMPORT_CANDIDATES / filename for filename in MODEL_SHA256)
        assets.extend(
            [
                SOURCE.parent,
                SOURCE,
                SOURCE / "ImportCandidates",
                IMPORT_CANDIDATES,
                SOURCE / "Reference",
            ]
        )
        guid_pattern = re.compile(r"^guid: ([0-9a-f]{32})$", re.MULTILINE)
        expected_guids = {}
        for asset in assets:
            meta_path = Path(str(asset) + ".meta")
            self.assertTrue(meta_path.is_file(), f"Missing Unity metadata: {meta_path}")
            match = guid_pattern.search(meta_path.read_text(encoding="utf-8"))
            self.assertIsNotNone(match, f"Missing Unity GUID: {meta_path}")
            expected_guids[match.group(1)] = meta_path
        self.assertEqual(len(expected_guids), len(assets), "Candidate files must have unique GUIDs.")

        all_guids = {}
        for meta_path in (ROOT / "Assets").rglob("*.meta"):
            match = guid_pattern.search(meta_path.read_text(encoding="utf-8", errors="replace"))
            if not match:
                continue
            guid = match.group(1)
            self.assertNotIn(guid, all_guids, f"Duplicate GUID in {meta_path} and {all_guids.get(guid)}")
            all_guids[guid] = meta_path


if __name__ == "__main__":
    unittest.main()
