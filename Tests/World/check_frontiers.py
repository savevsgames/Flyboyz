"""Two isolated proposal spaces. No actors, swat triggers or scripted encounters."""
from itertools import pairwise, combinations
import math
import json
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,Box,swept_hit
from survey_shapes import block,write

SWAT = Box((-4,3,33),(18,21,56))
EYE = (28,15,44)
LURE = ((0,8,5),(6,10,28),(6,10,43),(-9,25,50),(0,18,68),(0,8,91))
SNEAK = (LURE[0],(-23,7,12),(-23,7,24),(-23,7,44),(-23,7,64),(-23,7,76),LURE[-1])
DOOR = (0,10,90)
BLOCKED = (0,10,18)
CLEAR = (25,20,48)
FLANK = (BLOCKED,(24,14,29),CLEAR,(13,13,73),DOOR)
# One bent queue. Read from the tail to the head, then between the ushers.
LINE = [(26,7,z) for z in (58,62,66,70)]+[(x,7,70) for x in (22,18,14,10,6,2)]+[(2,7,74),(2,7,78)]
HOSTS = {"smitty":(-10,7,83),"stiltz":(10,7,83)}



def space(name,marks):
    r = dict(key="room.shiter."+name,origin=[0,0,0],parts=[],
             markers=[dict(key=k,centre=p,forward=(0,0,1)) for k,p in marks.items()])
    block(r,"ground",(0,-1,48),(84,2,96),"deck")
    return r


MEET = [(-6,6,31),(-3,6,37),(0,6,39),(3,6,37),(6,6,31)]
THUMB = [(0,8,-3),(0,8,13),(0,8,26),(0,12,46),(10,12,63),(10,12,72)]
SIGN = dict(old="BOONY OUTSKIRTS",crossedOut=True,paint="BOOTY UPSKIRTS")


def mitt():
    r = dict(key="room.shiter.proposal_mitt",origin=(0,11,34),parts=[],markers=[])
    block(r,"palm",(0,-1,34),(42,2,68),"brass")
    block(r,"lining",(0,23,34),(42,2,68),"deck")
    for sign in (-1,1):
        block(r,f"fold.{sign}",(22*sign,11,34),(2,22,68),"brass")
        for i in range(5):
            block(r,f"thread.{sign}.{i}",(20*sign,12,8+12*i),(2,2,5),"ice",False)
    for i,(a,b,z) in enumerate(((-21,-6,-1),(6,21,-1),(-21,4,69),(16,21,69))):
        block(r,f"seam.{i}",((a+b)/2,11,z),(b-a,22,2),"brass")
    block(r,"lace",(0,19,14),(42,4,3),"deck")
    block(r,"button",(0,1,34),(9,2,9),"steel")
    for i in (-1,1):
        for j in (-1,1):
            block(r,f"hole.{i}.{j}",(2*i,2.04,34+2*j),(1.5,.06,1.5),"deck",False)
    for i,p in enumerate(MEET):
        r["markers"].append(dict(key=f"plan.{i}",centre=p,forward=(0,0,-1) if i else (0,0,1)))
    r["markers"].append(dict(key="lab",centre=THUMB[-2],forward=(0,0,1)))
    return r


