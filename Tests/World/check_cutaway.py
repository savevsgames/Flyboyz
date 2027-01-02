"""Ladybug views in the western corner of the existing works."""
import json
import math
import sys
import unittest
from itertools import pairwise, product
from pathlib import Path
from xml.etree import ElementTree
from bake_rooms import BAKE
from check_january import world, ROUTES, payload as january
from check_room_bake import solids
from headquarters import BODIES, swept_hit
from survey_shapes import block, write

NAME = "CutawayStudy"
SHEET = Path(__file__).resolve().parents[2]/"docs/World/Cutaway.svg"
CAST = {"mantis":(30,16,141), "longlegs":(40,16,141),
        "smitty":(23,15,138), "stiltz":(35,16,136)}
TESTS = {"test."+str(i):(x,15,134) for i,x in enumerate((44,48,52))}
# Negative Z toward the rear faces of the same cups seen later from the aisle.
SHOTS = {"wide":((36,19,162),55,tuple(CAST)+tuple(TESTS)),
         "close":((48,16,148),51,tuple(TESTS))}


def build():
    data = january()
    r = next(room for room in data["rooms"] if room["key"]=="room.shiter.study_ranks")
    def mark(key,p,face=(0,0,1)):
        r["markers"].append(dict(key=key,centre=world(p),forward=face))
    def add(key,p,size,tint):
        block(r,key,world(p),size,tint)
    add("dais",(35,6,141),(16,12,8),"deck")
    add("edge",(35,11.5,145.25),(16,1,.5),"brass")
    # Three thumbnail-sized inspection ledges, touching the wall of cup.1.
    add("ledge",(48,13,134),(13,1,4),"brass")
    for i,x in enumerate((44,48,52)):
        add(f"seat.{i}",(x,13.75,134),(2,.5,2),"ice")
        add(f"flag.{i}",(x,15.5,132.25),(1,2,.5),"amber" if i==2 else "steel")
    for k,v in {**CAST,**TESTS}.items():
        mark(k,v)
    cameras = []
    for k,(p,fov,_) in SHOTS.items():
        mark("spy."+k,p,(0,0,-1))
        cameras.append(dict(key=k,eye=world(p),lookAt=world((p[0],p[1],141 if k=="wide" else 134)),verticalFov=fov))
    return dict(rooms=[r],cameras=cameras)


def sheet():
    data = build()
    room = data["rooms"][0]
    out = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 480 850" width="480" height="850">',
           '<title>Infusion corner • plan and elevation</title>',
           '<rect width="480" height="850" fill="#101d2c"/>',
           '<g fill="#f2f7ff" font-family="DejaVu Sans,sans-serif">']
    def label(x,y,t,size=15,color="#f2f7ff"):
        out.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{color}">{t}</text>')
    mint = "#6df6c7"
    label(24,35,"FLYBOYZ    /    05    •    ATLAS",15,mint)
    label(24,76,"The ladybug’s view",30)
    label(24,110,"1   Report",18,mint)
    label(246,110,"2   Test flies",18,mint)
    ink = dict(deck="#4d6882",steel="#7f9aab",brass="#d48e50",ice="#94d9ed",red="#f37562",amber="#ffbb58")
    for u,v,x0,y0,top,title in [(0,2,10,116,165,"PLAN   /   +X right   +Z up"),(2,1,114,0,516,"SIDE   /   +Z right   +Y up")]:
        label(24,top-10,title)
        def pos(p):
            return 46+(p[u]-x0)*6,top+312-(p[v]-y0)*6
        out.append(f'<rect x="20" y="{top}" width="440" height="326" fill="#192d41"/>')
        for part in room["parts"]:
            a,b,c = part["centre"]
            # Crop to the two western bays, behind the first tank.
            if not (20<=a<=59 and 238<=c<=286):
                continue
            x,y = pos((a-3,b,c-124))
            w,h = part["size"][u]*6,part["size"][v]*6
            out.append(f'<rect x="{x-w/2}" y="{y-h/2}" width="{w}" height="{h}" fill="{ink[part["tint"]]}" fill-opacity=".78" stroke="#101d2c"/>')
        for k,p in {**CAST,**TESTS}.items():
            x,y = pos(p)
            out.append(f'<circle cx="{x}" cy="{y}" r="4" fill="#ffba67" stroke="#101d2c"/>')
        for i,(p,fov,_) in enumerate(SHOTS.values(),1):
            x,y = pos(p)
            target = (p[0],p[1],141 if i==1 else 134)
            a,b = pos(target)
            out.append(f'<path d="M{x} {y} L{a} {b}" stroke="{mint}" stroke-width="2" stroke-dasharray="5 3"/>')
            out.append(f'<circle cx="{x}" cy="{y}" r="10" fill="{mint}"/>')
            label(x-4,y+5,i,14,"#101d2c")
        out.append(f'<path d="M384 {top+28}h60" stroke="#fff" stroke-width="3"/>')
        label(395,top+47,"10 U",13)
    return "\n".join(out+["</g></svg>",""])


class Cutaway(unittest.TestCase):
    def test_data(self):
        data = build()
        self.assertEqual(json.loads(BAKE.with_name(NAME+".json").read_text()),json.loads(json.dumps(data)))
        r = data["rooms"][0]
        original = next(x for x in json.loads(BAKE.with_name("JanuarySites.json").read_text())["rooms"] if x["key"]==r["key"])
        for k in ("parts","markers"):
            self.assertEqual(len(r[k]),len(set(x["key"] for x in r[k])))
            self.assertEqual(json.loads(json.dumps(r[k][:len(original[k])])),original[k])
        self.assertEqual(sheet(),SHEET.read_text(encoding="utf8"))
        ElementTree.fromstring(sheet())

    def test_framing(self):
        r = build()["rooms"][0]
        boxes = list(solids([r]))
        people = {**CAST,**TESTS}
        for k,(p,fov,subjects) in SHOTS.items():
            eye = world(p)
            self.assertFalse(any(swept_hit(eye,eye,s,(.6,.6,.6)) for s in boxes))
            for key in subjects:
                # Reserve small test-fly envelopes and larger blocking volumes for principals.
                extent = (.5,.8,.5) if key in TESTS else (1.4,2.5,1.4)
                for offset in product(*[(-d,d) for d in extent]):
                    point = world(tuple(a+b for a,b in zip(people[key],offset)))
                    half = (eye[2]-point[2])*math.tan(math.radians(fov/2))
                    self.assertLess(abs(eye[1]-point[1]),half*.92,(k,key))
                    self.assertLess(abs(eye[0]-point[0]),half*.92*16/9,(k,key))
                    for s in boxes:
                        self.assertFalse(swept_hit(eye,point,s,(0,0,0)),(k,key,s))

    def test_escape(self):
        r = build()["rooms"][0]
        for a,b in pairwise(ROUTES["ranks"]):
            for body in BODIES.values():
                for s in solids([r]):
                    self.assertFalse(swept_hit(world(a),world(b),s,body))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(NAME,build())
        SHEET.write_text(sheet(),encoding="utf8")
    else:
        unittest.main()
