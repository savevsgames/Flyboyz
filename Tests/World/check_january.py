"""Quarryton proposal volumes. Each flies in its own local coordinate space."""
from itertools import pairwise
import json
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit
from survey_shapes import block,write

SIZES = dict(bench=(160,72,116),floor=(150,54,124),duel=(112,54,104),
             ranks=(144,64,196),fields=(200,64,120),mill=(96,56,132))
ROUTES = dict(
    bench=[(30,24,6),(30,24,28),(30,24,44),(73,10,54),(96,7,54),(106,6,66),(106,6,76),(102,20,76),(140,22,76),(140,22,106)],
    floor=[(75,16,5),(75,16,43),(44,21,64),(72,15,88),(102,18,94),(75,15,119)],
    duel=[(0,35,52),(25,22,52),(42,18,24),(76,18,24),(94,16,52),(114,16,52)],
    ranks=[(72,35,4),(72,35,22),(72,8,33),(72,8,81),(72,15,107),(72,16,130),(72,34,150),(121,35,150),(144,35,150)],
    fields=[(100,15,4),(100,22,33),(100,23,82),(100,34,115)],
    mill=[(48,12,5),(48,12,34),(22,25,46),(22,42,72),(48,42,90),(77,32,112),(77,32,128)])


SHIFT = (3,0,124)
SPY = [((56,26,119),(75,6,88)),((108,18,88),(103,5,95)),((96,25,19),(72,19,81))]
RIM = (165,0,222)
FEEDS = ("bent_cage","three_allies","group_exit")


