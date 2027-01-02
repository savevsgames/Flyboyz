"""Original inspection study. All coordinates in Unity units."""
from itertools import pairwise
import json
import math
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit,Box
from survey_shapes import block,write

NAME = "LiftStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path,extra=()):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in [*solids([r]),*extra]:
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


def polar(radius,deg,y):
    t = math.radians(deg)
    return (round(46+radius*math.cos(t),5),y,round(56+radius*math.sin(t),5))


EXIT = [(68,8,56),(78,9,66),(78,12,106)]
FALL = Box((30,0,36),(62,15,76))


def payload():
    r = dict(key="room.shiter.study_lift",origin=(46,35,56),parts=[],markers=[])
    block(r,"platform",(46,-1,56),(92,2,112),"deck")
    for i in range(24):
        block(r,f"edge.{i}",polar(40,i*15,.1),(2,.2,2),"amber",False)
        if i%3==0:
            block(r,f"orbit.{i}",polar(22,i*15,.08),(1,.16,1),"ice",False)
    feet = [(x,0,z) for x in (40,52) for z in (48,56,64)]
    for i,(x,_,z) in enumerate(feet):
        mark(r,"foot."+str(i),(x,0,z))
        block(r,"print."+str(i),(x,.12,z),(2,.24,4),"brass",False)
    for i,(x,z) in enumerate(((13,43),(66,26),(26,85))):
        block(r,f"wedge.{i}",(x,2.5,z),(6,5,6),"steel")
    for i,x in enumerate((7,26)):
        block(r,f"lift.{i}",(x,34,101),(2,68,2),"steel")
    # A stationary ski chair above and behind both insect teams. No tie to it.
    block(r,"ski.line",(46,62,105),(92,1,1),"steel")
    block(r,"ski.saddle",(16.5,65,103),(3,4,8),"steel")
    block(r,"ski.hanger",(61,53,105),(1,17,1),"steel")
    block(r,"ski.back",(61,42,105),(37,8,2),"deck")
    block(r,"ski.seat",(61,37,101),(37,2,10),"brass")
    for side in (-1,1):
        block(r,f"ski.rail.{side}",(61+side*18,41,100),(1,1,8),"steel")
    for i,(x,y) in enumerate(((42,16),(66,22))):
        # Reuse the carrier IDs for flasks. Each flies under its own short yoke.
        block(r,f"carrier.{i}",(x,y,95),(6,7,6),"ice")
        block(r,f"neck.{i}",(x,y+4.5,95),(3,2,3),"steel")
        block(r,f"stopper.{i}",(x,y+6,95),(4,1,4),"amber")
        block(r,f"line.{i}",(x,y+8,95),(13,.4,.4),"brass")
        mark(r,f"flask.{i}",(x,y,95),(1,0,0))
        for j,side in enumerate((-1,1)):
            block(r,f"sling.{i}.{j}",(x+side*2.5,y+3.9,95),(.4,7.8,.4),"brass")
            block(r,f"tow.{i}.{j}",(x+side*6,y+9,95),(.4,1.6,.4),"brass")
            mark(r,f"crew.{i}.{j}",(x+side*6,y+11,95),(1,0,0))
    mark(r,"second",(68,21,79),(0,0,1))
    block(r,"beam",(16.5,68,101),(31,2,3),"steel")
    mark(r,"approach",(46,8,6))
    mark(r,"lap",EXIT[0])
    mark(r,"exit",EXIT[-1])
    return dict(rooms=[r],arena=dict(centre=(46,0,56),feet=feet,footRadius=12,
                lane=[16,30],height=[4,16],lapRadius=22,softRadius=40,
                landing=dict(low=FALL.low,high=FALL.high),escape=EXIT))


class Lift(unittest.TestCase):
    def test_orbit(self):
        data = payload()
        r = data["rooms"][0]
        for x,_,z in data["arena"]["feet"]:
            self.assertLessEqual(math.hypot(x-46,z-56)+1,12)
        for b in solids([r]):
            if b.high[1]>3:
                dx,dz = [max(lo-c,0,c-hi) for lo,c,hi in zip(b.low[::2],(46,56),b.high[::2])]
                self.assertGreater(math.hypot(dx,dz),31)
        for radius in (16,22,30):
            for y in (4,16):
                clear(self,r,[polar(radius,a,y) for a in range(361)])
        self.assertLess(40*.1/16,math.pi/2)

    def test_teams(self):
        r = payload()["rooms"][0]
        marks = {m["key"]:m["centre"] for m in r["markers"]}
        ski = list(solids([dict(parts=[p for p in r["parts"] if p["key"].startswith("ski.")])]))
        for i in range(2):
            for j in range(2):
                p = marks[f"crew.{i}.{j}"]
                clear(self,r,[p,p])
                self.assertFalse(any(b.contains(p) for b in ski))
            x,y,z = marks[f"flask.{i}"]
            self.assertLess(y+12,36)
            self.assertLess(z+3,105)
        clear(self,r,[EXIT[1],marks["second"],EXIT[-1]])
        self.assertFalse(any(swept_hit(marks["second"],(66,22,91.9),s,(0,0,0))
                             for s in solids([r])))

    def test_fall(self):
        r = payload()["rooms"][0]
        self.assertFalse(any(FALL.intersects(b) for b in solids([r])))
        clear(self,r,EXIT,[FALL])
        clear(self,r,[(46,8,6),(46,8,34)])


    def test_bake(self):
        data = payload()
        self.assertEqual(json.loads(BAKE.with_name(NAME+".json").read_text()),
                         json.loads(json.dumps(data)))
        for r in data["rooms"]:
            for k in ("parts","markers"):
                self.assertEqual(len({p["key"] for p in r[k]}),len(r[k]))
            for m in r["markers"]:
                self.assertEqual(math.hypot(*m["forward"]),1)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(NAME,payload())
    else:
        unittest.main()
