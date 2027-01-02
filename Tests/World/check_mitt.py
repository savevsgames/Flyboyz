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

NAME = "MittStudy"


def mark(r,key,p,f=(0,0,1)):
    r["markers"].append(dict(key=key,centre=p,forward=f))


def clear(test,r,path):
    for a,b in pairwise(path):
        for body in BODIES.values():
            for part in solids([r]):
                test.assertFalse(swept_hit(a,b,part,body),(a,b,part))


from check_frontiers import mitt,THUMB,MEET

# Each target has its own approach height. Keep the thumb seam clear.
LESSONS = ("punch","staff","pebble","grapple","needle","chain")


def build():
    r = mitt()
    for i,p in enumerate(MEET):
        block(r,"pad."+str(i),(p[0],.3,p[2]),(2,.6,2),"amber" if i==2 else "deck")
    mark(r,"coach",(-7,9,46),(0,0,1))
    for i,k in enumerate(LESSONS):
        x = -18+6*i if i<4 else 18
        y = (7,7,8,17,8,8)[i]
        z = (65,65,65,65,47,24)[i]
        f = (0,0,1) if i<4 else (1,0,0)
        if i<4:
            block(r,k+".mount",(x,y,66.75),(1,2,2.5),"brass")
        else:
            block(r,k+".mount",(19.75,y,z),(2.5,2,1),"brass")
        block(r,k+".back",(x,y,z),(4,5,1) if i<4 else (1,5,5),"deck")
        for j in range(3 if i in (1,2,5) else 1):
            d = (j-1)*1.35 if i in (1,2,5) else 0
            w = .45 if i==4 else 1.1
            pos = (x+d,y,z-.5-w/2) if i<4 else (x-.5-w/2,y,z+d)
            block(r,k+".hit."+str(j),pos,(w,w,w),"amber" if i==3 else "red")
        step = (3,4,18,15,3,4)[i]
        mark(r,k,(x,y,z-step) if i<4 else (x-step,y,z),f)
    # Keep the legacy stance. The fitting is for tying off a snared target.
    block(r,"tie.shank",(0,17,63),(1,1,2),"brass")
    block(r,"tie.tip",(0,17.75,62.25),(1,1.5,.5),"brass")
    mark(r,"tie",(0,17,61.95),(0,0,-1))
    for i,x in enumerate((3,17)):
        block(r,"jamb."+str(i),(x,11,67),(2,22,2),"ice")
    mark(r,"next",(10,12,72))
    return r


class Mitt(unittest.TestCase):
    def test_lesson(self):
        r = build()
        clear(self,r,THUMB)
        for p in MEET:
            clear(self,r,[THUMB[2],p,THUMB[3]])
        for m in r["markers"]:
            if m["key"]=="grapple":
                clear(self,r,[THUMB[3],m["centre"],(0,17,60)])
            elif m["key"] in LESSONS:
                p = m["centre"]
                clear(self,r,[THUMB[3],p])
                for t in r["parts"]:
                    if t["key"].startswith(m["key"]+".hit."):
                        self.assertTrue(all(not swept_hit(p,t["centre"],s,(0,0,0))
                                            for s in solids([dict(parts=[q for q in r["parts"] if q!=t])])))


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