def payload():
    home = space("proposal_home",dict(entry=LURE[0],exit=LURE[-1],eye=EYE,
                                      bait=LURE[2],sneak=SNEAK[3]))
    for side in (-1,1):
        block(home,f"wall.{side}",(41*side,18,48),(2,36,96))
    block(home,"ceiling",(0,37,48),(80,2,96))
    block(home,"book.spine",(-15,10,44),(4,20,54),"brass")
    block(home,"book.top",(-24,15,44),(14,2,44),"deck")
    for i in range(3):
        block(home,f"book.{i}",(-33,2+4*i,44),(4,4,42),"brass")
    for i,x in enumerate((SWAT.low[0],SWAT.high[0])):
        block(home,f"danger.edge.{i}",(x,.05,44.5),(.3,.1,23),"red",False)
    block(home,"cup",(23,9,70),(12,18,12),"ice")
    # Quarryton 03. Keep a low exit to the awning and a high return to the lab.
    for i in range(4):
        block(home,f"blind.{i}",(0,19+i*4,94),(80,2,.6),"amber" if i%2 else "deck")
    home["markers"].extend([dict(key="vent",centre=(-32,27,84),forward=(-1,0,0)),
                            dict(key="awning",centre=LURE[-1],forward=(0,0,1))])
    club = space("proposal_club",dict(start=BLOCKED,flank=CLEAR,door=DOOR))
    for side in (-1,1):
        block(club,f"front.{side}",(24*side,21,90),(32,42,4),"brass")
        block(club,f"lamp.{side}",(9*side,10,87),(1,19,1),"amber",False)
    block(club,"marquee",(0,29,90),(16,22,4),"deck")
    block(club,"sign",(0,25,87),(44,12,1),"deck",False)
    block(club,"old.band",(0,27,86.4),(40,3,.1),"brass",False)
    block(club,"strike",(0,27,86.25),(42,.35,.1),"red",False)
    block(club,"paint.band",(1,22,86.4),(36,3,.1),"ice",False)
    for i in range(5):
        block(club,f"drip.{i}",(-13+6*i,20,86.4),(.3,.8+.35*(i%3),.1),"ice",False)
    # Quarryton 04. Leave the second tooth missing on the freight side.
    for i in (-2,-1,0,2):
        h = 8 if i==0 else 5
        block(club,f"crown.{i}",(i*5,31+h/2,87),(3,h,1),"amber",False)
    block(club,"hoarding",(0,14,52),(28,28,4),"steel")
    block(club,"foot",(-10,3,48),(5,6,4),"deck")
    block(club,"lift",(-24,4,40),(12,8,18),"brass")
    # Numbered root marks and floor tickets keep the silhouettes readable.
    for i,p in enumerate(LINE):
        f = (-1,0,0) if 3<=i<9 else (0,0,1)
        club["markers"].append(dict(key=f"queue.{i:02}",centre=p,forward=f))
        block(club,f"ticket.{i:02}",(p[0],.1,p[2]),(2,.2,2),"amber",False)
    for k,(x,y,z) in HOSTS.items():
        club["markers"].append(dict(key=k,centre=(x,y,z),forward=(0,0,-1)))
        block(club,k+".step",(x,1,z),(7,2,6),"deck")
        block(club,k+".edge",(x,2.1,z-2.5),(7,.2,1),"ice",False)
    for i,x in enumerate((6,16,26)):
        for j,z in enumerate((66,74)):
            if not j and i==2:
                continue
            block(club,f"post.{i}.{j}",(x,1.5,z),(1,3,1),"brass")
    block(club,"rope.inside",(11,2.5,66),(9,.4,.4),"red",False)
    for i,x in enumerate((11,21)):
        block(club,f"rope.outside.{i}",(x,2.5,74),(9,.4,.4),"red",False)
    return dict(rooms=[home,club,mitt()],sign=SIGN,proposal=True,sites=["home","club","safehouse"],swat=dict(low=SWAT.low,high=SWAT.high),
                lure=LURE,sneak=SNEAK,flank=FLANK,queue=LINE,doormen=HOSTS)


class Frontiers(unittest.TestCase):
    def test_recipes(self):
        self.assertEqual(json.loads(BAKE.with_name("Frontiers.json").read_text()),json.loads(json.dumps(payload())))
        for r,route in zip(payload()["rooms"],(LURE,FLANK)):
            for a,b in pairwise(route):
                for body in BODIES.values():
                    self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([r])))

    def test_recruits(self):
        club = payload()["rooms"][1]
        boxes = list(solids([club]))
        self.assertEqual(len(LINE),12)
        self.assertEqual(set(HOSTS),{"smitty","stiltz"})
        for a,b in combinations([*LINE,*HOSTS.values()],2):
            self.assertGreaterEqual(math.dist(a,b),4)
        for a,b in pairwise([CLEAR,*LINE,DOOR,(0,10,95)]):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
        # Two 6 U-wide doorman footprints leave the passage clear.
        for k,p in HOSTS.items():
            self.assertFalse(any(swept_hit(p,p,s,(3,4,4)) for s in boxes),k)
            self.assertFalse(any(swept_hit(p,LINE[-1],s,(0,0,0)) for s in boxes))

    def test_connections(self):
        home,club,_ = payload()["rooms"]
        for end in ((-32,27,84),(0,8,97)):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(LURE[-1],end,s,body) for s in solids([home])))
        for body in BODIES.values():
            self.assertFalse(any(swept_hit(DOOR,(0,10,95),s,body) for s in solids([club])))

    def test_safehouse(self):
        boxes = list(solids([mitt()]))
        for body in BODIES.values():
            for a,b in pairwise(THUMB):
                self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes))
            for p in MEET:
                for stop in (THUMB[2],THUMB[3]):
                    self.assertFalse(any(swept_hit(p,stop,s,body) for s in boxes))
        self.assertEqual(len(MEET),5)
        for a,b in combinations(MEET,2):
            self.assertGreater(math.dist(a,b),2)

    def test_choice(self):
        home,club,_ = payload()["rooms"]
        self.assertTrue(SWAT.contains(LURE[2],BODIES["adult"]))
        self.assertFalse(any(swept_hit(EYE,LURE[2],s,(0,0,0)) for s in solids([home])))
        for a,b in pairwise(SNEAK):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(a,b,s,body) for s in [SWAT,*solids([home])]))
        for z in range(24,65):
            self.assertTrue(any(swept_hit(EYE,(-23,7,z),s,(0,0,0)) for s in solids([home])))
        for p,blocked in ((BLOCKED,True),(CLEAR,False)):
            self.assertEqual(any(swept_hit(p,DOOR,s,(0,0,0)) for s in solids([club])),blocked)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("Frontiers",payload())
    else:
        unittest.main()
