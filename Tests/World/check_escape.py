import json
import unittest
from itertools import pairwise, product
from bake_escape import OUTPUT,ORDER,WAKE,build,payload
from bake_rescue import build as rescue
from check_room_bake import solids
from damage_survey import PIECES,WAIT
from headquarters import A,B,C,E,H,L,T,HOOK,LINKS,ROOMS,PODS,POOL,BODIES,room,swept_hit


def path(name):
    return LINKS[name].points


def escape(high,exit_name):
    feed = ((50,-91,-29),(50,-91,-20)) if high else ((54,-101,-29),(54,-101,-20))
    return (*path("leaf"),*path("service"),*feed,*reversed(path("battery")),
            *path("watch"),(54,-88,20),*reversed(path("watch")),
            (-15,-71,5),*HOOK,*path("practice"),(15,-76,58),(-6,-77,58),
            *path("screen"),(-47,-76,49),*path("bunks"),*path("fan"),*path(exit_name))


class EscapeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rooms = json.loads(OUTPUT.read_text(encoding="utf8"))["rooms"]
        cls.boxes = list(solids(cls.rooms))

    def clear(self,points,body,boxes):
        for a,b in pairwise(points):
            hit = next((s for s in boxes if swept_hit(a,b,s,body)),None)
            self.assertIsNone(hit,(a,b,hit))

    def test_bake(self):
        self.assertEqual(self.rooms,json.loads(json.dumps(payload()))["rooms"])
        self.assertEqual([r["key"] for r in self.rooms],list(ORDER))
        for r in self.rooms:
            ids = [p["key"] for p in r["parts"]] + ["socket."+m["key"] for m in r["markers"]]
            self.assertEqual(len(ids),len(set(ids)))
            self.assertFalse(any(k.startswith("leaf.") for k in ids))
            for p in r["parts"]:
                self.assertGreater(min(p["size"]),0)
                if p["key"]=="pool.ring":
                    self.assertFalse(p["solid"])
                    self.assertAlmostEqual(p["centre"][1]+p["size"][1]/2,POOL["ring"])

    def test_wake_and_extract(self):
        pod = PODS["anchor.shiter.pod_05"]
        self.assertEqual(WAKE,(pod[0],pod[1],pod[2]+5))
        for lab in (rescue(L),self.rooms[0]):
            boxes = list(solids([lab]))
            self.clear((WAKE,pod),(.2,.2,.2),boxes)
            for i,p in enumerate(PODS.values()):
                body = BODIES["kid" if i==4 else "adult"]
                self.assertGreater(p[1]-body[1],POOL["ring"])
                self.clear((p,(p[0],p[1],p[2]+7),(15,-110,-46),*path("staging")),body,boxes)

    def test_both_lanes_and_both_exits(self):
        for body in BODIES.values():
            for high in (False,True):
                for name in ("grass","reserve"):
                    points = escape(high,name)
                    self.clear(points,body,self.boxes)
                    self.assertGreater(min(p[1] for p in points)-body[1],POOL["ring"])
            self.clear(path("quarters"),body,self.boxes)
            for group in WAIT.values():
                for p in group.values():
                    self.clear((p,p),body,self.boxes)

    def test_damage_and_closed_returns(self):
        for piece in PIECES.values():
            self.assertIn(piece.end,self.boxes)
        for name in ("intake","arrival","lab"):
            self.assertTrue(any(swept_hit(a,b,s,BODIES["kid"])
                                for a,b in pairwise(path(name)) for s in self.boxes),name)
        self.assertTrue(any(swept_hit((54,-96,-29),(54,-96,-20),s,BODIES["kid"])
                            for s in self.boxes))

    def test_enclosure_samples(self):
        # Probe past the entire assembly. Only the two upward grate rays may escape.
        mouths = [path(n)[-1] for n in ("grass","reserve")]
        for name in ("service","battery","watch","practice","quarters","screen",
                     "bunks","fan","grass","reserve"):
            for a,b in pairwise(path(name)):
                for t in (.1,.5,.9):
                    p = tuple(x+(y-x)*t for x,y in zip(a,b))
                    for axis,sign in product(range(3),(-1,1)):
                        q = list(p)
                        q[axis] += sign*300
                        if axis==1 and sign>0 and any(abs(p[0]-x)<4 and abs(p[2]-z)<4
                                                    for x,_,z in mouths):
                            continue
                        self.assertTrue(any(swept_hit(p,q,s,(0,0,0)) for s in self.boxes),
                                        (name,p,axis,sign))
        for x,y,z in mouths:
            self.clear(((x,y-5,z),(x,y+6,z)),BODIES["adult"],self.boxes)

    def test_resize(self):
        bounds = dict(ROOMS)
        bounds.update({A:room(0,0,54,40,-126,-52),T:room(6,53,54,32,-89,-67),
                       C:room(52,20,34,26,-98,-79),B:room(-47,49,36,24,-85,-69)})
        boxes = list(solids([build(k,bounds) for k in ORDER]))
        self.clear(escape(True,"reserve"),BODIES["adult"],boxes)


if __name__=="__main__":
    unittest.main()
