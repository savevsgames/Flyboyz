"""Test the actual OpeningShots eyeline against the park prefab in each flight frame."""
from itertools import product
import math
import re
import unittest
from bake_rooms import BAKE
from headquarters import Box,swept_hit
from check_panels import read


def sub(p,q):
    return tuple(x-y for x,y in zip(p,q))


def unit(p):
    return tuple(x/math.hypot(*p) for x in p)


def dot(a,b):
    return sum(x*y for x,y in zip(a,b))


def project(p,eye,target,fov=65):
    f = unit(sub(target,eye))
    x,y,z = f
    right = unit((z,0,-x))
    up = unit((-x*y,x*x+z*z,-z*y))
    offset = sub(p,eye)
    depth = dot(f,offset)
    half = max(.001,depth)*math.tan(math.radians(fov/2))
    return dot(right,offset)*9/(16*half),dot(up,offset)/half,depth


def cameras():
    src = (BAKE.parents[2]/"Runtime/OpeningShots.cs").read_text()
    for key in ("Eyes","Looks"):
        array = src.split(key+" = {")[1].split("};")[0]
        yield [tuple(map(float,p.split(","))) for p in re.findall(r"new Vector3\((.*?)\)",array)]


class Title(unittest.TestCase):
    def test_reverse(self):
        # #224's portrait dolly, with the raised title aim proposed on that PR.
        parts = read("Park")["rooms"][0]["parts"]
        boxes = {}
        for p in parts:
            lo,hi = zip(*[(c-w/2,c+w/2) for c,w in zip(p["centre"],p["size"])])
            boxes[p["key"]] = Box(lo,hi)
        for step in range(61):
            eye = (-795+40*step/60,260,-315-40*step/60)
            for p in parts:
                k = p["key"]
                if k.startswith(("line.","bag.")) or k=="vista.home":
                    x,y,d = project(p["centre"],eye,(-430,172,0),62)
                    self.assertTrue(abs(x)<.96 and -.98<y<.64 and 0<d<600,(k,step))
                    for other,b in boxes.items():
                        if k!=other:
                            self.assertFalse(swept_hit(eye,p["centre"],b,(0,0,0)),(k,other,step))
            for name,b in boxes.items():
                if b.high[1]<150:
                    continue
                for point in product(*zip(b.low,b.high)):
                    x,y,d = project(point,eye,(-430,172,0),62)
                    if d>0 and abs(x)<1:
                        self.assertLess(y,.64,(name,step))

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
                for key in ("bag.1","bag.2","bag.3","vista.home","vista.door","vista.crest.3",
                            "line.0","line.1","line.2","line.3"):
                    x,y,d = project(parts[key]["centre"],eye,look)
                    self.assertTrue(abs(x)<.96 and -.98<y<.64 and 0<d<400,(key,tick,x,y,d))


if __name__=="__main__":
    unittest.main()
