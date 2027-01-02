"""Second pass, visual only. One independent overlay per room and state."""
import json
import unittest
import sys
from pathlib import Path
from check_panels import read
from check_room_props import STATES,CODES
from check_room_bake import solids
from headquarters import Box,swept_hit
from damage_survey import PIECES
from survey_shapes import write


def trim(r):
    suffix = r["key"].split(".")[-1]
    parts = {p["key"]:p for p in r["parts"]}
    groups = []

    def group(key,at=None):
        groups.append(dict(host=key,centre=parts[key]["centre"] if at is None else at,pieces=[]))

    def put(name,tint,pos,size,axis="box"):
        groups[-1]["pieces"].append(dict(key=name,tint=tint,centre=pos,size=size,axis=axis))

    if suffix=="hangar":
        # The intact hoist is only a survey volume. Hang the staple from the roof.
        low = PIECES["hoist"].start.low
        x,y,z = parts.get("wreck.hoist",dict(centre=(low[0]+3,low[1]+4.5,low[2]+5)))["centre"]
        group("hook",(x-3.1,y,z))
        length = -53-y-.55
        put("wire","steel",(0,.55+length/2,-.875),(.11,length,.11),"y")
        put("shank","brass",(0,0,-.875),(.15,1.1,.15))
        put("bend","brass",(0,-.475,0),(.15,.15,1.9))
        put("tip","amber",(0,-.15,.875),(.15,.8,.15))
    elif suffix=="atrium":
        for side in (-1,1):
            key = f"cable.{side}"
            group(key)
            length = parts[key]["size"][1]
            for i in range(3):
                put(f"braid.{i}","deck" if i==1 else "brass",((i-1)*.065,0,.07),(.055,length,.055),"y")
                if "wreck.roof" in parts:
                    put(f"strand.{i}","amber",((i-1)*.09,-length/2-.15*(i+1),.07),
                        (.04,.3*(i+1),.04),"y")
    elif suffix=="barracks":
        for i in range(4):
            for j in range(2):
                key = f"berth.{i}.{j}"
                group(key)
                up = parts[key]["size"][1]<1
                for n,(dx,w,d) in enumerate(((0,2.6,.66),(-.8,.14,.7),(.8,.14,.7))):
                    pos = (dx-.7,.44,-.42) if up else (dx-.7,-.42,-.44)
                    put(f"roll.{n}","steel" if n==0 else "brass",pos,(w,d,d),"x")
    elif suffix=="training":
        for side in (-1,1):
            x,y,z = parts["sparring"]["centre"]
            group(f"spool.{side}",(x+side*10,y-4,z-.1))
            for i,(d,depth) in enumerate(((2.2,.12),(1.55,.14),(.54,.09))):
                put(f"disc.{i}",("steel","amber","deck")[i],(0,0,(-.06,-.19,-.305)[i]),(d,d,depth),"z")
    elif suffix=="engineering":
        x,y,z = parts["isolation"]["centre"]
        group("contact",(x,y+.28,z))
        put("crossbar","brass",(0,0,.48),(2.4,.5,.24))
        for side in (-1,1):
            put(f"prong.{side}","brass",(side*1.08,0,-.12),(.24,.5,.96))
    elif suffix=="i8_command":
        for i in range(8):
            key = f"station.{i}"
            group(key)
            tipped = parts[key]["size"][1]==2
            # After a fall, a plunger faces west rather than through the floor.
            if tipped:
                put("key","steel",(-1.725,0,0),(.45,1.6,1.2))
            else:
                put("key","steel",(0,1.725,0),(1.6,.45,1.2))
            for bit in range(3):
                pos = (-1.97,(bit-1)*.4,0) if tipped else ((bit-1)*.4,1.97,0)
                size = (.04,.2,.55) if tipped else (.2,.04,.55)
                put(f"notch.{bit}","ice" if i & (1<<bit) else "deck",pos,size)
    else:
        for i in range(1,6):
            group(f"anchor.shiter.pod_{i:02}.rail.1")
            put("strip","steel",(0,0,1.37),(.16,2.8,.04))
            for j in range(7):
                put(f"mark.{j}","amber" if i==5 else "ice",(0,(j-3)*.4,1.4),
                    (.15 if j%2==0 else .08,.045,.02))
    return dict(key=r["key"],code=CODES[suffix][0]+"2",groups=groups)


def payload():
    return dict(sets=[dict(state=s,rooms=[trim(r) for r in read("Joined"+s+"Rooms")["rooms"]])
                      for s in STATES])


class Trim(unittest.TestCase):
    def test_register(self):
        self.assertEqual(read("RoomTrim"),json.loads(json.dumps(payload())))
        register = (Path(__file__).resolve().parents[2]/"docs/Assets.md").read_text(encoding="utf8")
        for level in payload()["sets"]:
            self.assertEqual({r["code"] for r in level["rooms"]},{c[0]+"2" for c in CODES.values()})
            for r in level["rooms"]:
                self.assertEqual(register.count("| P3-PROP-"+r["code"]+" |"),1)
                self.assertEqual(len({g["host"] for g in r["groups"]}),len(r["groups"]))
                for g in r["groups"]:
                    self.assertEqual(len({p["key"] for p in g["pieces"]}),len(g["pieces"]))
                    for p in g["pieces"]:
                        self.assertNotIn("solid",p)
                        self.assertGreater(min(p["size"]),0)
                        self.assertIn(p["axis"],("x","y","z","box"))

    def test_clear_views(self):
        for level in payload()["sets"]:
            for room in level["rooms"]:
                for g in room["groups"]:
                    for p in g["pieces"]:
                        c = [x+d for x,d in zip(g["centre"],p["centre"])]
                        b = Box(tuple(x-v/2 for x,v in zip(c,p["size"])),
                                tuple(x+v/2 for x,v in zip(c,p["size"])))
                        for x in (-5.5,-1,3.5,8,12.5):
                            self.assertFalse(b.intersects(Box((x-1.2,-119.2,-61.2),(x+1.2,-115.8,-58))))
                        self.assertFalse(swept_hit((12.5,-117,-55),(12.5,-117,-60),b,(.2,.2,.2)))
                        self.assertFalse(swept_hit((11,-113,-49),(12.5,-115.4,-58.5),b,(.2,.2,.2)))

    def test_damage(self):
        a,b = [{r["code"]:r["groups"] for r in s["rooms"]} for s in payload()["sets"]]
        self.assertEqual(a["H2"][0]["centre"][1]-b["H2"][0]["centre"][1],9)
        self.assertEqual(len(b["A2"][0]["pieces"]),6)
        self.assertNotEqual(a["B2"][0],b["B2"][0])
        self.assertNotEqual(a["C2"][3],b["C2"][3])


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("RoomTrim",payload())
    else:
        unittest.main()
