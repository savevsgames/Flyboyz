"""Rebuild the two escape variants from JoinedSettled, leaving original sets intact."""
from itertools import pairwise
import sys
import unittest
import json
from check_panels import read
from check_panel_faces import overlaps
from check_park import slab
from check_escape import escape
from check_veteran_exit import (COILS,POWER,HEAVY,VENT,BRACE,DRY,OUT,TEAM,FLIES,sweep)
from check_room_bake import solids
from headquarters import H,L,LINKS,BODIES,swept_hit
from survey_shapes import block,panels,write


def mark(r,key,p,d=(1,0,0)):
    r["markers"].append(dict(key="exit."+key,centre=p,forward=d))


def lab(r,data):
    for i,(x,y,z) in enumerate(COILS):
        for sign in (-1,1):
            pz = z+sign*3.5
            block(r,f"coil.{i}.{sign}",(x,(y-101)/2-1.5,pz),(1.6,-101-y+3,1.6),"brass")
            for j in range(3):
                block(r,f"band.{i}.{sign}.{j}",(x,y+j-1,pz),(1.8,.4,1.8),"amber",False)
        block(r,f"contact.{i}",(x,y,z+2.55),(.8,1,.3),"ice")
        mark(r,"contact."+str(i),(x,y,z+2.4),(0,0,-1))
    for i,z in enumerate((-50.5,-41.5)):
        block(r,"jamb."+str(i),(17,-108,z),(1,10,1),"steel")
    for job in data["jobs"]:
        k = job["key"]
        mark(r,k,job["veteran"])
        for i,p in enumerate(job["marks"]):
            mark(r,k+"."+str(i),p)
        if job["size"]:
            # Parked for flight inspection. Astra can reset these by key.
            block(r,"move."+k,job["rest"],job["size"],"red" if k=="tiny" else "steel")
            mark(r,k+".closed",job["obstacle"])
    for i,p in enumerate(data["trapped"]):
        mark(r,"trapped."+str(i),p)
    for i,p in enumerate(data["passLane"]):
        mark(r,"pass."+str(i),p)


def gallery(r):
    hatch = next(p for p in r["parts"] if p["key"]=="duct.001")
    if hatch["centre"]!=[-137,-5.5,62.75] or hatch["size"]!=[8,19,.5]:
        raise ValueError("Recheck the southern face at the west grate")
    hatch.update(centre=(-137,-14.5,62.75),size=(8,1,.5))
    block(r,"exit.lintel",(-137,-1,62.75),(8,10,.5))
    block(r,"exit.turn",(-137,-5,67),(8,.5,8),"brass")
    # Entrance walls, including the rear 8 U passage and the 5 U dry port.
    panels(r,"north",slab(2,25,25.5,((-170,-26),(-104,-2)),[((-141,-14),(-133,-6))]))
    panels(r,"east",slab(0,-104,-103.5,((-26,-25),(-2,25)),[((-16.5,-2.5),(-11.5,2.5))]))
    block(r,"end.west",(-170.25,-14,0),(.5,24,50))
    block(r,"end.south",(-137,-14,-25.25),(66,24,.5))
    for s in (-1,1):
        block(r,f"floor.{s}",(-137,-14+s*12.25,0),(66,.5,50),"deck")
        block(r,f"in.side.{s}",(-137+s*4.25,-10,44),(.5,8,37))
        block(r,f"in.deck.{s}",(-137,-10+s*4.25,44),(8,.5,37),"deck")
        block(r,f"out.side.{s}",(-92.25,-14,s*2.75),(22.5,5,.5))
        block(r,f"out.deck.{s}",(-92.25,-14+s*2.75,0),(22.5,.5,5),"deck")
        block(r,f"light.{s}",(-104.3,-14,s*3.5),(.6,8,1),"ice",False)
        block(r,f"rail.{s}",(-137,-25.9,s*12),(60,.2,1),"amber",False)
    for key,path in (("team",TEAM),("fly",FLIES),("turn",DRY),("flight",OUT)):
        for i,p in enumerate(path):
            mark(r,key+"."+str(i),p)
    for i,k in enumerate(read("VeteranExit")["camera"]):
        mark(r,"eye."+str(i),k["eye"],(-1,0,0))
        mark(r,"look."+str(i),k["target"])


def payload():
    rooms = {r["key"]:r for r in read("JoinedSettledRooms")["rooms"]}
    lab(rooms[L],read("VeteranExit"))
    gallery(rooms[H])
    return dict(rooms=[rooms[L],rooms[H]])


class ExitGeometry(unittest.TestCase):
    def test_release(self):
        rooms = payload()["rooms"]
        self.assertEqual(read("VeteranRooms"),json.loads(json.dumps(payload())))
        old = read("JoinedSettledRooms")["rooms"]
        for r in rooms:
            orig = next(s for s in old if s["key"]==r["key"])
            self.assertEqual(r["markers"][:len(orig["markers"])],orig["markers"])
            for k in ("parts","markers"):
                self.assertEqual(len({p["key"] for p in r[k]}),len(r[k]))
        allrooms = rooms+[r for r in old if r["key"] not in (L,H)]+read("Park")["rooms"][:1]
        boxes = list(solids(allrooms))
        # Turn below the old surface exit. Use both routes past the torn feed.
        for high in (False,True):
            ring = escape(high,"grass")
            path = POWER+HEAVY+VENT+BRACE+[(40,-109,-43),(43,-109,-43)]+list(ring[3:-2])+DRY+OUT
            for body in BODIES.values():
                sweep(self,path,boxes,body)
        for a in TEAM:
            for b in FLIES:
                sweep(self,[a,b],boxes,BODIES["adult"])
        self.assertEqual(list(overlaps(allrooms)),[])

    def test_jobs(self):
        d = read("VeteranExit")
        r = payload()["rooms"][0]
        boxes = list(solids([r]))
        for job in d["jobs"]:
            p = job["veteran"]
            sweep(self,[p,p],boxes,BODIES["adult"])
        sweep(self,d["passLane"],boxes,BODIES["adult"])
        for i,(x,y,z) in enumerate(COILS):
            sweep(self,[(x,y,z),(x,y,z+2.3)],boxes,(0,0,0))
        for j,a,b in [(0,POWER[-1],HEAVY[-1]),(1,HEAVY[-1],VENT[0]),(3,*d["passLane"])]:
            job = d["jobs"][j]
            closed = dict(size=job["size"],centre=job["obstacle"],solid=True)
            s = next(solids([dict(parts=[closed])]))
            self.assertTrue(swept_hit(a,b,s,BODIES["adult"]))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("VeteranRooms",payload())
    else:
        unittest.main()
