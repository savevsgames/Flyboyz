"""One intact headquarters, with mission authoring data for Astra."""
from itertools import combinations,pairwise
import json
import sys
import unittest
from panel_faces import finish
import bake_branches
import bake_rescue
import bake_rooms
from bake_rooms import BAKE, WALL, gallery
from check_room_bake import solids
from headquarters import A,B,C,E,H,L,T,LINKS,ROOMS,PODS,BODIES,Box,shell,swept_hit
from survey_shapes import panels,skin,write,joined_links

ORDER = (H,A,B,T,E,C,L)
MOUTH = (36,-14,0)
POINTS = dict(arrival=(31,-14,0),scan=(5,-14,0),briefing=(54,-97.22,11),
              training_entry=(20,-76,43),training_wait=(25,-76,46),
              ceremony=(12.5,-117,-55),seal=(12.5,-117,-58),kid_wait=(15,-117,-55))
PREFIX = "anchor.shiter."


def intake(bounds):
    # The park owns the wet tank wall. Start its dry sleeve on the inside face.
    end = bounds[H].low[0]-WALL
    # Give a late turn 4 U of runout. Keep straight pipe and wall penetrations at 4 across.
    pockets = [Box(tuple(v-4 for v in p),tuple(v+4 for v in p))
               for p in LINKS["intake"].points[2:-1]]
    return skin(pockets+[Box((-90,-16,-2),(MOUTH[0],-12,2)),Box((0,-18,-4),(10,-10,4)),
                 Box((-90,-16,-2),(-86,-12,20)),Box((-90,-66,16),(-86,-12,20)),
                 Box((-90,-66,16),(end,-62,20))],{(0,1,MOUTH[0]),(0,1,end)})


def build(k,bounds=ROOMS):
    if k in (B,C,T):
        return bake_branches.build(k,bounds,joined_links(bounds,LINKS))
    if k in (H,A):
        r = bake_rooms.build(k,bounds)
        if k==H:
            panels(r,"intake",intake(bounds))
        return r
    r = bake_rescue.build(k,bounds)
    r["parts"] = [p for p in r["parts"] if not p["key"].startswith(("shell.","bay.","rise.","leaf.","fork."))]
    r["markers"] = [m for m in r["markers"] if m["key"].startswith(("anchor.","battery")) or m["key"]=="light"]
    panels(r,"shell",shell(k,"intact",bounds),"steel")
    route = "battery" if k==E else "lab"
    panels(r,route,gallery(bounds,LINKS,route))
    if k==L:
        r["markers"].append(dict(key="lab",centre=(4,-109,bounds[L].high[2]),forward=(0,0,1)))
    return r


def payload(bounds=ROOMS):
    rooms = [build(k,bounds) for k in ORDER]
    placements = [dict(key=PREFIX+k,centre=p,forward=d) for (k,p),d in zip(POINTS.items(),
                  [(-1,0,0),(-1,0,0),(0,0,1),(0,0,1),(-1,0,0),(0,0,-1),(0,0,-1),(-1,0,0)])]
    placements += [dict(key=k,centre=p,forward=(0,0,1)) for k,p in PODS.items()]
    # Brief at the south end of the table, feet on the deck.
    triggers = []
    for k,half in dict(arrival=(2,2,2),scan=(2,3,3),briefing=(2,1,1),training=(7,6,7),
                       ceremony=(1,1,1),seal=(1,1,1)).items():
        p = POINTS[k] if k!="training" else rooms[3]["origin"]
        triggers.append(dict(key="event.opening."+k,low=[a-b for a,b in zip(p,half)],
                             high=[a+b for a,b in zip(p,half)]))
    for row,owner in zip(placements,(H,H,C,T,T,L,L,L)):
        rooms[ORDER.index(owner)]["markers"].append(row)
    for r in rooms:
        finish(r)
    return dict(rooms=rooms,placements=placements,triggers=triggers)


def route():
    def leg(name):
        return joined_links(ROOMS,LINKS)[name].points
    return (MOUTH,POINTS["arrival"],*leg("intake")[1:],(-54,-66,10),*leg("arrival"),
            *leg("quarters"),(-47,-81,49),*leg("quarters")[::-1],
            *leg("battery"),(50,-95,-16),*leg("battery")[::-1],
            *leg("watch"),(46,-92,12),POINTS["briefing"],(46,-92,12),*leg("watch")[::-1],
            *leg("practice"),(6,-78,53),*leg("practice")[::-1],
            *leg("lab"),POINTS["ceremony"],POINTS["seal"],list(PODS.values())[-1])


class OpeningTests(unittest.TestCase):
    def test_flight(self):
        for bounds in (ROOMS,{**ROOMS,A:Box((-27,-126,-20),(27,-52,20))}):
            boxes = list(solids(payload(bounds)["rooms"]))
            for body in BODIES.values():
                for a,b in pairwise(route()):
                    hit = next((s for s in boxes if swept_hit(a,b,s,body)),None)
                    self.assertIsNone(hit,(a,b,hit))
                for x,y,z in PODS.values():
                    self.assertFalse(any(swept_hit((x,y,z+6),(x,y,z),s,body) for s in boxes))

    def test_joints(self):
        rooms = payload()["rooms"]
        for r,q in combinations(rooms,2):
            self.assertFalse(any(a.intersects(b) for a in solids([r]) for b in solids([q])),
                             (r["key"],q["key"]))
        boxes = list(solids(rooms))
        for name in ("intake","arrival","quarters","watch","practice","lab","battery"):
            points = joined_links(ROOMS,LINKS)[name].points
            if name=="intake":
                points = (MOUTH,*points[1:])
            for a,b in pairwise(points):
                for t in (.1,.5,.9):
                    p = tuple(x+(y-x)*t for x,y in zip(a,b))
                    for i in range(3):
                        for sign in (-1,1):
                            q = list(p)
                            q[i] += sign*300
                            if i==0 and sign==1 and abs(p[2])<2 and abs(p[1]+14)<2:
                                continue
                            self.assertTrue(any(swept_hit(p,q,c,(0,0,0)) for c in boxes),(name,p,i,sign))

    def test_marks(self):
        data = payload()
        self.assertEqual(json.loads(BAKE.with_name("OpeningRooms.json").read_text()),json.loads(json.dumps(data)))
        boxes = list(solids(data["rooms"]))
        for m in data["placements"]:
            p = m["centre"]
            self.assertFalse(any(swept_hit(p,p,s,BODIES["adult"]) for s in boxes),m)
        for i,j in combinations(data["triggers"],2):
            self.assertFalse(Box(i["low"],i["high"]).intersects(Box(j["low"],j["high"])))
        for t in data["triggers"]:
            self.assertTrue(any(Box(t["low"],t["high"]).contains(p) for p in route()),t)
        for r in data["rooms"]:
            ids = [p["key"] for p in r["parts"]]
            self.assertEqual(len(ids),len(set(ids)))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("OpeningRooms",payload())
    else:
        unittest.main()
