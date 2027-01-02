"""World coordinates only. Gameplay advances these stations, never this recipe."""
from itertools import pairwise,combinations
import json
import math
import sys
import unittest
from check_panels import read
from headquarters import L,H,BODIES,Box,swept_hit,LINKS,PODS,FORK
from check_room_bake import solids
from survey_shapes import write

COILS = [(6,-112,-53),(-3,-110,-53),(-10,-108,-48)]
POWER = [PODS["anchor.shiter.pod_05"],(12.5,-117,-53.5),*COILS,(-7,-108,-45),(12,-108,-46)]
HEAVY = [(17,-108,-46),(22,-108,-46)]
VENT = [(29,-108,-46),*LINKS["slot"].points]
BRACE = [(39,-108,-44),(40,-108,-46)]
DRY = [(-137,-19,67),(-137,-10,67),(-137,-10,34),(-137,-14,14)]
OUT = [(-137,-14,0),(-108,-14,0),(-80,-14,0),(58,-14,0),(58,92,0),(-32,92,-32),
       (-80,26,-40),(-118,26,-40),(-205,22,-40),(-287,40,-85)]
CAMERA = [(-80,26,-40),(-118,26,-40),(-202,32,-40),(-226,110,-57),
          (-239,206,-66),(-267,222,-44),(-283,230,17)]
TEAM = [(-150,-14,0),(-155,-14,-6),(-155,-14,6),(-145,-14,-8),(-145,-14,8)]
FLIES = [(-127,-15,z) for z in (-9,-3,3,9)]+[(-120,-11,z) for z in (-6,0,6)]


def payload():
    jobs = []
    for key,at,path,obstacle,rest,size in [
        ("jackpot",(9,-111,-49),COILS,(17,-108,-46),(17,-108,-55),(1,10,8)),
        ("tiny",(22,-108,-48.5),HEAVY[-1:],(25,-108,-45),(25,-112,-45),(1.4,1.8,9.6)),
        ("scout",(29,-108,-48),VENT[1:],(33,-108,-44),None,None),
        ("conquer",(40,-108,-48),BRACE[-1:],(41,-108,-45),(41,-103,-45),(.6,8,9.6))]:
        jobs.append(dict(key=key,room=L,veteran=at,marks=path,obstacle=obstacle,rest=rest,size=size))
    return dict(jobs=jobs,approach=POWER,vent=VENT,trapped=[(36,-108,-48),(38,-108,-48)],
                passLane=[(39,-109,-43),(43,-109,-43)],hatchRoom=H,hatch=DRY,
                entrance=dict(centre=OUT[0],size=(66,24,50),dry=True,team=TEAM,flies=FLIES),
                flight=OUT,camera=[dict(eye=p,target=t) for p,t in zip(CAMERA,
                    [(-118,26,-40),(-205,22,-40),(-334,12,-95),(-460,50,-60),
                     (-505,90,0),(-505,115,20),(-510,134,25)])])


def sweep(test,path,boxes,body):
    for a,b in pairwise(path):
        hit = next((s for s in boxes if swept_hit(a,b,s,body)),None)
        test.assertIsNone(hit,(a,b,hit))


class VeteranExit(unittest.TestCase):
    def test_marks(self):
        d = payload()
        self.assertEqual(read("VeteranExit"),json.loads(json.dumps(d)))
        self.assertEqual(d["vent"][-1],FORK)
        boxes = list(solids(read("RescueRooms")["rooms"]))
        sweep(self,POWER+HEAVY+VENT+BRACE,boxes,BODIES["kid"])
        for job in d["jobs"]:
            p = job["veteran"]
            sweep(self,[p,p],boxes,BODIES["adult"])
        for p in d["trapped"]:
            sweep(self,[p,p],boxes,BODIES["adult"])
        arena = Box((-170,-26,-25),(-104,-2,25))
        for p in TEAM+FLIES:
            self.assertTrue(arena.contains(p,BODIES["adult"]))
        for a,b in combinations(TEAM+FLIES,2):
            self.assertGreaterEqual(sum((x-y)**2 for x,y in zip(a,b)),16)

    def test_title(self):
        eye = CAMERA[-1]
        target = payload()["camera"][-1]["target"]
        slope = math.atan2(eye[1]-target[1],math.dist(eye[::2],target[::2]))
        # With a 65° vertical FOV the top strip points above the horizon.
        self.assertLess(math.tan(slope)/math.tan(math.radians(32.5)),.7)
        field = (-510,0,31)
        pitch = math.atan2(eye[1],math.dist(eye[::2],field[::2]))
        self.assertLess(abs(pitch-slope),math.radians(30))

    def test_park(self):
        boxes = list(solids(read("Park")["rooms"][:1]))
        for body in BODIES.values():
            sweep(self,OUT,boxes,body)
        sweep(self,CAMERA,boxes,(.2,.2,.2))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("VeteranExit",payload())
    else:
        unittest.main()
