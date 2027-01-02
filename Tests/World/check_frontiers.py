"""Two isolated proposal spaces. No actors, swat triggers or scripted encounters."""
from itertools import pairwise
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


def space(name,marks):
    r = dict(key="room.shiter."+name,origin=[0,0,0],parts=[],
             markers=[dict(key=k,centre=p,forward=(0,0,1)) for k,p in marks.items()])
    block(r,"ground",(0,-1,48),(84,2,96),"deck")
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
    block(club,"sign",(0,23,87),(24,4,1),"red",False)
    # Quarryton 04. Leave the second tooth missing on the freight side.
    for i in (-2,-1,0,2):
        h = 8 if i==0 else 5
        block(club,f"crown.{i}",(i*5,25+h/2,87),(3,h,1),"amber",False)
    block(club,"hoarding",(0,14,52),(28,28,4),"steel")
    block(club,"foot",(-10,3,48),(5,6,4),"deck")
    block(club,"lift",(-24,4,40),(12,8,18),"brass")
    return dict(rooms=[home,club],proposal=True,sites=["home","club"],swat=dict(low=SWAT.low,high=SWAT.high),
                lure=LURE,sneak=SNEAK,flank=FLANK)


class Frontiers(unittest.TestCase):
    def test_recipes(self):
        self.assertEqual(json.loads(BAKE.with_name("Frontiers.json").read_text()),json.loads(json.dumps(payload())))
        for r,route in zip(payload()["rooms"],(LURE,FLANK)):
            for a,b in pairwise(route):
                for body in BODIES.values():
                    self.assertFalse(any(swept_hit(a,b,s,body) for s in solids([r])))

    def test_connections(self):
        home,club = payload()["rooms"]
        for end in ((-32,27,84),(0,8,97)):
            for body in BODIES.values():
                self.assertFalse(any(swept_hit(LURE[-1],end,s,body) for s in solids([home])))
        for body in BODIES.values():
            self.assertFalse(any(swept_hit(DOOR,(0,10,95),s,body) for s in solids([club])))

    def test_choice(self):
        home,club = payload()["rooms"]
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