def world(p):
    return tuple(a+b for a,b in zip(p,SHIFT))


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
        # Torn clean bench paper and an improvised practice corner inside the cage.
        for i,x in enumerate((22,38,54)):
            add(f"liner.{i}",(x,.05,23),(15.8,.1,31),"ice",False)
        for i,z in enumerate((15,22,29)):
            add(f"mat.{i}",(20,.35,z),(14,.5,6.8),"brass")
            add(f"binding.{i}",(14,.65,z),(1,.1,6.8),"deck",False)
        for i,x in enumerate((14,26)):
            add(f"post.{i}",(x,6,10),(1,11,1),"brass")
        add("lintel",(20,12,10),(16,1,1),"red")
        add("staff",(16,3.6,25),(1,6,1),"steel")
        add("crossarm",(16,5,25),(4,.6,.6),"brass")
        add("paper.pad",(42,.6,18),(10,1,10),"steel")
        add("cushion",(42,1.6,18),(6,1,5),"brass")
        for i,x in enumerate((39,42,45)):
            add(f"stone.{i}",(x,1.7,14),(2,1.2,1),"deck")
        mark("dojo",(21,4,22),(-1,0,0))
        mark("meditate",(42,3.1,18),(0,0,1))
        add("tv",(30,24,102),(48,32,4))
        add("flicker",(30,24,99.8),(42,25,.3),"ice",False)
        add("clip",(100,12,66),(40,2,9),"brass")
        add("clip.heel",(81,6,66),(2,12,9))
        add("archive",(106,1,66),(25,2,12),"amber")
        # Three recording screens, clear of the movie screen and its sightline.
        mark("playback",(102,20,76))
        for i,label in enumerate(FEEDS):
            x = 102+(i-1)*20
            add("feed."+label,(x,20,94),(18,12,1),"ice",False)
            add("stand."+label,(x,13,95),(19,26,1))
        mark("clue",(106,6,66),(0,-1,0))  # Preserve local inspection alias.
        add("poster",(61,25,102),(12,20,1),"amber",False)
        for i in range(9):
            x = 64+i*10
            add(f"empty.{i}.tray",(x,1,18),(8,2,12),"brass")
            add(f"empty.{i}.upright",(x-3,8,13),(1,12,1))
            add(f"empty.{i}.door",(x+3,8,19),(1,12,12))
        add("bent.latch",(36,15,41),(4,1,2),"amber")
        add("collar",(65,3,47),(9,6,9),"brass")
        mark("eye",(30,24,28))
        mark("screen",(30,24,100),(0,0,-1))
        mark("archive",(106,6,66),(0,-1,0))
    elif k=="floor":
        # Two fragments frame the 16 U opening into the ranks at world Z 124.
        for i,x in enumerate((33.5,116.5)):
            add(f"backing.{i}",(x,27,124),(67,54,2))
            add(f"mirror.{i}",(x,23,122),(54,40,1),"ice",False)
        add("lintel",(75,47,124),(16,14,2))
        mark("spy.mirror",SPY[0][0],(0,0,-1))
        mark("spy.console",SPY[1][0],(-1,0,0))
        # Scuffed sign over the former dance floor. The chipped end points to the mirror.
        add("old.sign",(75,39,39),(54,10,2),"brass")
        for i in range(5):
            add(f"strike.{i}",(57+i*9,36+i*1.5,37.8),(9,1.2,.4),"red",False)
        for i,x in enumerate((52,98)):
            add(f"hanger.{i}",(x,49,39),(.8,10,.8),"steel")
        for i in range(6):
            for j in range(4):
                add(f"tile.{i}.{j}",(50+i*10,.1,20+j*8),(9.9,.2,7.9),
                    "deck" if (i+j)%2 else "steel",False)
        add("counter",(22,6,76),(13,12,52),"brass")
        add("top",(22,13,76),(16,2,54),"deck")
        add("footrail",(31,2,76),(1,1,52),"brass")
        for i,z in enumerate((58,66,74)):
            add(f"glass.{i}",(26,16,z),(4,4,4),"steel")
            add(f"rim.{i}",(26,18.2,z),(4.3,.4,4.3),"ice",False)
            add(f"mouth.{i}",(26,18.45,z),(3.3,.1,3.3),"deck",False)
        for i,z in enumerate((57,69,81,93)):
            height = 9+i%3*3
            add(f"bottle.{i}",(18,14+height/2,z),(6,height,6),"steel")
            add(f"neck.{i}",(18,17+height,z),(2,6,2),"brass")
            add(f"cap.{i}",(18,20.5+height,z),(2.6,1,2.6),"red")
            add(f"label.{i}",(21.1,18,z),(.2,3,4),"ice",False)
        mark("bar",(37,22,68),(-1,0,0))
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
        add("post",(58,16,52),(8,32,8),"steel")
        add("reflector",(58,32,52),(10,8,18),"amber",False)
        for i in (-1,1):
            add(f"rail.{i}",(56,9,52+i*47),(112,3,3))
            add(f"rock.{i}",(108,12,52+i*30),(8,24,40))
        mark("club.view",(42,18,24),(-1,0,0))
        mark("retreat",(105,16,52),(1,0,0))
    elif k=="ranks":
        # One box per tray. A 16 U aisle and two 12 U crosscuts stay empty.
        for i,x in enumerate((36,108)):
            for j,z in enumerate((16,54,92)):
                add(f"tray.{i}.{j}",(x,10,z),(56,20,26),"brass")
                for t in range(3):
                    add(f"rows.{i}.{j}.{t}",(x,20.1,z+6*t-6),(53,.15,2),"amber",False)
        add("strap",(72,27,19),(128,2,6),"steel")
        add("buckle",(104,31,19),(12,6,7),"deck")
        mark("spy.buckle",SPY[2][0])
        mark("dispatch",(72,12,108))
        for i,x in enumerate((22,122)):
            add(f"tank.{i}",(x,29,180),(26,58,24),"steel")
            add(f"band.{i}",(x,47,180),(26.1,3,24.1),"red",False)
        for i,x in enumerate((24,48,96,120)):
            add(f"cup.{i}",(x,10,125),(14,20,14),"ice")
            add(f"gum.{i}",(x,20.5,125),(16,1,16),"brass")
            add(f"straw.{i}",(x,34,125),(2,26,2),"amber")
            add(f"run.{i}",(x,47,146),(2,2,42),"amber")
            add(f"crate.{i}",(x,7,111),(16,14,10),"deck")
        for i,x in enumerate((35,109)):
            add(f"header.{i}",(x,47,167),(30,2,2),"amber")
        # East vent, 14 by 14. Keep the cliff bridge away from the sightline above.
        for i,(a,b) in enumerate(((0,143),(157,196))):
            add(f"wall.{i}",(144,32,(a+b)/2),(1,64,b-a))
        add("sill",(144,14,150),(1,28,14))
        add("hood",(144,53,150),(1,22,14))
        add("escape.walk",(153,27,150),(18,1,14),"deck")
        add("glow",(138,79,180),(10,30,12),"red",False)
        mark("vent",(144,35,150),(1,0,0))
    elif k=="mill":
        for i,x in enumerate((12,84)):
            add(f"rail.{i}",(x,4,62),(3,8,112))
        add("bowl",(48,24,64),(34,12,32),"brass")
        add("throat",(48,14,64),(12,8,12),"steel")
        add("cart",(48,5,64),(22,10,24),"deck")
        add("handle",(25,33,64),(12,2,4),"amber")
        add("bracket",(31,30,64),(2,8,4),"steel")
        add("bypass",(80,15,88),(12,30,20),"brass")
        add("bypass.flow",(80,19,77),(8,18,1),"amber",False)
        mark("handle",(22,37,64),(0,-1,0))
        mark("divert",(48,9,43))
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
    rooms = [make(k) for k in SIZES]
    ranks = rooms[list(SIZES).index("ranks")]
    ranks["origin"] = world(ranks["origin"])
    for part in ranks["parts"]+ranks["markers"]:
        part["centre"] = world(part["centre"])
    duel = rooms[list(SIZES).index("duel")]
    for item in [duel,*duel["parts"],*duel["markers"]]:
        key = "origin" if item is duel else "centre"
        item[key] = [x+d for x,d in zip(item[key],RIM)]
    cameras = [dict(eye=a,lookAt=b) for a,b in SPY[:2]]
    cameras.append(dict(eye=world(SPY[2][0]),lookAt=world(SPY[2][1])))
    return dict(proposal=True,rooms=rooms,feeds=FEEDS,spy=cameras,rankOffset=SHIFT,rimOffset=RIM,archive=["escape","staff_complaint"])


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

    def test_cage(self):
        r = make("bench")
        marks = {m["key"]:m["centre"] for m in r["markers"]}
        for key in ("dojo","meditate"):
            p = marks[key]
            self.assertTrue(10<p[0]<50 and 8<p[2]<40)
            self.assertFalse(any(swept_hit(p,(30,10,23),s,BODIES["adult"]) for s in solids([r])))

    def test_views(self):
        for k,a,b,body in [("bench",(30,24,28),(30,24,96),(3,3,3)),
                           ("duel",(90,16,52),(114,16,52),(4,4,4)),
                           ("fields",(100,23,82),(138,30,88),(0,0,0))]:
            self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([make(k)])),k)

    def test_playback(self):
        lab = make("bench")
        boxes = list(solids([lab]))
        screens = [p for p in lab["parts"] if p["key"].startswith("feed.")]
        self.assertEqual(len(screens),3)
        self.assertEqual(sum(p["key"].endswith(".tray") for p in lab["parts"]),9)
        for s in screens:
            self.assertFalse(any(swept_hit((102,20,76),s["centre"],b,(.2,.2,.2)) for b in boxes))
        for body in BODIES.values():
            self.assertFalse(any(swept_hit((106,6,76),(102,20,76),s,body) for s in boxes))

    def test_threshold_and_spy(self):
        _,floor,_,ranks,_,_ = payload()["rooms"]
        boxes = list(solids([floor,ranks]))
        for body in BODIES.values():
            route = (*ROUTES["floor"],(75,24,124),*(world(p) for p in ROUTES["ranks"]))
            for a,b in pairwise(route):
                self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
        for i,(a,b) in enumerate(SPY):
            if i==2:
                a,b = world(a),world(b)
            self.assertFalse(any(swept_hit(a,b,s,(.2,.2,.2)) for s in boxes),i)

    def test_escape_and_fire_view(self):
        _,_,duel,ranks,_,mill = payload()["rooms"]
        boxes = list(solids([ranks,duel]))
        path = [world(ROUTES["ranks"][-1])]+[tuple(x+d for x,d in zip(p,RIM)) for p in ROUTES["duel"]]
        for body in BODIES.values():
            for a,b in pairwise(path):
                self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
        eye = next(m["centre"] for m in duel["markers"] if m["key"]=="club.view")
        glow = next(p["centre"] for p in ranks["parts"] if p["key"]=="glow")
        self.assertFalse(any(swept_hit(eye,glow,s,(.2,.2,.2)) for s in boxes))
        self.assertFalse(any(swept_hit((22,37,64),(22,34.2,64),s,(0,0,0)) for s in solids([mill])))

    def test_bar(self):
        r = make("floor")
        self.assertEqual(sum(p["key"].startswith("tile.") for p in r["parts"]),24)
        for a,b in [((75,16,5),(75,16,43)),((75,16,43),(37,22,68)),
                    ((37,22,68),(72,15,88)),((72,15,88),(75,24,124))]:
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([r])))

    def test_ranks(self):
        for z in (35,73):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit((6,10,z),(138,10,z),s,body) for s in solids([make("ranks")])))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("JanuarySites",payload())
    else:
        unittest.main()
