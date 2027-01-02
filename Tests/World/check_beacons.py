"""Noncolliding wayfinding above the six atrium doors."""
import json
import sys
import unittest
from bake_rooms import BAKE,build
from check_room_bake import solids
from headquarters import A,ROOMS,LINKS,swept_hit
from survey_shapes import block,write

# local horizontal offset, lift above lintel, width, height
SIGNS = {
    "arrival":[(-3,2,3,1),(0,1,3,2),(3,2,3,1)],
    "quarters":[(0,1,7,1),(0,3,7,1),(-3,2,1,1)],
    "practice":[(-3,1,1.5,2),(0,2,1.5,4),(3,3,1.5,6)],
    "battery":[(0,2,7,3),(4,2,1,1.5)],
    "watch":[(-3,2,1,4),(3,2,1,4),(0,4,5,1),(0,1,1,2)],
    "lab":[(i*2,2,1,4 if i!=2 else 6) for i in range(-2,3)],
}


def payload():
    hub = build(A)
    out = dict(key="room.shiter.atrium_signs",origin=hub["origin"],parts=[],markers=[])
    for m in hub["markers"]:
        k = m["key"]
        if k not in SIGNS:
            continue
        x,y,z = m["centre"]
        u,_,v = m["forward"]
        base = y+LINKS[k].height/2+1.6
        out["markers"].append(dict(key="sign."+k,centre=(x-u*.5,base,z-v*.5),forward=(-u,0,-v)))
        for i,(offset,lift,w,h) in enumerate(SIGNS[k]):
            pos = (x-u*.4+v*offset,base+lift,z-v*.4-u*offset)
            size = (.15,h,w) if u else (w,h,.15)
            tint = "amber" if k in ("arrival","battery","practice") or (k=="lab" and i==4) else "ice"
            block(out,k+"."+str(i),pos,size,tint,False)
    return dict(rooms=[out])


class Signs(unittest.TestCase):
    def test_silhouettes(self):
        r = payload()["rooms"][0]
        self.assertEqual(json.loads(BAKE.with_name("Beacons.json").read_text()),json.loads(json.dumps(payload())))
        self.assertEqual(len(r["markers"]),6)
        self.assertEqual(len(set(map(tuple,SIGNS.values()))),6)
        self.assertFalse(list(solids([r])))
        boxes = list(solids([build(A)]))
        for m in r["markers"]:
            k = m["key"][5:]
            parts = [p for p in r["parts"] if p["key"].startswith(k+".")]
            for p in parts:
                for sign in (-1,1):
                    self.assertTrue(ROOMS[A].contains(tuple(c+sign*s/2 for c,s in zip(p["centre"],p["size"]))))
            # Cross-hall hover 36 units back or less on the short axis.
            eye = tuple(c+34*d for c,d in zip(m["centre"],m["forward"]))
            self.assertTrue(ROOMS[A].contains(eye))
            for p in parts:
                self.assertFalse(any(swept_hit(eye,p["centre"],b,(0,0,0)) for b in boxes),k)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("Beacons",payload())
    else:
        unittest.main()
