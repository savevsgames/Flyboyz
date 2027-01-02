"""Author P7 geometry. No mission transitions or fan clock."""
import json
import math
import sys
import unittest
from itertools import combinations
from bake_rescue import OUTPUT, build
from check_room_bake import solids
from damage_survey import RESCUE_MARKS, SQUAD
from headquarters import A,L,POOL,PODS,ROOMS,FORK,REUNION,BODIES,swept_hit,LINKS

FILE = OUTPUT.with_name("FloodSurvey.json")
PILOTS = list(PODS.values())
CEREMONY = {"actor.dad":(12.5,-117,-55),"actor.kid":(15,-117,-55),
            **dict(zip(SQUAD[1:],PILOTS[:4]))}


def group(p):
    x,y,z = p
    return {SQUAD[0]:p, **{key:(x+(-1.8 if i%2==0 else 1.8),y,z+(1.8 if i<2 else -1.8))
                           for i,key in enumerate(SQUAD[1:])}}


def payload():
    rows = [("Dry",None,0),("Surge",-112,6),("Rescue",POOL["rescue"],1),
            ("DoorOpen",POOL["released"],2),("Ring",POOL["ring"],3),("Ruin",POOL["ruin"],0)]
    pockets = [("BeforeSeal","Dry",CEREMONY),
               ("Protected","Surge",dict(zip(SQUAD,[PILOTS[4],*PILOTS[:4]]))),
               ("Rescued","Rescue",RESCUE_MARKS),
               ("Released","DoorOpen",group(FORK)),("Regrouped","DoorOpen",group(REUNION))]
    x,y,z = LINKS["fan"].points[0]
    z = ROOMS[LINKS["fan"].source].high[2]+6
    radius = LINKS["fan"].width/2
    return dict(stages=[dict(stage=k,wet=h is not None,level=h or 0,risePerSecond={"Dry":0,"Surge":8,"Rescue":0,"DoorOpen":.5}[k],current=[0,0,-v])
                        for k,h,v in rows[:4]],
                later=[dict(stage=k,level=h,current=[0,0,-v]) for k,h,v in rows[4:]],
                basins=[dict(key=k,low=ROOMS[k].low,high=ROOMS[k].high) for k in (A,L)],
                pockets=[dict(checkpoint=k,stage=s,center=next(iter(marks.values())),sealed=k=="Protected",
                              actors=[dict(key=a,centre=p) for a,p in marks.items()])
                         for k,s,marks in pockets],
                fan=dict(min=[x-radius,y-radius,z-.4],max=[x+radius,y+radius,z+.4],
                         period=4,safeStart=1,safeEnd=3,centre=[x,y,z],axis=[0,0,1],radius=radius,halfDepth=.4,
                         hubRadius=.8,bladeCount=3,bladeHalfAngleDeg=9,
                         lanes=[dict(key=k,centre=[x+sign*2.5,y,z])
                                for k,sign in (("west",-1),("east",1))]))


class FloodTests(unittest.TestCase):
    def test_data(self):
        data = json.loads(FILE.read_text())
        self.assertEqual(data,json.loads(json.dumps(payload())))
        self.assertEqual([s["stage"] for s in data["stages"][:4]],["Dry","Surge","Rescue","DoorOpen"])
        self.assertEqual([s["level"] for s in data["stages"]],[0,-112,-123,-121])
        boxes = list(solids([build(L)]))
        for pocket in data["pockets"]:
            stage = next(s for s in data["stages"] if s["stage"]==pocket["stage"])
            actors = pocket["actors"]
            self.assertEqual(actors[0]["centre"],pocket["center"])
            self.assertEqual(len(set(a["key"] for a in actors)),6 if stage["stage"]=="Dry" else 5)
            for a,b in combinations(actors,2):
                self.assertGreater(math.dist(a["centre"],b["centre"]),1.64)
            for a in actors:
                p = a["centre"]
                body = BODIES["kid" if a["key"]==SQUAD[0] else "adult"]
                self.assertFalse(any(swept_hit(p,p,b,body) for b in boxes))
                if stage["wet"]:
                    self.assertEqual(p[1]-body[1]<=stage["level"],pocket["sealed"])

    def test_gap(self):
        f = payload()["fan"]
        self.assertTrue(0<=f["safeStart"]<f["safeEnd"]<=f["period"])
        self.assertGreater(f["safeEnd"]-f["safeStart"],(2*f["halfDepth"]+1.08)/3)
        for lane in f["lanes"]:
            distance = math.dist(lane["centre"],f["centre"])
            self.assertTrue(any(c.contains(lane["centre"],BODIES["adult"]) for c in LINKS["fan"].cells()))
            # Bounding circle of the adult's projected body about the root.
            r = math.hypot(.54,.90)
            self.assertGreater(distance-r,f["hubRadius"])
            self.assertLess(distance+r,f["radius"])
            self.assertGreater(180/f["bladeCount"]-f["bladeHalfAngleDeg"]-
                               math.degrees(math.asin(r/distance)),25)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        FILE.write_text(json.dumps(payload(),indent=2)+"\n")
    else:
        unittest.main()
