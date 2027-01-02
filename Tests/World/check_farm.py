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

NAME = "FarmStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path,extra=()):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in [*solids([r]),*extra]:
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


FLIGHT = [(100,16,3),(100,18,41),(115,22,60),(140,24,68),(142,14,90),(140,32,115)]
SWARM = [(166,32,116),(145,25,83),(127,24,53),(106,20,45),(76,19,55)]
SAVE = (142,14,90)


def payload():
    r = dict(key="room.shiter.study_farm",origin=(100,32,60),parts=[],markers=[])
    block(r,"soil",(100,-1,60),(200,2,120),"deck")
    for row,x in enumerate((74,126)):
        block(r,f"bed.{row}",(x,2,60),(23,4,112),"brass")
        for i in range(7):
            z = 12+16*i
            block(r,f"stalk.{row}.{i}",(x,8,z),(2,8,2),"steel")
            if row or i<2:
                block(r,f"berry.{row}.{i}",(x,14,z),(12,10,12),"red")
                block(r,f"crown.{row}.{i}",(x,19.5,z),(8,1,8),"brass")
    # A segmented rim with eight spokes, axle along Z.
    block(r,"post",(100,15,110),(4,30,4))
    block(r,"axle",(100,30,105),(5,5,12),"brass")
    for i in range(32):
        t = i*math.pi/16
        block(r,f"rim.{i}",(100+24*math.cos(t),30+24*math.sin(t),100),(5,5,3),"ice")
        if i%4==0:
            for j in range(1,6):
                block(r,f"spoke.{i}.{j}",(100+4*j*math.cos(t),30+4*j*math.sin(t),100),(3,3,2))
    block(r,"tray",(150,1,90),(22,2,22),"brass")
    for i,x in enumerate((140,160)):
        block(r,f"end.{i}",(x,5,90),(2,6,22),"steel")
        block(r,f"side.{i}",(150,5,80+i*20),(18,6,2),"steel")
    block(r,"last",(150,6,90),(8,8,8),"red")
    for k,path in (("flight",FLIGHT),("swarm",SWARM)):
        for i,p in enumerate(path):
            mark(r,k+"."+str(i),p)
    mark(r,"save",SAVE,(1,0,0))
    return dict(rooms=[r],swarm=SWARM,basket=SAVE)


class Farm(unittest.TestCase):
    def test_paths(self):
        r = payload()["rooms"][0]
        for route in (FLIGHT,SWARM):
            clear(self,r,route)
        clear(self,r,[SAVE,(150,12,90)])
        self.assertTrue(all(not swept_hit((100,16,3),(100,30,98),s,(0,0,0)) for s in solids([r])))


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
