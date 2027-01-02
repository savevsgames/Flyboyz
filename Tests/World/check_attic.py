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

    def test_views(self):
        for a,b in [(VIEW,FOCUS),*( (eye,(x,-66,84)) for eye in EYES for x in (25,68))]:
            for s in solids([build()]):
                self.assertFalse(swept_hit(a,b,s,(.2,.2,.2)),(a,b,s))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("AtticStudy",dict(rooms=[build()]))
    else:
        unittest.main()
