import json
import unittest
from itertools import pairwise
from bake_branches import BAKE,BRANCHES,build,payload
from bake_rooms import build as hub
from check_room_bake import solids
from headquarters import A,B,C,T,H,LINKS,ROOMS,BODIES,Box,swept_hit,room


class BranchTests(unittest.TestCase):
    def test_bake(self):
        data = json.loads(BAKE.read_text())
        self.assertEqual(data,json.loads(json.dumps(payload())))
        self.assertEqual([r["key"] for r in data["rooms"]],[B,C,T])
        for r in data["rooms"]:
            ids = [p["key"] for p in r["parts"]+r["markers"]]
            self.assertEqual(len(ids),len(set(ids)))
            self.assertIn(BRANCHES[r["key"]],ids)
        self.assertEqual(sum(k["key"].startswith("station.") for k in data["rooms"][1]["parts"]),8)

    def test_round_trips_with_neighbours(self):
        for bounds in (ROOMS, {**ROOMS,B:room(-47,49,36,24,-85,-69),
                               C:room(52,20,34,26,-98,-79),T:room(6,53,54,32,-89,-67)}):
            branches = [build(k,bounds) for k in BRANCHES]
            boxes = list(solids(branches+[hub(A,bounds),hub(H,bounds)]))
            for branch,stop in zip(branches,("meet","brief","spar")):
                link = LINKS[BRANCHES[branch["key"]]]
                target = next(m["centre"] for m in branch["markers"] if m["key"]==stop)
                points = (*link.points,target)
                for body in BODIES.values():
                    for a,b in pairwise(points+points[-2::-1]):
                        self.assertFalse(any(swept_hit(a,b,c,body) for c in boxes),(a,b))
                for a,b in pairwise(link.points):
                    mid = tuple((x+y)/2 for x,y in zip(a,b))
                    if bounds[A].contains(mid) or bounds[branch["key"]].contains(mid):
                        continue
                    for sign in (-1,1):
                        q = (mid[0],mid[1]+sign*(link.height/2+1),mid[2])
                        self.assertTrue(any(swept_hit(mid,q,c,(0,0,0)) for c in boxes),mid)

    def test_clear_sparring_space_and_closed_escape(self):
        gym = build(T)
        x,y,z = gym["origin"]
        clear = Box((x-8,y-6,z-8),(x+8,y+6,z+8))
        self.assertFalse(any(b.intersects(clear) for b in solids([gym])))
        for name in ("screen","bunks"):
            self.assertTrue(any(swept_hit(a,b,wall,BODIES["kid"]) for a,b in pairwise(LINKS[name].points)
                                for wall in solids([gym,build(B)])))


if __name__ == "__main__":
    unittest.main()
