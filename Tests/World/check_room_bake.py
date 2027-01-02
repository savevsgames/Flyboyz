import json
import unittest
from itertools import pairwise

from bake_rooms import BAKE, build, payload
from headquarters import A, H, LINKS, ROOMS, HOOK, BODIES, Box, room, swept_hit


def solids(rooms):
    for record in rooms:
        for part in record["parts"]:
            if part["solid"]:
                dims = list(zip(part["centre"],part["size"]))
                yield Box(tuple(c-d/2 for c,d in dims),tuple(c+d/2 for c,d in dims))


class RoomBake(unittest.TestCase):
    def setUp(self):
        self.rooms = json.loads(BAKE.read_text(encoding="utf8"))["rooms"]

    def test_exact_geometry_and_sockets(self):
        self.assertEqual(self.rooms,json.loads(json.dumps(payload()))["rooms"])
        self.assertEqual([r["key"] for r in self.rooms],[H,A])
        for r in self.rooms:
            ids = [p["key"] for p in r["parts"]]
            self.assertEqual(len(set(ids)),len(ids))
            expected = {k for k,v in LINKS.items() if r["key"] in (v.source,v.destination)}
            self.assertEqual({m["key"] for m in r["markers"]},expected|{"light.0","light.1"})
            for marker in r["markers"]:
                if marker["key"] in expected:
                    link = LINKS[marker["key"]]
                    self.assertTrue(any(b.contains(marker["centre"]) for b in link.cells()))
            self.assertTrue(all(min(p["size"])>0 for p in r["parts"]))

    def test_full_approach_with_elbow(self):
        route = (LINKS["intake"].points[-1],(-54,-66,10),*LINKS["arrival"].points,
                 *HOOK,LINKS["practice"].points[0])
        bounds = dict(ROOMS)
        bounds[A] = room(0,0,54,40,-126,-52)
        bounds[H] = room(-59,9,40,32,-77,-53)
        for layout in (self.rooms,[build(k,bounds) for k in (H,A)]):
            boxes = list(solids(layout))
            for body in BODIES.values():
                for a,b in pairwise(route):
                    self.assertFalse(any(swept_hit(a,b,c,body) for c in boxes),(a,b))
                for x,z in ((-37,8),(-32,6),(-28,3)):
                    for dy,dz in ((0,16),(0,-16),(8,0),(-8,0)):
                        self.assertTrue(any(swept_hit((x,-66,z),(x,-66+dy,z+dz),c,body)
                                            for c in boxes),(x,z,dy,dz))


if __name__ == "__main__":
    unittest.main()
