"""Conservative route survey for #80. Analytic constant-rate turns, no Unity."""
from itertools import pairwise
import math
import unittest
from bake_rescue import build as rescue
from check_opening import ORDER,build,joined_links
from check_room_bake import solids
from headquarters import BODIES,ROOMS,LINKS,L,E,swept_hit
from training import Training

PROFILES = {"cruise":(20,400,320),"boost":(40,400,320),"swift":(52,480,208)}


def distances(speed,turn,brake):
    # Delta-v for a perpendicular target velocity. Old axis decays linearly.
    return speed**2/(2*brake),speed**2/(math.sqrt(2)*turn)


def bend(a,b,c,lead):
    u = [(y-x)/math.dist(a,b) for x,y in zip(a,b)]
    v = [(y-x)/math.dist(b,c) for x,y in zip(b,c)]
    for j in range(17):
        t = j/16
        yield tuple(x+lead*(-i*(1-t)**2+k*t*t) for x,i,k in zip(b,u,v))


def camera(a,b,boxes):
    # Centre probe behind pilot at b. Sweep a 0.2 U half-extent toward a.
    d = [(x-y)/math.dist(a,b) for x,y in zip(a,b)]
    low,high = 0,7
    for _ in range(9):
        mid = (low+high)/2
        p = tuple(x+mid*v for x,v in zip(b,d))
        if any(swept_hit(b,p,s,(.2,.2,.2)) for s in boxes):
            high = mid
        else:
            low = mid
    return round(low,1)


def samples():
    intact = list(solids([build(k) for k in ORDER]))
    pair = list(solids([rescue(L),rescue(E)]))
    try:
        from bake_escape import payload
    except ModuleNotFoundError as e:
        if e.name!="bake_escape":
            raise
        ring = None
    else:
        ring = list(solids(payload()["rooms"]))
    for k,link in joined_links(ROOMS,LINKS).items():
        boxes = intact if "intact" in link.phases else pair if "rescue" in link.phases else ring
        if k=="leaf":
            boxes = list(solids([dict(parts=[p for p in r["parts"] if not p["key"].startswith("leaf.")])
                                 for r in (rescue(L),rescue(E))]))
        yield k,link.points,boxes
    trial = Training()
    for k,p in trial.portals.items():
        yield "trial."+k,(p.approach,p.centre,p.departure),list(solids([trial.baked()]))


class PaceTests(unittest.TestCase):
    def test_stops(self):
        self.assertEqual([distances(*p)[0] for p in PROFILES.values()],[.625,2.5,6.5])
        self.assertLess(distances(*PROFILES["boost"])[1]+.90,4)
        self.assertGreater(distances(*PROFILES["boost"])[1]+.90,2)

    def test_bends(self):
        for k,points,boxes in samples():
            if boxes is None or k.startswith("trial."):
                continue
            for a,b,c in zip(points,points[1:],points[2:]):
                if sum((x-y)*(z-y) for x,y,z in zip(a,b,c)):
                    continue
                for name in ("cruise","boost"):
                    lead = distances(*PROFILES[name])[1]
                    if min(math.dist(a,b),math.dist(b,c))<lead:
                        self.assertIn(k,("staging","screen"))
                        continue
                    for start,end in pairwise(bend(a,b,c,lead)):
                        self.assertFalse(any(swept_hit(start,end,s,BODIES["adult_160"]) for s in boxes),
                                         (k,name,b))

    def test_late_intake(self):
        boxes = list(solids([build(ORDER[0])]))
        for a,b in list(pairwise(LINKS["intake"].points))[1:-1]:
            stop = distances(*PROFILES["boost"])[0]
            p = tuple(v+stop*(v-u)/math.dist(a,b) for u,v in zip(a,b))
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(b,p,s,body) for s in boxes))

    def test_probe(self):
        for k,points,boxes in samples():
            legs = list(pairwise(points))
            run = min(math.dist(a,b) for a,b in legs)
            view = None
            if boxes:
                view = min(camera(p,q,boxes) for a,b in legs for p,q in
                           ((a,b),(tuple(2*x-y for x,y in zip(a,b)),a)))
            print(k,run,view)
            if boxes and not k.startswith("trial."):
                self.assertGreater(view,1,k)


if __name__=="__main__":
    unittest.main()
