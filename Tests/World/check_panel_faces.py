"""Audit all co-loaded cubes, including visual-only strips and coloured hands."""
from itertools import combinations,product
import unittest
from check_panels import read
from panel_faces import bounds,coincident,finish


def overlaps(rooms):
    parts = [(r.get("key","gym")+"."+p["key"],bounds(p)) for r in rooms for p in r["parts"]]
    for (key,a),(other,b) in combinations(parts,2):
        if coincident(a,b):
            yield key,other


class PanelFaces(unittest.TestCase):
    def test_concurrent_surfaces(self):
        park = read("Park")["rooms"]
        for prefix,state in product(("","Joined"),("Opening","Settled")):
            with self.subTest(prefix=prefix,state=state):
                rooms = read(prefix+state+"Rooms")["rooms"]
                self.assertEqual(list(overlaps(rooms+park[:2 if state=="Opening" else 1])),[])
        self.assertEqual(list(overlaps([read("TrainingLayout")])),[])

    def test_split_preserves_union(self):
        # Both panels share part of the same front plane at a reentrant corner.
        a = dict(key="elbow",centre=(2,0,0),size=(4,8,1),solid=True)
        b = dict(key="return",centre=(1,0,0),size=(1,4,1),solid=True)
        r = dict(parts=[a,b])
        self.assertEqual(len(list(overlaps([r]))),1)
        finish(r)
        self.assertFalse(list(overlaps([r])))
        self.assertTrue({"elbow","return"}<={p["key"] for p in r["parts"]})
        def occupied(parts,x,y):
            return any(all(lo<=v<=hi for v,(lo,hi) in zip((x,y,0),bounds(p))) for p in parts)
        for x,y in product(range(-1,18),range(-17,18)):
            self.assertEqual(occupied([a,b],x/4,y/4),occupied(r["parts"],x/4,y/4))
        # Opposite normals on a shared face and adjacent edges are valid.
        for centre in ((2,0,1),(6,0,0)):
            self.assertFalse(coincident(bounds(a),bounds(dict(a,centre=centre))))


if __name__=="__main__":
    unittest.main()
