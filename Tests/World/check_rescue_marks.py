import json
import math
import unittest
from itertools import combinations, pairwise
from pathlib import Path
from damage_survey import RESCUE_SOCKETS, RESTORE, SQUAD, stable_record
from headquarters import BODIES, LINKS, HOLD, L, Box, swept_hit

BAKE = Path(__file__).resolve().parents[2]/"Unity/Assets/Flyboyz/Editor/Generation/RescueRooms.json"


def approach():
    x,y,z = RESTORE["rescue"]["actor.kid"]
    stop = LINKS["slot"].points[0]
    return ((x,y,z),(x,y,stop[2]),stop,LINKS["slot"].points[-1])


class RescueMarks(unittest.TestCase):
    def test_restore_and_departure(self):
        marks = stable_record("rescue")["anchors"]
        self.assertEqual(set(marks),set(SQUAD))
        self.assertEqual(tuple(marks[k] for k in SQUAD[1:]),HOLD)
        self.assertEqual(min(math.dist(a,b) for a,b in combinations(marks.values(),2)),2)
        r,below,above = BODIES["adult"]
        for x,y,z in HOLD:
            actor = Box((x-r,y-below,z-r),(x+r,y+above,z+r))
            for a,b in pairwise(approach()):
                self.assertFalse(swept_hit(a,b,actor,BODIES["kid"]))
        self.assertIn((27,-108,-46),HOLD)
        self.assertNotEqual(marks["actor.kid"],(28,-108,-46))

    @unittest.skipUnless(BAKE.is_file(),"requires the rescue pair bake from #63")
    def test_exact_lab_sockets_and_solids(self):
        rooms = json.loads(BAKE.read_text(encoding="utf8"))["rooms"]
        lab = next(r for r in rooms if r["key"] == L)
        markers = {m["key"]:m for m in lab["markers"]}
        for actor,name in RESCUE_SOCKETS.items():
            self.assertEqual(tuple(markers[name]["centre"]),RESTORE["rescue"][actor])
            self.assertEqual(markers[name]["forward"],[1,0,0])
        for part in lab["parts"]:
            if not part["solid"]:
                continue
            dims = list(zip(part["centre"],part["size"]))
            box = Box(tuple(c-d/2 for c,d in dims),tuple(c+d/2 for c,d in dims))
            for a,b in pairwise(approach()):
                self.assertFalse(swept_hit(a,b,box,BODIES["kid"]),part["key"])
            for p in HOLD:
                self.assertFalse(swept_hit(p,p,box,BODIES["adult"]),part["key"])


if __name__ == "__main__":
    unittest.main()
