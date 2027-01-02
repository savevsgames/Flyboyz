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

NAME = "WardStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path,extra=()):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in [*solids([r]),*extra]:
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


PATH = [(26,9,-4),(26,9,12),(26,7,23),(26,3,30)]
BED = (26,5,44)


def payload():
    r = dict(key="room.shiter.study_ward",origin=(26,13,31),parts=[],markers=[])
    block(r,"floor",(26,-1,31),(52,2,62),"deck")
    block(r,"dial",(26,13,61),(52,26,2),"steel")
    for i in range(11):
        block(r,f"tick.{i}",(6+i*4,21-abs(5-i)*1.2,59.6),(1,3,.6),"ice",False)
    block(r,"pin",(26,13,59),(4,4,2),"brass")
    block(r,"hand",(26,19,42),(.5,.5,36),"red",False)
    for i,x in enumerate((1,51)):
        block(r,f"case.{i}",(x,13,31),(2,26,62),"steel")
        block(r,f"baffle.{i}",(9+34*i,10,16),(18,20,2),"brass")
        mark(r,"wait."+str(i),(10+32*i,5,9))
    block(r,"strap",(26,1,30),(12,2,22),"brass")
    block(r,"cot",(26,2,45),(10,4,14),"steel")
    block(r,"cloth",(26,4.2,45),(9,.4,13),"ice")
    block(r,"fold",(26,4.7,50),(8,.6,2),"ice")
    # Leave a clear centre aisle and a cross aisle between the pairs.
    for col,x in enumerate((7,15,37,45)):
        for row,z in enumerate((26,39,52)):
            k = f"bed.{col}.{row}"
            block(r,k,(x,1.5,z),(6,3,9),"steel")
            block(r,k+".linen",(x,3.2,z),(5,.4,8),"ice")
            block(r,k+".roll",(x,3.75,z+2.5),(4,.7,1.8),"brass")
            block(r,k+".wrap",(x,3.8,z-.8),(3,.8,3.6),"deck")
            block(r,k+".tag",(x,4.3,z-.8),(.6,.2,3.6),"red",False)
            mark(r,"wounded."+str(3*col+row),(x,5.3,z),(0,0,-1))
    mark(r,"visitor",(32,6,42),(-1,0,0))
    mark(r,"radio",(21,6,41),(1,0,0))
    for i,p in enumerate(PATH):
        mark(r,"visit."+str(i),p)
    mark(r,"bed",BED,(0,0,-1))
    mark(r,"land",(26,2,30),(0,1,0))
    return dict(rooms=[r],bed=BED,landingSurface=(26,2,30))


class Ward(unittest.TestCase):
    def test_visit(self):
        r = payload()["rooms"][0]
        clear(self,r,PATH)
        for body in BODIES.values():
            foot = (26,2+body[1]+.001,30)
            self.assertFalse(any(swept_hit((26,3,30),foot,s,body) for s in solids([r])))
            self.assertTrue(all(not swept_hit((26,4,30),BED,s,(0,0,0)) for s in solids([r])))


    def test_beds(self):
        r = payload()["rooms"][0]
        patients = [m["centre"] for m in r["markers"] if m["key"].startswith("wounded.")]
        self.assertEqual(len(patients),12)
        for x,y,z in patients:
            clear(self,r,[(26,9,30),(x,9,z),(x,y,z)])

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
