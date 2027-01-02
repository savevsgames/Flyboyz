"""Placement only for the standalone TrainingLayout, in prefab space."""
import json
import math
import sys
import unittest
from itertools import combinations
from training import Training, ENTRY, ROOM, BAKE, PROFILES
from check_training import obstruction

OUT = BAKE.with_name("PracticeSurvey.json")


def payload():
    world = Training()
    x,y,z = world.anchors[ENTRY][0]
    w,h = world.portals["entry"].clear
    def p(dx,dz,dy=0):
        return [x+dx,y+dy,z+dz]
    return dict(room=ROOM,reference=ENTRY,opening=p(0,0),clear=[w,h],
                swarm=dict(pilot=p(0,6),forward=[0,0,1],centre=p(0,18),size=[14,3,14],
                           enemies=[p(i,j) for j in (14,18,22) for i in (-5,-2,2,5)]),
                moths=dict(pilot=p(0,16),forward=[0,0,-1],
                           enemies=[p(i,4,j) for i in (-3,0,3) for j in (-3,0,3)],
                           release=[p(i*4 if i else 9,6,j*2) for i in (-3,0,3) for j in (-3,0,3)]),
                squad=dict(pilot=p(0,9),forward=[0,0,1],
                           allies=[p(-9,9),p(-5,6),p(5,6),p(9,9)],
                           enemies=[p(-7,20),p(0,20),p(7,20)]))


class Practice(unittest.TestCase):
    def setUp(self):
        self.data = payload()
        self.parts = json.loads(BAKE.read_text())["parts"]

    def test_roots(self):
        self.assertEqual(self.data,json.loads(OUT.read_text()))
        for mode in ("swarm","moths","squad"):
            row = self.data[mode]
            roots = [row["pilot"],*row["enemies"],*row.get("allies",[])]
            for a,b in combinations(roots,2):
                self.assertGreaterEqual(math.dist(a,b),3)
            for root in roots:
                self.assertIsNone(obstruction(self.parts,row["pilot"],root,PROFILES["adult"]))

    def test_swarm(self):
        row = self.data["swarm"]
        self.assertEqual(len(row["enemies"]),12)
        self.assertEqual(row["size"],[14,3,14])
        self.assertIsNone(obstruction(self.parts,row["centre"],row["centre"],(7,1.5,1.5)))
        for point in row["enemies"]:
            for a,b,v in zip(point,row["centre"],row["size"]):
                self.assertLessEqual(abs(a-b)+.9,v/2)

    def test_eclipse(self):
        row = self.data["moths"]
        self.assertEqual(self.data["clear"],[12,12])
        self.assertEqual(len(row["enemies"]),len(row["release"]))
        for a,b in zip(row["enemies"],row["release"]):
            self.assertIsNone(obstruction(self.parts,a,b,PROFILES["adult"]))
            self.assertGreaterEqual(math.dist(b,self.data["opening"]),6)
        x,y,z = self.data["opening"]
        self.assertIsNone(obstruction(self.parts,row["pilot"],(x,y,z-6),PROFILES["adult"]))
        for p in row["release"]:
            self.assertGreaterEqual(math.hypot(p[0]-x,p[1]-y),6)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        OUT.write_text(json.dumps(payload(),indent=2)+"\n")
    else:
        unittest.main()
