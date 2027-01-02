"""02H. The old slalom doubles as cover. The rail is a separate memory set."""
from itertools import pairwise
import json
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES, swept_hit
from survey_shapes import block, write

ENTRY = [(46,23,-4),(46,23,10),(19,11,24),(19,9,42),(19,7.5,57)]
COURSE = [(46,13,17),(46,13,39),(46,25,65),(46,25,85),(67,19,90),
          (74,13,73),(74,13,33),(63,13,17),(46,13,17)]
DODGE = [ENTRY[-1],(31,11,51),(46,17,49),COURSE[2]]
INTRUDER = [(19,17,117),(19,17,102),(19,8,85),(19,7.5,63)]
ESCAPE = [COURSE[3],(19,10,94),(19,8,74),(30,11,61),(30,11,22),ENTRY[1],ENTRY[0]]
EYES = [(43,-9,28.5),(49,-9,28.5)]
MOTHS = [[(x,17,117),(x,17,108),(x,21.7,110)] for x in (17.75,20.25)]
SPIDER = [(3,5,64),(13,5,64),(16,6,60)]
VIEW = (46,25,8)
FOCUS = (46,12,58)


def build():
    r = dict(key="room.shiter.study_attic",origin=(46,23,56),parts=[],markers=[])
    def add(*args):
        block(r,*args)
    def mark(name,p,f=(0,0,1)):
        r["markers"].append(dict(key=name,centre=p,forward=f))
    add("boards",(46,-1,56),(92,2,112),"brass")
    for i in range(1,6):
        add(f"seam.{i}",(16*i,.04,56),(.4,.08,112),"deck",False)
    # Stepped roof leaves a clear central ridge above the loops.
    for i,x in enumerate((3,13,79,89)):
        h = 26 if i in (0,3) else 36
        add(f"eave.{i}",(x,h+1,56),(6 if h==26 else 14,2,112),"deck")
    for i,x in enumerate((5,87)):
        add(f"riser.low.{i}",(x,33,56),(2,10,112),"deck")
    for i,x in enumerate((19,73)):
        add(f"riser.high.{i}",(x,43,56),(2,10,112),"deck")
    add("ridge",(46,47,56),(52,2,112),"deck")
    for i,x in enumerate((-1,93)):
        add(f"side.{i}",(x,14,56),(2,28,112),"brass")
    # Front tear and one broken rear louvre.
    for i,(x,y,z) in enumerate(((46,23,-1),(19,17,113))):
        a,b = x-8,x+8
        add(f"left.{i}",(a/2,23,z),(a,46,2),"steel")
        add(f"right.{i}",((92+b)/2,23,z),(92-b,46,2),"steel")
        add(f"sill.{i}",(x,(y-7)/2,z),(16,y-7,2),"brass")
        add(f"head.{i}",(x,(53+y)/2,z),(16,39-y,2),"brass")
    add("patch",(18,.6,50),(19,1.2,30),"deck")
    add("bed",(19,2,57),(10,1.6,12),"ice")
    add("pillow",(19,3.4,61),(8,1.2,3),"steel")
    add("button",(18,2.1,42),(9,1.8,9),"amber")
    for i in (-1,1):
        add(f"hole.{i}",(18+2*i,3.1,42),(1,.2,1),"deck",False)
    for i,(x,y,z) in enumerate(COURSE[1:3]):
        for j,u in enumerate((x-10,x+10)):
            add(f"spool.{i}.{j}",(u,2,z),(6,4,6),"red")
            add(f"wire.{i}.{j}",(u,2+(y+7)/2,z),(1,y+3,1),"steel")
        for j,v in enumerate((y-7,y+7)):
            add(f"bar.{i}.{j}",(x,v,z),(19,1,1),"amber")
    add("pin",(32,8,79),(2,16,2),"brass")
    add("yarn",(15.5,15,79),(31,1,1),"red")
    add("string",(46,38,98),(1,16,1),"steel")
    add("cork",(46,26,98),(8,8,8),"brass")
    # Only the near edge of the storage pile fits in this pocket of the loft.
    # Three cookbooks project over a recess behind the patch.
    add("book.support",(4,4,39),(8,8,36),"deck")
    add("book.end",(4,4,70),(8,8,3),"deck")
    for i,tint in enumerate(("red","steel","brass")):
        add(f"book.pages.{i}",(5,10+5*i,46),(10,4,52),"steel" if i!=1 else "brass")
        add(f"book.cover.{i}",(5.25,12.5+5*i,46),(10.5,1,54),tint)
        add(f"book.label.{i}",(10.1,10+5*i,32),(.2,2,14),"deck",False)
    # The family eats around the button. A cup and two seats show their scale.
    for i,z in enumerate((36,48)):
        add(f"seat.{i}",(18,1.8,z),(2,1.2,2),"brass")
    add("cup",(18,3.6,45),(1.1,1.2,1.1),"ice")
    for i,x in enumerate((20,45,70)):
        add(f"album.{i}",(x,2.5,105),(24,5,12),"deck")
        add(f"print.{i}",(x,5.15,105),(16,.3,9),"steel",False)
        add(f"photo.{i}",(x,5.35,105),(13,.1,6),"brass",False)
    # Rocker, legs and muzzle read in silhouette on the right of the lap.
    add("horse.runner",(86,1,56),(8,2,54),"brass")
    for i,z in enumerate((25,87)):
        add(f"horse.tip.{i}",(86,2,z),(8,4,8),"brass")
    for i,z in enumerate((35,70)):
        add(f"horse.leg.{i}",(86,10,z),(6,16,5),"brass")
    add("horse.body",(86,21,54),(10,6,50),"brass")
    add("horse.saddle",(86,25,54),(11,2,22),"red")
    add("horse.neck",(82,28,74),(6,8,7),"brass")
    add("horse.nose",(82,30,82),(6,4,9),"brass")
    add("horse.eye",(78.7,30,75),(.6,1.6,1.6),"deck",False)
    # A wool sleeve hangs over two toys. Baubles have a stepped glass profile.
    for i,x in enumerate((63,73)):
        add(f"toy.{i}",(x,4,8),(8,8,8),"red" if i else "amber")
        add(f"toy.dot.{i}",(x,8.5,8),(4,1,4),"brass")
    for i in range(3):
        add(f"jumper.{i}",(68,10.5+3*i,8),(26,3,10),"steel" if i==1 else "deck")
    add("sleeve",(53,12,8),(4,13,10),"steel")
    for i,(x,z) in enumerate(((12,10),(59,92))):
        add(f"bauble.{i}.middle",(x,6,z),(12,8,12),"red")
        for j,y in enumerate((1,11)):
            add(f"bauble.{i}.end.{j}",(x,y,z),(8,2,8),"red")
        add(f"bauble.{i}.cap",(x,13,z),(4,2,4),"amber")
    # Keep the lower louvre open for both moths. The only moonlit slit is above it.
    add("shade.lower",(19,20.85,113),(16,.7,2),"deck")
    add("shade.upper",(19,23.6,113),(16,.8,2),"deck")
    for i,x in enumerate((13.85,24.15)):
        add(f"shade.side.{i}",(x,22.2,113),(5.7,2,2),"deck")
    for i,path in enumerate(MOTHS):
        for j,at in enumerate(path):
            mark(f"moth.{i}.{j}",at,(0,0,-1))
    for i,at in enumerate(SPIDER):
        mark(f"spider.{i}",at,(1,0,0))
    # Separate cutaway under the floor. The sightlines end at the table.
    add("curtain.rail",(46,-12,27),(76,3,4),"brass")
    for i,x in enumerate((26,66)):
        add(f"pleat.{i}",(x,-35,29),(18,46,2),"deck")
    add("table",(46,-71,86),(90,4,46),"brass")
    add("notebook",(25,-68,84),(32,2,34),"ice")
    add("badge",(68,-68,84),(16,2,22),"steel")
    for label,path in (("arrival",ENTRY),("lap",COURSE),("evade",DODGE),
                       ("intruder",INTRUDER),("out",ESCAPE)):
        for i,p in enumerate(path):
            mark(f"{label}.{i}",p,(0,0,-1) if label in ("intruder","out") else (0,0,1))
    mark("mother",(12,8,42),(1,0,0))
    mark("sleep",ENTRY[-1])
    mark("listen.kid",EYES[0])
    mark("listen.dad",EYES[1])
    return r


