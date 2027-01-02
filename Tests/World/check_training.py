"""Validate the exact training bake. No Unity installation required."""
import itertools
import json
import math
import unittest
from training import BAKE, ROOT, START, ENTRY, ENEMIES, ROOM, PROFILES, Dimensions, Training


def obstruction(parts, start, end, profile=(0,0,0)):
    """Intersect a root segment against boxes expanded by an asymmetric envelope."""
    radius, bottom, top = profile
    for part in parts:
        if not part["solid"]:
            continue
        t0, t1 = 0., 1.
        for i, (centre, extent) in enumerate(zip(part["centre"],part["size"])):
            low = centre - extent/2 - (top if i == 1 else radius)
            high = centre + extent/2 + (bottom if i == 1 else radius)
            step = end[i] - start[i]
            if not step:
                if not low <= start[i] <= high:
                    break
            else:
                a, b = (low-start[i])/step, (high-start[i])/step
                t0, t1 = max(t0,min(a,b)), min(t1,max(a,b))
                if t0 > t1:
                    break
        else:
            return part["key"]
    return None


def traverse(world, profile, variant="intact"):
    parts = world.baked()["parts"]
    current = "outside"
    point = world.anchors[START][0]
    for p in world.portals.values():
        if p.source != current or variant not in p.variants:
            raise ValueError("disconnected " + p.key)
        for target in (p.approach, p.departure):
            hit = obstruction(parts,point,target,profile)
            if hit:
                raise ValueError("blocked " + hit)
            if abs(target[1]-point[1]) > math.tan(math.radians(80))*math.dist(point[::2],target[::2]):
                raise ValueError("pitch " + p.key)
            point = target
        current = p.destination
    if current != ROOM:
        raise ValueError("missing room")


class TrainingChecks(unittest.TestCase):
    def setUp(self):
        self.world = Training()
        self.data = json.loads(BAKE.read_text(encoding="utf8"))

    def test_exact_bake_and_registry(self):
        self.assertEqual(self.data,json.loads(json.dumps(self.world.baked())))
        registry = json.loads((ROOT/"docs/Names.json").read_text())
        self.assertIn(ROOM,registry["room"])
        for key in (START,ENTRY,*ENEMIES):
            self.assertIn(key,registry["anchor"])
        keys = [row["key"] for row in self.data["parts"] + self.data["anchors"]]
        self.assertEqual(len(keys),len(set(keys)))
        self.assertFalse(self.world.hazards)

    def test_profiles_and_resizing(self):
        for world in (self.world, Training(Dimensions(pipe=5,training=(56,24,36)))):
            for key, profile in PROFILES.items():
                with self.subTest(key=key):
                    traverse(world,profile)
            traverse(world,(.54,.7,.90))

    def test_impossible_pipe_and_missing_link(self):
        # Same connected graph, physically too narrow. Even a correct ID chain must fail.
        for profile in PROFILES.values():
            with self.assertRaisesRegex(ValueError,"blocked mouth"):
                traverse(Training(Dimensions(pipe=.6)),profile)
        del self.world.portals["outlet"]
        with self.assertRaisesRegex(ValueError,"disconnected"):
            traverse(self.world,PROFILES["adult"])

    def test_height_and_dive_cues(self):
        parts = self.data["parts"]
        cues = [p for p in parts if p["key"].startswith(("grid.", "dive."))]
        self.assertEqual(len(cues),33)
        self.assertTrue(all(not p["solid"] for p in cues))
        self.assertEqual(sum(p["solid"] for p in parts),45)
        eye = (0,86,164)
        for p in cues:
            target = p["centre"].copy()
            target[1] += p["size"][1]/2
            if p["key"].startswith("dive."):
                self.assertIsNone(obstruction(parts,eye,target),p["key"])
            else:
                for key in ENEMIES:
                    self.assertIsNone(obstruction(parts,self.world.anchors[key][0],target),p["key"])

    def test_enemy_space(self):
        centre,size = self.world.room
        self.assertEqual(size,(52,22,32))
        positions = [self.world.anchors[k][0] for k in ENEMIES]
        for p in positions:
            self.assertLess(math.dist(p,self.world.strike_point),10)
            self.assertIsNone(obstruction(self.data["parts"],self.world.strike_point,p))
            for x,c,d in zip(p,centre,size):
                self.assertGreaterEqual(d/2-abs(x-c),6)
            self.assertIsNone(obstruction(self.data["parts"],p,p,PROFILES["adult"]))
            self.assertLessEqual(math.dist(p,self.world.anchors[ENTRY][0]),24)
            self.assertIsNone(obstruction(self.data["parts"], self.world.anchors[ENTRY][0], p))
        for a,b in itertools.combinations(positions,2):
            self.assertTrue(6 <= math.dist(a,b) <= 8)
            self.assertIsNone(obstruction(self.data["parts"],a,b))

    def test_room_faces_and_pipe(self):
        parts = self.data["parts"]
        (x,y,z),(w,h,d) = self.world.room
        for axis in range(3):
            for sign in (-1,1):
                for u,v in itertools.product(range(-24,25,2),range(-10,11,2)):
                    a,b = (axis+1)%3,(axis+2)%3
                    p = [x,y,z]
                    p[a] += u/25*(w,h,d)[a]/2
                    p[b] += v/11*(w,h,d)[b]/2
                    q = p.copy()
                    q[axis] += sign*((w,h,d)[axis]/2+2)
                    opening = axis==2 and sign==-1 and abs(p[0])<6 and abs(p[1]-y)<6
                    self.assertEqual(obstruction(parts,p,q) is None,opening)
        for z in (199,240,281):
            for dx,dy in ((3,0),(-3,0),(0,3),(0,-3)):
                self.assertIsNotNone(obstruction(parts,(0,y,z),(dx,y+dy,z)))


if __name__ == "__main__":
    unittest.main()
