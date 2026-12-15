"""Check the standalone VPM repository without contacting GitHub."""
import json
import unittest
from unittest.mock import patch

import build_listing as listing


class ListingTests(unittest.TestCase):
    def test_icon_pack_last(self):
        source = json.loads((listing.ROOT / ".github/vpm/source.json").read_text("utf-8"))
        tool = json.loads((listing.ROOT / "package.json").read_text("utf-8"))
        icons = "com.vrclearn.vrcicons"
        self.assertEqual(tool["vpmDependencies"], {icons: ">=1.0.0"})
        self.assertEqual(source["githubRepos"], [source["repository"], "VRCLearn/VRCIcons"])
        releases = {tool["name"]: tool, icons: {"name": icons, "version": "1.0.0"}}
        with patch.object(listing, "release_assets", return_value=[{}]), patch.object(
            listing, "package_manifest", side_effect=lambda asset, name: releases[name]
        ):
            index = listing.make_listing(source)
        self.assertEqual(list(index["packages"]), [tool["name"], icons])

    def test_missing_icon_release(self):
        source = json.loads((listing.ROOT / ".github/vpm/source.json").read_text("utf-8"))
        with patch.object(listing, "release_assets", side_effect=[[{}], []]), patch.object(
            listing, "package_manifest", return_value={"version": "1.0.0"}
        ):
            with self.assertRaisesRegex(ValueError, "No stable.*com.vrclearn.vrcicons"):
                listing.make_listing(source)


if __name__ == "__main__":
    unittest.main()
