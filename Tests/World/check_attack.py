"""Opening attack placements for the #116 assembly. No simulation or timing."""
import json
import math
from itertools import product
import sys
import unittest
from check_panels import read
from check_room_bake import solids
from headquarters import A,L,Box,BODIES,swept_hit
from survey_shapes import write


def volume(room,key,centre,size):
    return dict(room=room,key=key,centre=centre,size=size)


def payload():
    rooms = {r["key"]:r for r in read("JoinedOpeningRooms")["rooms"]}
    lights = [dict(room=k,key=p["key"],centre=p["centre"]) for k in (L,A)
              for p in rooms[k]["parts"] if p["key"].startswith("lamp") or p["key"]=="anchor.shiter.pod_05.cap"]
    cracks = [volume(L,"seam",(17,-101.04,-62),(8,.08,.4)),
              volume(L,"split",(19,-101.04,-64.5),(.4,.08,5)),
              volume(L,"wall",(19,-105.5,-66.94),(.4,9,.1)),
              volume(L,"break",(17.5,-110,-66.94),(3.4,.4,.1)),
              volume(A,"seam",(8,-52.04,6),(8,.08,.4)),
              volume(A,"split",(10,-52.04,4),(.4,.08,4))]
    water = [volume(L,"jet",(19,-115,-66.5),(1,10,1)),
             volume(A,"curtain",(8,-88,6),(6,72,3))]
    falls = [dict(room=L,key="tile",start=(21,-101.3,-59),end=(21,-119.7,-59),size=(3,.6,2)),
             dict(room=A,key="roof",start=(8,-52.5,6),end=(8,-125.5,6),size=(8,1,4))]
    eye = (11,-113,-49)
    target = (14,-115,-59)
    forward = [(b-a)/math.dist(eye,target) for a,b in zip(eye,target)]
    return dict(cracks=cracks,water=water,lights=lights,falls=falls,
                view=dict(centre=eye,target=target,forward=forward))


def bounds(p,size):
    return Box(tuple(a-d/2 for a,d in zip(p,size)),tuple(a+d/2 for a,d in zip(p,size)))


class Attack(unittest.TestCase):
    def test_bake_and_hosts(self):
        d = read("AttackSurvey")
        self.assertEqual(d,json.loads(json.dumps(payload())))
        self.assertEqual({(x["room"],x["key"]) for x in d["lights"]},
                         {(L,"lamp"),(L,"anchor.shiter.pod_05.cap"),(A,"lamp.0"),(A,"lamp.1")})
        for jet in d["water"]:
            wet = bounds(jet["centre"],jet["size"])
            remaining = [bounds(c["centre"],c["size"]) for c in d["cracks"] if c["room"]==jet["room"]]
            reached = [wet]
            while remaining:
                hit = next((c for c in remaining if any(c.intersects(r) for r in reached)),None)
                self.assertIsNotNone(hit,"dry split disconnected from first water")
                reached.append(hit)
                remaining.remove(hit)
        self.assertAlmostEqual(math.hypot(*d["view"]["forward"]),1)

    def test_frame(self):
        d = read("AttackSurvey")
        lab = next(r for r in read("JoinedOpeningRooms")["rooms"] if r["key"]==L)
        view = d["view"]
        eye,f = view["centre"],view["forward"]
        side = math.hypot(f[0],f[2])
        right = (f[2]/side,0,-f[0]/side)
        up = (f[1]*right[2],side,-f[1]*right[0])
        def project(point):
            delta = [v-c for v,c in zip(point,eye)]
            depth = sum(x*y for x,y in zip(delta,f))
            self.assertGreater(depth,0)
            half = depth*math.tan(math.radians(65/2))
            for axis,aspect in ((right,16/9),(up,1)):
                self.assertLessEqual(abs(sum(x*y for x,y in zip(delta,axis))/(half*aspect)),.9,point)
        for marker in lab["markers"]:
            if marker["key"].split(".")[-1] in ("ceremony","seal","kid_wait","pod_05"):
                project(marker["centre"])
        crack = next(c for c in d["cracks"] if c["key"]=="break")
        light = next(c for c in d["lights"] if c["key"].endswith("05.cap"))
        cap = next(p for p in lab["parts"] if p["key"]==light["key"])
        for obj in (crack,cap):
            b = bounds(obj["centre"],obj["size"])
            for corner in product(*zip(b.low,b.high)):
                project(corner)
            face = (*obj["centre"][:2],b.high[2]+.01)
            self.assertFalse(any(swept_hit(eye,face,s,(0,0,0)) for s in solids([lab])))

    def test_safe_volume(self):
        data = payload()
        rooms = {r["key"]:r for r in read("JoinedOpeningRooms")["rooms"]}
        lab = rooms[L]
        sites = {m["key"].split(".")[-1]:m["centre"] for m in lab["markers"]}
        eye = data["view"]["centre"]
        hazards = [bounds(w["centre"],w["size"]) for w in data["water"]]
        for fall in data["falls"]:
            a,b = [bounds(fall[k],fall["size"]) for k in ("start","end")]
            sweep = Box(tuple(map(min,a.low,b.low)),tuple(map(max,a.high,b.high)))
            self.assertFalse(any(sweep.intersects(s) for s in solids([rooms[fall["room"]]])))
            hazards.append(sweep)
        for k,p in sites.items():
            if k.startswith("pod_") or k in ("ceremony","seal","kid_wait"):
                self.assertFalse(any(swept_hit(p,p,h,BODIES["adult"]) for h in hazards))
                self.assertFalse(swept_hit(p,p,bounds(eye,(1,1,1)),BODIES["adult"]))
        for k in ("ceremony","seal","kid_wait"):
            self.assertFalse(any(swept_hit(sites[k],sites["pod_05"],h,BODIES["adult"]) for h in hazards))
        for p in (sites["ceremony"],sites["seal"],sites["kid_wait"],sites["pod_05"],(19,-111,-66.45)):
            self.assertFalse(any(swept_hit(eye,p,s,(.15,.15,.15)) for s in solids([lab])),p)
        self.assertFalse(any(swept_hit(eye,eye,s,(.5,.5,.5)) for s in hazards+list(solids([lab]))))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("AttackSurvey",payload())
    else:
        unittest.main()
