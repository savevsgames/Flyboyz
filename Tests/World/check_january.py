"""Quarryton proposal volumes. Each flies in its own local coordinate space."""
from itertools import pairwise
import json
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit
from survey_shapes import block,write

SIZES = dict(bench=(160,72,116),floor=(150,54,124),duel=(76,38,84),
             ranks=(144,64,112),fields=(200,64,120))
ROUTES = dict(
    bench=[(30,24,6),(30,24,28),(30,24,44),(73,10,54),(96,7,54),(106,6,66),(106,6,76),(140,22,106)],
    floor=[(75,16,5),(75,16,43),(44,21,64),(72,15,88),(102,18,94),(75,15,119)],
    duel=[(38,9,5),(22,13,35),(25,17,59),(57,13,70),(38,9,81)],
    ranks=[(72,35,4),(72,35,22),(72,8,33),(72,8,81),(72,15,107)],
    fields=[(100,15,4),(100,22,33),(100,23,82),(100,34,115)])


def make(k):
    w,h,d = SIZES[k]
    r = dict(key="room.shiter.study_"+k,origin=(w/2,h/2,d/2),parts=[],markers=[])
    def add(*args):
        block(r,*args)
    def mark(name,p,face=(0,0,1)):
        r["markers"].append(dict(key=name,centre=p,forward=face))
    for i,p in enumerate(ROUTES[k]):
        mark("flight."+str(i),p)
    add("base",(w/2,-1,d/2),(w,2,d),"deck")
    if k=="bench":
        # The viewer sees the screen between uprights and through the missing bar.
        for i in range(9):
            if i!=4:
                add(f"wire.{i}",(10+i*5,20,40),(1,40,1))
        for i in (0,1):
            add(f"mesh.{i}",(10+i*40,20,24),(1,40,32))
            add(f"rail.{i}",(30,2+i*36,40),(40,3,1),"brass")
        add("tv",(30,24,102),(48,32,4))
        add("flicker",(30,24,99.8),(42,25,.3),"ice",False)
        add("clip",(100,12,66),(40,2,9),"brass")
        add("clip.heel",(81,6,66),(2,12,9))
        add("slip",(106,1,66),(25,2,12),"amber")
        add("collar",(65,3,47),(9,6,9),"brass")
        mark("eye",(30,24,28))
        mark("screen",(30,24,100),(0,0,-1))
        mark("clue",(106,6,66),(0,-1,0))
    elif k=="floor":
        add("mirror",(75,23,122),(110,40,1),"ice",False)
        add("mat",(75,1,88),(48,2,32),"brass")
        for i in range(3):
            x = 24+51*i
            z = 32 if i!=1 else 60
            add(f"bath.{i}",(x,4,z),(22,8,22))
            add(f"steam.{i}",(x,8.1,z),(18,.16,18),"amber",False)
        add("console",(125,11,96),(30,22,18),"deck")
        add("lead",(103,3,96),(14,3,3),"red")
        mark("report",(75,6,88))
        mark("cutoff",(107,9,95),(1,0,0))
    elif k=="duel":
        add("spindle",(38,11,42),(7,22,7),"brass")
        for i in (0,1):
            add(f"shutter.{i}",(14+i*48,17,83),(28,34,2))
        add("latch",(53,12,79),(5,6,4),"amber")
        add("header",(38,29,83),(20,10,2),"red")
        mark("catch",(53,12,74))
    elif k=="ranks":
        # One box per tray. A 16 U aisle and two 12 U crosscuts stay empty.
        for i,x in enumerate((36,108)):
            for j,z in enumerate((16,54,92)):
                add(f"tray.{i}.{j}",(x,10,z),(56,20,26),"brass")
                for t in range(3):
                    add(f"rows.{i}.{j}.{t}",(x,20.1,z+6*t-6),(53,.15,2),"amber",False)
        add("strap",(72,27,19),(128,2,6),"steel")
        add("buckle",(104,31,19),(12,6,7),"deck")
        mark("dispatch",(72,12,108))
    else:
        for i in range(10):
            x = 10+20*i
            add(f"row.{i}",(x,3,60),(12,6,112),"brass")
            add(f"fruit.{i}",(x,10,26+13*(i%4)),(10,8,10),"red")
        add("wheel.hub",(145,30,88),(10,10,5))
        add("wheel.riser",(145,29,88),(3,58,3))
        add("wheel.arm",(145,30,88),(3,3,58))
        add("bin",(35,17,92),(34,22,24),"deck")
        mark("payoff",(100,23,82),(1,0,0))
    return r


def payload():
    return dict(proposal=True,rooms=[make(k) for k in SIZES])


class January(unittest.TestCase):
    def test_flights(self):
        self.assertEqual(json.loads(BAKE.with_name("JanuarySites.json").read_text()),json.loads(json.dumps(payload())))
        for k,points in ROUTES.items():
            r = make(k)
            for body in BODIES.values():
                for a,b in pairwise(points):
                    self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([r])),(k,a,b))
            for m in r["markers"]:
                if m["key"]!="screen":
                    p = m["centre"]
                    self.assertFalse(any(swept_hit(p,p,s,BODIES["adult"]) for s in solids([r])),m)

    def test_views(self):
        for k,a,b,body in [("bench",(30,24,28),(30,24,96),(3,3,3)),
                           ("duel",(38,10,62),(38,10,94),(4,4,4)),
                           ("fields",(100,23,82),(138,30,88),(0,0,0))]:
            self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([make(k)])),k)

    def test_ranks(self):
        for z in (35,73):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit((6,10,z),(138,10,z),s,body) for s in solids([make("ranks")])))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("JanuarySites",payload())
    else:
        unittest.main()
