import json
import unittest
from bake_rooms import BAKE
from training import BAKE as TRAINING
from headquarters import A, LINKS, ROOMS, Box, swept_hit
from check_room_bake import solids


class DistanceCues(unittest.TestCase):
    def test_marks_clear_all_ports_and_read_from_approach(self):
        rooms = json.loads(BAKE.read_text())["rooms"]
        arena = next(r for r in rooms if r["key"] == A)
        eyes = {"crest":LINKS["arrival"].points[-1], "wing":LINKS["arrival"].points[-1],
                "gauge":LINKS["watch"].points[0], "sump":(0,-96,0)}
        marks = [p for p in arena["parts"] if p["key"].startswith("landmark.")]
        self.assertEqual(len(marks),18)
        for p in marks:
            self.assertFalse(p["solid"])
            eye = eyes[p["key"].split(".")[1]]
            self.assertFalse(any(swept_hit(eye,p["centre"],b,(0,0,0)) for b in solids(rooms)),p["key"])
            extent = list(zip(p["centre"],p["size"]))
            mark = Box(tuple(x-s/2 for x,s in extent),tuple(x+s/2 for x,s in extent))
            self.assertTrue(ROOMS[A].contains(mark.low) and ROOMS[A].contains(mark.high))
            for link in LINKS.values():
                if A in (link.source,link.destination):
                    self.assertFalse(any(c.intersects(mark) for c in link.cells()),p["key"])

    def test_far_grid_width_only(self):
        parts = json.loads(TRAINING.read_text())["parts"]
        lines = [p for p in parts if p["key"].startswith("grid.cross.")]
        self.assertEqual([p["size"][2] for p in lines],[.06]*4+[.10]*3)
        self.assertTrue(all(not p["solid"] for p in lines))
        self.assertEqual([p["centre"][2] for p in lines],list(range(306,334,4)))


if __name__ == "__main__":
    unittest.main()
