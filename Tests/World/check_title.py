"""Test the actual OpeningShots eyeline against the park prefab in each flight frame."""
from itertools import product
import math
import re
import unittest
from bake_rooms import BAKE
from check_panels import read


def sub(p,q):
    return tuple(x-y for x,y in zip(p,q))


def unit(p):
    return tuple(x/math.hypot(*p) for x in p)


def dot(a,b):
    return sum(x*y for x,y in zip(a,b))


def project(p,eye,target):
    f = unit(sub(target,eye))
    x,y,z = f
    right = unit((z,0,-x))
    up = unit((-x*y,x*x+z*z,-z*y))
    offset = sub(p,eye)
    depth = dot(f,offset)
    half = max(.001,depth)*math.tan(math.radians(32.5))
    return dot(right,offset)*9/(16*half),dot(up,offset)/half,depth


def cameras():
    src = (BAKE.parents[2]/"Runtime/OpeningShots.cs").read_text()
    for key in ("Eyes","Looks"):
        array = src.split(key+" = {")[1].split("};")[0]
        yield [tuple(map(float,p.split(","))) for p in re.findall(r"new Vector3\((.*?)\)",array)]


class Title(unittest.TestCase):
    def test_flight(self):
        eyes,looks = cameras()
        keys = read("VeteranExit")["camera"]
        self.assertEqual([tuple(k["eye"]) for k in keys],eyes)
        self.assertEqual([tuple(k["target"]) for k in keys],looks)
        parts = {p["key"]:p for p in read("Park")["rooms"][0]["parts"]}
        objects = [p for k,p in parts.items() if k.startswith(("vista.","stand.","line.","bag."))]
        self.assertTrue(all(not p["solid"] for p in objects))
        for tick in range(120,301):
            n = tick/50
            i = min(5,int(n))
            def mix(keys):
                return [a+(b-a)*(n-i) for a,b in zip(keys[i],keys[i+1])]
            eye,look = mix(eyes),mix(looks)
            for part in objects:
                for corner in product(*[(c-v/2,c+v/2) for c,v in zip(part["centre"],part["size"])]):
                    x,y,d = project(corner,eye,look)
                    if d>0 and abs(x)<=1:
                        self.assertLess(y,.64,(part["key"],tick))
            if tick>=264:
                for key in ("bag.1","bag.2","bag.3","vista.home","vista.door","vista.crest.7",
                            "line.0","line.1","line.2","line.3"):
                    x,y,d = project(parts[key]["centre"],eye,look)
                    self.assertTrue(abs(x)<.96 and -.98<y<.64 and 0<d<400,(key,tick,x,y,d))


if __name__=="__main__":
    unittest.main()
