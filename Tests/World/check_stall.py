"""Original inspection study. All coordinates in Unity units."""
from itertools import pairwise
import json
import math
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit
from survey_shapes import block,write

NAME = "StallStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in solids([r]):
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


CHASE = [(27,8,1),(27,8,15),(12,13,23),(12,14,32),(27,6,43),(27,6,54),(27,6,61)]
SCOUT = [(37,14,22),(47,15,39),(47,6,57)]
OUT = [(27,6,54),(45,6,54),(49,11,72)]


def build():
    r = dict(key="room.shiter.study_stall",origin=(27,16,38),parts=[],markers=[])
    block(r,"counter",(27,-1,38),(54,2,76),"brass")
    for i,(x,z,h) in enumerate(((9,9,10),(28,27,17),(40,32,12),(7,43,15),(8,65,12))):
        block(r,f"berry.{i}",(x,h/2,z),(12,h,12),"red")
        block(r,f"leaf.{i}",(x,h+.5,z),(7,1,5),"deck")
    for i,x in enumerate((43,52)):
        block(r,f"track.{i}",(x,.05,63),(1,.1,26),"deck",False)
    # Inverted basket, south and east openings only.
    block(r,"lid",(27,18,57),(26,2,26),"steel")
    block(r,"west",(15,8.5,57),(2,17,26),"brass")
    block(r,"north",(27,8.5,69),(22,17,2),"brass")
    for i,(u,w) in enumerate(((19,6),(35,6))):
        block(r,f"south.{i}",(u,8.5,45),(w,17,2),"brass")
    for i,(v,w) in enumerate(((46.5,5),(64.5,11))):
        block(r,f"east.{i}",(39,8.5,v),(2,17,w),"brass")
    block(r,"lip.south",(27,14.5,45),(10,5,2),"amber")
    block(r,"lip.east",(39,14.5,54),(2,5,10),"ice")
    for i in range(5):
        block(r,f"weave.{i}",(17+i*5,19.25,57),(1,.5,25),"brass")
    for k,path in (("chase",CHASE),("flank",SCOUT),("leave",OUT)):
        for i,p in enumerate(path):
            mark(r,k+"."+str(i),p)
    mark(r,"question",(27,6,54))
    mark(r,"captive",CHASE[-1],(0,0,-1))
    mark(r,"second",(39,6,54),(1,0,0))
    mark(r,"scout",SCOUT[-1],(-1,0,0))
    return r


class Stall(unittest.TestCase):
    def test_paths(self):
        r = build()
        for route in (CHASE,SCOUT,OUT):
            clear(self,r,route)
        clear(self,r,[SCOUT[-1],(39,6,54),OUT[0]])
        for y in (2,10):
            for x in (23,31):
                clear(self,r,[(x,y,42),(x,y,48)])
                clear(self,r,[(36,y,x+27),(42,y,x+27)])

    def test_basket(self):
        r = build()
        for x,z in ((27,74),(10,54),(44,63),(20,40)):
            self.assertTrue(any(swept_hit(OUT[0],(x,6,z),s,(0,0,0)) for s in solids([r])))


    def test_bake(self):
        r = build()
        self.assertEqual(json.loads(BAKE.with_name(NAME+".json").read_text()),
                         json.loads(json.dumps(dict(rooms=[r]))))
        for k in ("parts","markers"):
            self.assertEqual(len({p["key"] for p in r[k]}),len(r[k]))
        for m in r["markers"]:
            self.assertEqual(math.hypot(*m["forward"]),1)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(NAME,dict(rooms=[build()]))
    else:
        unittest.main()
