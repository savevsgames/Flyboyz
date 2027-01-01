"""Run with python Tools/test_names.py."""
import unittest

from check_names import ROOT, read, validate


class NameTests(unittest.TestCase):
    def setUp(self):
        self.registry = read(ROOT / "docs/Names.json")

    def test_current_names(self):
        validate(self.registry)

    def test_player_role_is_not_an_actor(self):
        self.registry["actor"].append("actor.player")
        with self.assertRaisesRegex(ValueError, "actor.player"):
            validate(self.registry)

    def test_unknown_group(self):
        self.registry["rooms"] = ["rooms.test"]
        with self.assertRaisesRegex(ValueError, "unregistered.*rooms"):
            validate(self.registry)


if __name__ == "__main__":
    unittest.main()