class Attic(unittest.TestCase):
    def test_bake(self):
        r = build()
        self.assertEqual(json.loads(BAKE.with_name("AtticStudy.json").read_text()),
                         json.loads(json.dumps(dict(rooms=[r]))))
        for k in ("parts","markers"):
            self.assertEqual(len(set(o["key"] for o in r[k])),len(r[k]))
        for m in r["markers"]:
            self.assertFalse(any(swept_hit(m["centre"],m["centre"],s,BODIES["adult"])
                                 for s in solids([r])),m["key"])

    def test_routes(self):
        r = build()
        for route in (ENTRY,COURSE,DODGE,INTRUDER,ESCAPE):
            for a,b in pairwise(route):
                for body in (*BODIES.values(),(3,3,3)):
                    for s in solids([r]):
                        self.assertFalse(swept_hit(a,b,s,body),(a,b,body,s))

    def test_ambush(self):
        boxes = list(solids([build()]))
        for path,r in ((MOTHS[0],1.3),(MOTHS[1],1.3),(SPIDER,1)):
            for a,b in pairwise(path):
                for s in boxes:
                    self.assertFalse(swept_hit(a,b,s,(r,r,r)),(a,b,s))
        # #189 wing proxy width 2.55 and height 2.56. The silhouettes overlap.
        left,right = (path[-1] for path in MOTHS)
        self.assertLess(right[0]-left[0],2.55)
        eye = ENTRY[-1]
        for x in (16.7,21.3):
            for y in (21.2,23.2):
                t = (left[2]-eye[2])/(112-eye[2])
                u,v = [a+t*(b-a) for a,b in zip(eye,(x,y))]
                self.assertTrue(left[0]-1.275<=u<=right[0]+1.275)
                self.assertLessEqual(abs(v-left[1]),1.28)
        self.assertFalse(any(swept_hit(eye,(19,22.2,114),s,(0,0,0)) for s in boxes))
        self.assertTrue(any(swept_hit(SPIDER[0],VIEW,s,(0,0,0)) for s in boxes))

    def test_views(self):
        for a,b in [(VIEW,FOCUS),*( (eye,(x,-66,84)) for eye in EYES for x in (25,68))]:
            for s in solids([build()]):
                self.assertFalse(swept_hit(a,b,s,(.2,.2,.2)),(a,b,s))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("AtticStudy",dict(rooms=[build()]))
    else:
        unittest.main()
