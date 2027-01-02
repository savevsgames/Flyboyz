"""Static observations only. Astra owns the cone, hearing, memory and alert rules."""
from itertools import pairwise,product
import json
import math
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit
from survey_shapes import write

# Eye, visible point, protected run, blocker and approach/exit.
PLANS = {
    "study_bench": ((76,8,64),(84,7,55),[(89,6,66),(106,6,66),(117,6,66)],
                    "clip.heel",(89,6,56),(117,6,76)),
    "proposal_home": ((-4,15,44),(6,10,43),[(-23,7,24),(-23,7,44),(-23,7,64)],
                      "book.spine",(-23,7,12),(-23,7,76)),
    "proposal_club": ((12,14,56),(22,18,49),[(-15,8,36),(0,8,36),(15,8,36)],
                      "hoarding",(-25,12,36),(25,20,48))
}


def payload():
    rows = []
    for k,(eye,visible,run,block,a,b) in PLANS.items():
        focus = visible
        f = [(x-y)/math.dist(focus,eye) for x,y in zip(focus,eye)]
        rows.append(dict(room="room.shiter."+k,eye=eye,forward=f,visible=visible,
                         cover=block,approach=a,covered=run,exit=b))
    return dict(guards=rows)


def read_rooms():
    for name in ("JanuarySites","Frontiers"):
        path = BAKE.with_name(name+".json")
        if path.is_file():
            for room in json.loads(path.read_text())["rooms"]:
                yield room


class Cover(unittest.TestCase):
    def test_schema(self):
        self.assertEqual(json.loads(BAKE.with_name("CoverSurvey.json").read_text()),json.loads(json.dumps(payload())))
        for g in payload()["guards"]:
            self.assertAlmostEqual(math.hypot(*g["forward"]),1)
            self.assertGreater(sum(v*(x-y) for v,x,y in zip(g["forward"],g["visible"],g["eye"])),0)

    def test_detection(self):
        for g in payload()["guards"]:
            for delta in product((-.54,.54),(-.762,.9),(-.54,.54)):
                ray = [v+d-e for v,d,e in zip(g["visible"],delta,g["eye"])]
                distance = math.hypot(*ray)
                self.assertGreater(distance,0)
                self.assertLessEqual(distance,14,g["room"])
                self.assertGreaterEqual(sum(a*b for a,b in zip(ray,g["forward"])),distance*.5)

    def test_sightlines(self):
        rooms = {r["key"]:r for r in read_rooms()}
        for g in payload()["guards"]:
            with self.subTest(room=g["room"]):
                if g["room"] not in rooms:
                    self.skipTest("Requires #102 and the updated #106 studies")
                room = rooms[g["room"]]
                boxes = list(solids([room]))
                shield = next(solids([dict(parts=[p for p in room["parts"] if p["key"]==g["cover"]])]))
                eye = g["eye"]
                self.assertFalse(any(swept_hit(eye,g["visible"],s,(0,0,0)) for s in boxes))
                for delta in product((-.54,.54),(-.762,.9),(-.54,.54)):
                    point = [v+d for v,d in zip(g["visible"],delta)]
                    self.assertFalse(any(swept_hit(eye,point,s,(0,0,0)) for s in boxes),point)
                self.assertFalse(any(swept_hit(eye,eye,s,BODIES["adult"]) for s in boxes))
                route = [g["approach"],*g["covered"],g["exit"]]
                for a,b in pairwise(route):
                    for body in BODIES.values():
                        self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
                for a,b in pairwise(g["covered"]):
                    n = math.ceil(math.dist(a,b)*2)
                    for i in range(n+1):
                        p = [x+(y-x)*i/n for x,y in zip(a,b)]
                        for offset in product((-.54,.54),(-.762,.9),(-.54,.54)):
                            corner = tuple(x+y for x,y in zip(p,offset))
                            self.assertTrue(swept_hit(eye,corner,shield,(0,0,0)),corner)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("CoverSurvey",payload())
    else:
        unittest.main()
