"""Join only touching structural boxes. No tolerance or rounding."""
from copy import deepcopy
import json
import sys
import unittest
from bake_rooms import BAKE
from survey_shapes import write

SETS = ("OpeningRooms","Park","SettledRooms")
FAMILIES = {"shell","arrival","intake","quarters","practice","battery","watch","lab",
            "screen","duct","soil","tank.port","tank.lid","plank","seat"}


def read(name):
    return json.loads(BAKE.with_name(name+".json").read_text(encoding="utf8"))


def interval(p,i):
    v = p["centre"][i]
    d = p["size"][i]/2
    return (v-d,v+d)


def join(a,b,i):
    # Two equal cross-sections and an exactly shared face prove union equality.
    if a["tint"]!=b["tint"] or not (a["solid"] and b["solid"]):
        return False
    if any(interval(a,j)!=interval(b,j) for j in range(3) if j!=i):
        return False
    lo,hi = interval(a,i)
    start,end = interval(b,i)
    if hi!=start:
        return False
    size = end-lo
    mid = (end+lo)/2
    if mid-size/2!=lo or mid+size/2!=end:
        return False
    a["centre"][i],a["size"][i] = mid,size
    return True


def compact(data):
    out = deepcopy(data)
    for r in out["rooms"]:
        for family in sorted(FAMILIES):
            parts = [p for p in r["parts"] if p["solid"] and
                     p["key"].rpartition(".")[0]==family and p["key"].split(".")[-1].isdigit()]
            if not parts:
                continue
            removed = set()
            while True:
                count = len(parts)
                for i in range(3):
                    def order(p):
                        return p["tint"],tuple(interval(p,j) for j in range(3) if j!=i),interval(p,i)
                    result = []
                    for p in sorted(parts,key=order):
                        if result and join(result[-1],p,i):
                            removed.add(p["key"])
                        else:
                            result.append(p)
                    parts = result
                if len(parts)==count:
                    break
            r["parts"] = [p for p in r["parts"] if p["key"] not in removed]
    return out


def verify(r,q):
    # Check every old box remains covered by exactly one containing result of
    # the same material and that the volumes partition every enlarged result.
    def volume(p):
        a,b,c = p["size"]
        return a*b*c
    by_id = {p["key"]:p for p in q["parts"]}
    merged = {key:0 for key in by_id}
    for p in r["parts"]:
        family,_,index = p["key"].rpartition(".")
        if not p["solid"] or family not in FAMILIES or not index.isdigit():
            if by_id.get(p["key"])!=p:
                return False
            merged[p["key"]] = volume(p)
            continue
        group = [m for m in by_id.values() if m["solid"] and m["tint"]==p["tint"]
                 and m["key"].rpartition(".")[0]==family
                 and all(interval(m,i)[0]<=interval(p,i)[0] and interval(p,i)[1]<=interval(m,i)[1]
                         for i in range(3))]
        # A small corner patch can also sit inside a perpendicular wall.
        if p["key"] in by_id:
            group = [m for m in group if m["key"]==p["key"]]
        if len(group)!=1:
            return False
        merged[group[0]["key"]] += volume(p)
    return all(merged[key]==volume(p) for key,p in by_id.items())


class Budget(unittest.TestCase):
    def test_sets(self):
        for name in SETS:
            with self.subTest(name=name):
                if not BAKE.with_name(name+".json").exists():
                    self.skipTest("Awaiting "+name+" branch")
                raw = read(name)
                out = raw if name=="Park" else read("Joined"+name)
                self.assertEqual(compact(raw),out)
                self.assertEqual(compact(out),out)
                for a,b in zip(raw["rooms"],out["rooms"]):
                    self.assertTrue(verify(a,b),a["key"])
                    self.assertEqual(a["markers"],b["markers"])

    def test_refuse_gaps_and_trim(self):
        a = dict(key="shell.000",centre=[0,0,0],size=[2,2,2],solid=True,tint="steel")
        for b in (dict(a,centre=[2.001,0,0]),dict(a,centre=[2,0,0],solid=False),
                  dict(a,centre=[2,0,0],tint="deck"),dict(a,centre=[2,0,0],size=[2,1,2])):
            self.assertFalse(join(a,b,0))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        for name in SETS:
            source = read(name)
            result = compact(source)
            if name!="Park":
                write("Joined"+name,result)
            for r,q in zip(source["rooms"],result["rooms"]):
                print(name,r["key"],len(r["parts"]),len(q["parts"]),
                      sum(p["solid"] for p in r["parts"]),sum(p["solid"] for p in q["parts"]))
    else:
        unittest.main()
