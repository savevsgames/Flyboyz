import json
import unittest
from itertools import pairwise
from bake_rescue import OUTPUT, payload, build
from check_room_bake import solids
from headquarters import BODIES, CROSSING, E, L, LINKS, ROOMS, PODS, HOLD, FORK, REUNION, room, swept_hit


class RescueShells(unittest.TestCase):
    def setUp(self):
        self.rooms = json.loads(OUTPUT.read_text())["rooms"]

    def test_bake_and_sockets(self):
        self.assertEqual(self.rooms,json.loads(json.dumps(payload()))["rooms"])
        self.assertEqual([r["key"] for r in self.rooms],[E,L])
        for r in self.rooms:
            names = [p["key"] for p in r["parts"]+r["markers"]]
            self.assertEqual(len(names),len(set(names)))
        markers = {m["key"]:tuple(m["centre"]) for m in self.rooms[1]["markers"]}
        self.assertEqual({k:markers[k] for k in PODS},PODS)
        self.assertEqual(markers["far_fork"],FORK)
        self.assertEqual(markers["reunion"],REUNION)
        self.assertEqual(tuple(markers[f"hold.{i}"] for i in range(1,5)),HOLD)

    def test_from_every_pod_to_engineering(self):
        resized = {**ROOMS,L:room(4,-53,44,28,-120,-101),E:room(56,-20,40,36,-106,-86)}
        for layout in (self.rooms,[build(key,resized) for key in (E,L)]):
            boxes = list(solids(layout))
            for body in BODIES.values():
                for pos in PODS.values():
                    route = (pos,(pos[0],pos[1],pos[2]+4),*LINKS["staging"].points,
                             FORK,REUNION,(46,-108,-44),(49,-100,-44),
                             LINKS["service"].points[-1],LINKS["battery"].points[-1])
                    for a,b in pairwise(route):
                        self.assertFalse(any(swept_hit(a,b,box,body) for box in boxes),(a,b,body))
                for p in HOLD:
                    self.assertFalse(any(swept_hit(p,p,box,body) for box in boxes))

    def test_crack_and_open_leaf(self):
        closed = list(solids(self.rooms))
        released = list(solids([{"parts":[p for r in self.rooms for p in r["parts"]
                                 if not p["key"].startswith("leaf.")]}]))
        self.assertEqual(len(closed)-len(released),4)
        for axis,size in enumerate((.6,2.1,1.65)):
            self.assertAlmostEqual(CROSSING.high[axis]-CROSSING.low[axis],size)
        for body in BODIES.values():
            for z,blocked in ((-44,False),(-44.6,True),(-43.4,True),(-47,True)):
                a,b = (29,-108,z),(39,-108,z)
                self.assertEqual(any(swept_hit(a,b,c,body) for c in closed),blocked)
                self.assertFalse(any(swept_hit(a,b,c,body) for c in released))

    def test_service_is_enclosed(self):
        parts = list(solids(self.rooms))
        for x,y,z in [(28,-108,-44),(39,-108,-44),(48,-108,-44),(48,-100,-44)]:
            for dx,dy,dz in [(0,0,48),(0,0,-20),(0,18,0),(0,-18,0)]:
                end = (x+dx,y+dy,z+dz)
                self.assertTrue(any(swept_hit((x,y,z),end,c,(0,0,0)) for c in parts),(x,y,z,end))


if __name__ == "__main__":
    unittest.main()
