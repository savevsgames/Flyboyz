"""Original inspection study. All coordinates in Unity units."""
from itertools import pairwise
import json
import math
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import BODIES,swept_hit
from survey_shapes import block,write

NAME = "MillStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in solids([r]):
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


from check_january import make,ROUTES
from itertools import product

GUARDS = [(54,12,24),(69,17,109)]
SAFE = [(48,12,5),(36,12,12),(36,12,15),(36,12,33),(36,12,43),(48,9,43),
        (22,25,46),(22,37,64),(25,40,72),(57,36,71),(54,38,91),
        (51,17,100),(51,17,118),(51,22,124),(77,32,124),(77,32,134)]
FAST = [(48,12,5),(46,12,24),(48,9,43),*SAFE[6:11],(62,32,97),(61,17,109),(77,32,124),(77,32,134)]


def build():
    r = make("mill")
    # Replace the rough single volume at the head of the line with a stepped rim.
    for i,(w,y) in enumerate(((22,21),(29,25),(34,29))):
        if not i:
            next(p for p in r["parts"] if p["key"]=="bowl").update(size=(w,6,w),centre=(48,y,64))
        else:
            block(r,f"rim.{i}",(48,y,64),(w,2 if i==1 else 6,w),"brass")
    # Keep the old local surface key for existing prefabs. This is dry grain.
    block(r,"jam",(48,32.1,64),(30,.2,30),"amber",False)
    for i in range(4):
        for j in range(3):
            block(r,f"grain.{i}.{j}",(38+6*i+j,32.65,55+7*j),(2.5,.9,1.25),
                  "brass" if (i+j)%2 else "amber",False)
    # Two fluted rollers above the receiving bin. Grain runs down the near face.
    block(r,"bin",(67,4,40),(20,8,13),"deck")
    for i,x in enumerate((62,72)):
        block(r,f"roller.{i}",(x,13,40),(8,8,10),"steel")
        block(r,f"axle.{i}",(x,13,40),(2,2,15),"brass")
        for j,z in enumerate((36,38,40,42,44)):
            block(r,f"flute.{i}.{j}",(x,17.4,z),(7,.8,.8),"brass",False)
        block(r,f"shaft.{i}",(x,21,45.5),(1.6,26,1),"steel")
        mark(r,f"ant.{i}",(x,10,30),(0,0,1))
        mark(r,f"thief.{i}",(48,10,19+67*i),(0,0,1))
    block(r,"spout",(67,23,40),(4,10,4),"brass")
    block(r,"mouth",(67,31,40),(12,6,10),"steel")
    block(r,"feed",(67,36,40),(16,4,12),"brass")
    block(r,"feed.bridge",(63,36,51),(6,3,10),"brass")
    block(r,"feed.drop",(63,34.2,56),(3,4,2),"amber",False)
    for j in range(4):
        block(r,f"meal.{j}",(67,10+j*2,36+j),(1,1,1),"amber",False)
    mark(r,"grind",(67,13,29),(0,0,1))
    for i,z in enumerate((19,40,86)):
        block(r,f"trolley.{i}",(48,3,z),(10,6,12),"deck")
        for j,x in enumerate((42,54)):
            block(r,f"wheel.{i}.{j}",(x,2,z),(2,4,5),"steel")
        block(r,f"load.{i}",(48,6.5,z),(8,1,9),"amber")
    for i,x in enumerate((43,53)):
        block(r,f"track.{i}",(x,.06,51),(1,.12,100),"brass",False)
    block(r,"switch",(48,7.5,43),(5,1,2),"red")
    block(r,"arch",(48,45,88),(96,2,3),"steel")
    for x in (2,94):
        block(r,f"upright.{x}",(x,22,88),(4,44,3))
    block(r,"ring",(53,42,88),(4,4,2),"amber")
    mark(r,"tie.left",(22,33,61.9),(0,0,-1))
    mark(r,"tie.high",(53,39.9,87),(0,-1,0))
    mark(r,"cross",(53,38,88),(0,1,0))
    mark(r,"reveal",SAFE[9],(1,0,0))
    for i,(x,y,z) in enumerate(GUARDS):
        mark(r,f"watch.{i}",(x,y,z),(-1,0,0))
        mark(r,f"open.{i}",(x-8,y,z))
        block(r,f"screen.{i}",(x-12,13,z),(2,26,19),"brass")
        for j in range(3):
            block(r,f"stripe.{i}.{j}",(x-13.1,5+7*j,z),(.2,1,16),"ice",False)
    for i,(x,w) in enumerate(((33,66),(92,8))):
        block(r,f"gate.{i}",(x,22,131),(w,44,2),"deck")
    block(r,"gate.top",(77,43,131),(22,2,2),"amber")
    block(r,"cable",(80,40,111),(1,1,48),"amber")
    block(r,"hook",(80,35,88),(1,10,1),"amber")
    for name,path in (("low",SAFE),("rush",FAST)):
        for i,p in enumerate(path):
            mark(r,f"{name}.{i}",p)
    return r


class Mill(unittest.TestCase):
    def test_routes(self):
        r = build()
        for route in (SAFE,FAST,ROUTES["mill"]):
            clear(self,r,route)
        clear(self,r,[SAFE[9],(53,38,88),SAFE[10]])
        for a,b in [(SAFE[9],(76,27,77)),(SAFE[6],(22,33,61.9)),(SAFE[9],(53,39.9,87))]:
            self.assertFalse(any(swept_hit(a,b,s,(0,0,0)) for s in solids([r])),(a,b))

    def test_grind(self):
        r = build()
        marks = {m["key"]:m["centre"] for m in r["markers"]}
        for i in range(2):
            clear(self,r,[marks[f"ant.{i}"],marks["grind"]])
            clear(self,r,[marks[f"thief.{i}"]]*2)
        clear(self,r,[(46,12,44),SAFE[6]])
        self.assertFalse(any(swept_hit(marks["grind"],(67,13,39),s,(0,0,0))
                             for s in solids([r])))
        grain = [p for p in r["parts"] if p["key"].startswith("grain.")]
        self.assertEqual(len(grain),12)

    def test_guards(self):
        r = build()
        for i,eye in enumerate(GUARDS):
            x,y,z = eye
            clear(self,r,[eye,(x-8,y,z)])
            shield = next(solids([dict(parts=[p for p in r["parts"] if p["key"]==f"screen.{i}"])]))
            for offset in product((-.54,.54),(-.762,.9),(-.54,.54)):
                point = tuple(a+b for a,b in zip((x-8,y,z),offset))
                self.assertLess(math.dist(point,eye),14)
                self.assertGreater(x-point[0],math.dist(point,eye)*.5)
                self.assertFalse(any(swept_hit(eye,point,s,(0,0,0)) for s in solids([r])))
                for j in range(-18,19):
                    corner = tuple(a+b for a,b in zip((x-18,y,z+j*.5),offset))
                    self.assertTrue(swept_hit(eye,corner,shield,(0,0,0)))


    def test_bake(self):
        r = build()
        self.assertEqual(json.loads(BAKE.with_name(NAME+".json").read_text()),
                         json.loads(json.dumps(dict(rooms=[r]))))
        for k in ("parts","markers"):
            self.assertEqual(len({p["key"] for p in r[k]}),len(r[k]))
        for m in r["markers"]:
            self.assertEqual(math.hypot(*m["forward"]),1)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(NAME,dict(rooms=[build()]))
    else:
        unittest.main()
