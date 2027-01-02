"""Rebuild the ring with shared portal geometry and coalesced tunnel faces."""
from itertools import combinations,pairwise
import json
import sys
import unittest
from panel_faces import finish
from bake_escape import ORDER,WAKE,build
from bake_rooms import BAKE,centre
from check_escape import escape
from check_room_bake import solids
from headquarters import B,H,L,ROOMS,LINKS,PODS,BODIES,Box,swept_hit
from survey_shapes import joined_links,panels,write

POD = PODS["anchor.shiter.pod_05"]
CHASE = (POD[0],POD[1],POD[2]+6.5)


def combine(boxes):
    """Merge touching coplanar boxes with equal spans on the other axes."""
    while True:
        start = len(boxes)
        for i in range(3):
            def spans(b):
                return tuple((b.low[j],b.high[j]) for j in range(3) if j!=i)
            out = []
            for b in sorted(boxes,key=lambda b:(spans(b),b.low[i])):
                if out and spans(out[-1])==spans(b) and out[-1].high[i]==b.low[i]:
                    out[-1] = Box(out[-1].low,b.high)
                else:
                    out.append(b)
            boxes = out
        if len(boxes)==start:
            return boxes


def payload():
    rooms = [build(k,ROOMS,joined_links(ROOMS,LINKS)) for k in ORDER]
    for r in rooms:
        if r["key"] not in (B,H):
            continue
        duct = [p for p in r["parts"] if p["key"].startswith("duct.")]
        boxes = list(solids([dict(parts=duct)]))
        r["parts"] = [p for p in r["parts"] if p not in duct]
        panels(r,"duct",combine(boxes),"steel")
    for r in rooms:
        finish(r)
    return dict(rooms=rooms,wake=dict(anchor="anchor.shiter.pod_05",centre=WAKE,
                forward=[0,0,-1],chaseRoot=CHASE,restore="socket.staging"))


class SettledTests(unittest.TestCase):
    def test_sweep(self):
        data = payload()
        self.assertEqual(json.loads(BAKE.with_name("SettledRooms.json").read_text()),json.loads(json.dumps(data)))
        boxes = list(solids(data["rooms"]))
        for body in BODIES.values():
            for high in (False,True):
                for end in ("grass","reserve"):
                    for a,b in pairwise(escape(high,end)):
                        self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
        for a,b,body in [(WAKE,POD,(.2,.2,.2)),(POD,CHASE,BODIES["kid"]),
                         (WAKE,(WAKE[0],WAKE[1],CHASE[2]+5),(.2,.2,.2)),
                         (CHASE,(CHASE[0],CHASE[1],CHASE[2]-5),(.2,.2,.2))]:
            self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes))

    def test_seams(self):
        data = payload()
        for r,q in combinations(data["rooms"],2):
            hits = [(a,b) for a in solids([r]) for b in solids([q]) if a.intersects(b)]
            self.assertFalse(hits,(r["key"],q["key"],hits[:1]))

    def test_coverage(self):
        for k in (B,H):
            r = build(k,ROOMS,joined_links(ROOMS,LINKS))
            boxes = list(solids([dict(parts=[p for p in r["parts"] if p["key"].startswith("duct.")])]))
            merged = combine(boxes)
            self.assertLess(len(merged),len(boxes))
            for b in boxes:
                self.assertTrue(any(m.contains(b.low) and m.contains(b.high) for m in merged))
            def volume(b):
                x,y,z = (u-v for u,v in zip(b.high,b.low))
                return x*y*z
            self.assertEqual(sum(map(volume,boxes)),sum(map(volume,merged)))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("SettledRooms",payload())
    else:
        unittest.main()
