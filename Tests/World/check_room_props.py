"""Author original shapes inside the visual proxies of #107. No collider data."""
import json
import sys
import unittest
from check_panels import read
from pathlib import Path
from survey_shapes import write

CODES = dict(hangar="H1",atrium="A1",barracks="B1",training="T1",
             engineering="E1",i8_command="C1",serum_lab="L1")
STATES = ("Opening","Settled")


def dress(room):
    suffix = room["key"].split(".")[-1]
    parts = {p["key"]:p for p in room["parts"]}
    groups = []

    def group(key):
        groups.append(dict(host=key,centre=parts[key]["centre"],size=parts[key]["size"],pieces=[]))

    def put(name,tint,pos,size,axis="box"):
        groups[-1]["pieces"].append(dict(key=name,tint=tint,centre=pos,size=size,axis=axis))

    if suffix=="hangar":
        group("arrival_pad")
        put("apron","deck",(0,-.08,0),(8,.84,8))
        put("lip","steel",(0,.36,0),(8,.12,8),"y")
        put("recess","deck",(0,.44,0),(7.48,.08,7.48),"y")
        for i in (-1,0,1):
            put(f"stamp.{i}","amber",(i*1.2,.49,0),(.55,.02,3.2-abs(i)))
    elif suffix=="atrium":
        group("watch")
        put("case","brass",(0,0,0),(6,6,1.76),"z")
        for face in (-1,1):
            put(f"bezel.{face}","steel",(0,0,.935*face),(5.85,5.85,.11),"z")
            put(f"chip.{face}","deck",(2.81*face,0,.995*face),(.32,.42,.01))
        for face in (-1,1):
            group(f"dial.{face}")
            put("face","deck",(0,0,0),(5.4,5.4,.04),"z")
            for i in (-1,1):
                put(f"tick.{i}","ice",(0,2.38*i,.0225*face),(.16,.36,.005))
                put(f"mark.{i}","amber",(2.38*i,0,.0225*face),(.36,.16,.005))
    elif suffix=="barracks":
        for i in range(4):
            group(f"locker.{i}")
            tipped = parts[f"locker.{i}"]["size"][1]==4
            def tray(name,tint,p,s):
                x,y,z = p
                a,b,c = s
                put(name,tint,(x,-z,y) if tipped else p,(a,c,b) if tipped else s)
            tray("paper","brass",(0,0,.14),(6,8,3.72))
            for sign in (-1,1):
                tray(f"fold.{sign}","steel",(2.83*sign,0,-1.86),(.34,8,.28))
            for j,y in enumerate((-3.8,0,3.8)):
                tray(f"edge.{j}","amber",(0,y,-1.86),(5.32,.28,.28))
    elif suffix=="training":
        group("sparring")
        put("wood","brass",(0,0,.03),(24,12,.14))
        for i in range(-11,12):
            h = 1.65 if i%5==0 else .78
            put(f"division.{i}","deck",(i,6-h/2,-.07),(.15,h,.06))
    elif suffix=="engineering":
        group("cell")
        put("wrap","deck",(-.3825,0,0),(6.625,2.23,2.23),"x")
        put("button","brass",(3.72,0,0),(.32,1.12,1.12),"x")
        for i,x in enumerate((-3.79,3.45)):
            put(f"end.{i}","steel",(x,0,0),(.19,2.23,2.23),"x")
        put("band","amber",(3.1425,0,0),(.425,2.23,2.23),"x")
    elif suffix=="i8_command":
        group("map.base")
        put("pedestal","deck",(0,-.45,0),(10,3.1,8),"y")
        put("rim","brass",(0,1.46,0),(12,.72,10),"y")
        put("lid","steel",(0,1.91,0),(11.5,.18,9.5),"y")
        # Existing lake/crater remain above the lid and the eight stations stay put.
    elif suffix=="serum_lab":
        for i in range(1,6):
            tint = "amber" if i==5 else "ice"
            for end in ("base","cap"):
                group(f"anchor.shiter.pod_{i:02}."+end)
                sign = 1 if end=="cap" else -1
                put("rim","brass",(0,-.24*sign,0),(3,.32,3),"y")
                put("glass",tint,(0,.08*sign,0),(2.84,.32,2.84),"y")
                put("seal","deck",(0,.32*sign,0),(2.36,.16,2.36),"y")
    return dict(key=room["key"],code=CODES[suffix],groups=groups)


def payload():
    return dict(sets=[dict(state=s,rooms=[dress(r) for r in read("Joined"+s+"Rooms")["rooms"]])
                      for s in STATES])


class RoomProps(unittest.TestCase):
    def test_bake(self):
        self.assertEqual(read("RoomProps"),json.loads(json.dumps(payload())))
        for level in payload()["sets"]:
            self.assertEqual(sorted(r["code"] for r in level["rooms"]),sorted(CODES.values()))
            for r in level["rooms"]:
                groups = r["groups"]
                self.assertTrue(groups)
                self.assertEqual(len(groups),len({g["host"] for g in groups}))
                for g in groups:
                    self.assertEqual(len(g["pieces"]),len({p["key"] for p in g["pieces"]}))
                    for p in g["pieces"]:
                        self.assertIn(p["axis"],("box","x","y","z"))
                        self.assertIn(p["tint"],("brass","deck","amber","ice","steel"))
                        for pos,size,bound in zip(p["centre"],p["size"],g["size"]):
                            self.assertGreater(size,0)
                            self.assertLessEqual(abs(pos)+size/2,bound/2+1e-6,(r["code"],p["key"]))

    def test_manifest(self):
        register = (Path(__file__).resolve().parents[2]/"docs/Assets.md").read_text(encoding="utf8")
        for suffix,code in CODES.items():
            rows = [row for row in register.splitlines() if row.startswith("| P3-PROP-"+code+" |")]
            self.assertEqual(len(rows),1)
            for state in STATES:
                self.assertIn("Dressed"+state+"_"+suffix,rows[0])
        for level in payload()["sets"]:
            groups = [g for r in level["rooms"] for g in r["groups"]]
            self.assertEqual(len(groups),21)
            self.assertEqual(sum(len(g["pieces"]) for g in groups),107)

    def test_state(self):
        before,after = [{r["code"]:r["groups"] for r in level["rooms"]} for level in payload()["sets"]]
        for key in ("H1","T1","L1","E1","C1"):
            self.assertEqual(before[key],after[key])
        self.assertEqual(after["A1"][0]["centre"],[-7,-84,-5])
        self.assertEqual(after["B1"][0]["size"],[6,4,8])
        self.assertEqual(len(before["L1"]),10)
        for g in before["L1"]:
            self.assertEqual(g["pieces"][1]["tint"],"amber" if "05." in g["host"] else "ice")


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("RoomProps",payload())
    else:
        unittest.main()
