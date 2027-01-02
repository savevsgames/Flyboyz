"""Park foreground at body scale and a compressed, distant infield."""
from itertools import pairwise,combinations
import json
import sys
import unittest
from bake_rooms import BAKE
from check_opening import MOUTH,build
from check_room_bake import solids
from headquarters import TANK,LINKS,H,BODIES,Box,swept_hit
from survey_shapes import block,panels,write

EXITS = [LINKS[k].points[-1] for k in ("grass","reserve")]
MEET = [(-166,14,74),(-170,14,74),(-162,14,74),(-166,14,70),(-166,14,78)]
FLIGHT = [(-410,17,-126),(-205,22,-40),(-118,26,-40),(-80,26,-40),(-32,92,-32),
          (58,92,0),(58,-14,0),MOUTH,*LINKS["intake"].points[1:]]
BASELINE = 4220
PROXY = 34


def slab(axis,a,b,rect,holes):
    # The two remaining coordinates are given in natural XYZ order.
    (x,z),(X,Z) = rect
    rows = sorted({z,Z,*(v for hole in holes for v in (hole[0][1],hole[1][1]))})
    for l,h in pairwise(rows):
        start = x
        for (u,v),(U,V) in sorted(holes)+[((X,z),(X,Z))]:
            if l>=v and h<=V:
                if start<u:
                    lo,hi = [start,l],[u,h]
                    lo.insert(axis,a)
                    hi.insert(axis,b)
                    yield Box(tuple(lo),tuple(hi))
                start = U


def payload():
    r = dict(key="room.shiter.park",origin=[0,0,0],parts=[],markers=[])
    def put(*args):
        block(r,*args)
    def mark(k,p,d=(-1,0,0)):
        r["markers"].append(dict(key=k,centre=p,forward=d))
    ground = [((36,-22),(80,22))]+[((x-4.5,z-4.5),(x+4.5,z+4.5)) for x,y,z in EXITS]
    panels(r,"soil",slab(1,-.5,0,((-700,-320),(300,450)),[((34,-24),(82,24))]+ground[1:]),"deck")
    panels(r,"plank",slab(0,-102,-100,((0,-110),(350,110)),[((20,-46),(32,-34))]),"brass")
    put("east",(101,175,0),(2,350,220),"steel")
    # The returning squad is framed against the unlit side of the door.
    for part in r["parts"]:
        if part["key"].startswith("plank."):
            part["tint"] = "deck"
    for sign in (-1,1):
        put("end."+str(sign),(0,175,111*sign),(204,350,2),"brass")
    put("roof",(0,351,0),(208,2,228),"steel")
    panels(r,"seat",slab(1,72,74,((26,-32),(90,32)),[ground[0]]),"brass")
    # Shallow seams on both door faces. Keep the lower north section plain.
    for i,pz in enumerate(range(-100,101,20)):
        lo = 48 if pz>=-40 else 0
        for j,xp in enumerate((-102.3,-99.7)):
            put(f"joint.{i}.{j}",(xp,(350+lo)/2,pz),(.6,350-lo,1),"steel",False)
        put(f"grain.{i}",(99.7,175,pz),(.6,350,1),"deck",False)
    # Daylight proxy for a crescent cutout, stepped at this resolution.
    for i,(offset,w) in enumerate(((0,7),(-6,9),(-10,10),(-6,9),(0,7))):
        for side in (-1,1):
            put(f"moon.{i}.{side}",(-101+side*1.9,104+i*7,offset),(1,7,w),"ice",False)
    for i in range(6):
        put(f"joist.{i}",(-80+i*32,345,0),(5,10,220),"brass",False)
    # Stepped roll on the south wall, 52 U wide with a torn hanging tail.
    put("roll.mount",(-10,91,-94),(62,5,32),"deck")
    for i,(h,w) in enumerate(((12,42),(8,38),(7,28))):
        for side in (-1,1):
            dy = (6,16,23.5)[i]
            put(f"roll.{i}.{side}",(-10,91+side*dy,-78),(52,h,w),"steel")
    put("roll.tail",(-10,60,-56),(50,62,2),"steel")
    for i in range(3):
        put(f"tear.{i}",(-26+16*i,28-i*2,-56),(15,4*i+2,2),"steel",False)
    put("roll.core",(16.3,91,-78),(.6,13,13),"deck",False)
    # Rings stay outside the 44 U throat at the lip and within the wall
    # below it. Amber ticks on the west face point toward the dry port.
    for i,h in enumerate((74.5,54,30,6)):
        span = 46 if i==0 else 43
        for side in (-1,1):
            a = span/2*side
            put(f"ring.x.{i}.{side}",(58+a,h,0),(2,1,span-2),"deck",False)
            put(f"ring.z.{i}.{side}",(58,h,a),(span+2,1,2),"deck",False)
        put(f"dive.{i}",(37.8,h,0),(.5,1,9-i*2),"amber",False)
    for s in (-1,1):
        put(f"riser.x.{s}",(58+s*23,33,0),(2,78,44))
        put(f"riser.z.{s}",(58,33,s*23),(48,78,2))
    (x,y,z),(X,Y,Z) = TANK.low,TANK.high
    panels(r,"tank.lid",slab(1,Y-1,Y,((x,z),(X,Z)),[ground[0]]))
    panels(r,"tank.port",slab(0,x-1,x,((y,z),(Y,Z)),[((-16.5,-2.5),(-11.5,2.5))]))
    put("tank.east",(X+.5,-25,0),(1,38,84))
    for s in (-1,1):
        put(f"tank.end.{s}",(0,-25,42.5*s),(160,38,1))
    put("tank.bottom",(0,y-.5,0),(160,1,84))
    put("blue",(0,-28.05,0),(160,.1,84),"steel",False)
    for i in range(4):
        put(f"glint.{i}",(44+i*8,-27.86,12-i*9),(6,.16,.75),"ice",False)
    for i in range(3):
        for side in (-1,1):
            put(f"arrow.{i}.{side}",(42+i*3,-27.82,side*(1+i*2)),(3,.16,2),"amber",False)
    for side in (-1,1):
        put(f"port.cap.{side}",(36.2,-14+2.6*side,0),(.4,1,4.2),"steel",False)
    for s in (-1,1):
        put(f"inlet.{s}",(36.2,-14,s*2.6),(.4,6,1),"amber",False)
    # Blade stands leave a corridor from both grates to the reunion.
    for i in range(18):
        for j in range(3):
            h = (12,24,38)[(i+j)%3]
            px = -119-4*i+j*.8
            pz = (52,96,112)[j]+(i%4)
            put(f"blade.{i}.{j}",(px,h/2,pz),(.75,h,.24),"deck")
    put("chalk",(-222,.06,45),(5,.12,320),"ice",False)
    # Open gate between the field and hut. No fence across the first sightline.
    for i,pz in enumerate((-194,-150,-116,-29,14,58,102,146,190)):
        put(f"post.{i}",(-250,85,pz),(4,170,4),"steel")
    for i in range(5):
        put(f"wire.{i}",(-250,18+i*36,80.5),(1,1,219),"steel")
        put(f"wire.left.{i}",(-250,18+i*36,-155),(1,1,78),"steel")
    put("gate.top",(-250,169,-72.5),(2,2,83),"steel")
    # Near practice chalk remains in the opening. The camera ends west of
    # the backstop, looking away from the full-scale hut, across the park.
    put("bag.0",(-334,1,-145),(20,2,20),"ice",False)
    put("chalk.practice",(-334,.15,-80),(4,.3,108),"ice",False)
    def distant(k,p,size,tint):
        put("vista."+k,p,size,tint,False)
    side = BASELINE/PROXY
    x,z = -529,18
    for i in range(4):
        sx,sz = 1 if i<2 else -1, 1 if i%2 else -1
        bx,bz = x+sx*side/2,z+sz*side/2
        # Retain the three original distant bag keys. The fourth is home.
        put("bag."+str(i+1) if i<3 else "vista.home",(bx,2.6,bz),(15,4,15),"ice",False)
        put(f"line.{i}",(x if i<2 else x+sz*side/2,1.2,bz if i<2 else z),
            (side-15,1,4) if i<2 else (4,1,side-15),"ice",False)
        distant(f"clay.{i}",(x if i<2 else x+sz*side/2,.3,bz if i<2 else z),
                (side+22,.6,22) if i<2 else (22,.6,side-22),"brass")
    distant("mound",(x,1.1,z),(36,2.2,36),"brass")
    distant("rubber",(x,2.6,z),(4,.8,15),"ice")
    for i in range(5):
        put(f"stand.{i}",(-519,4+i*8,146+i*10),(140,8,10),"steel",False)
    # Same dark plank door and moon silhouette as the foreground postern.
    distant("hut",(-546,43,-242),(48,86,54),"brass")
    distant("door",(-521,36,-242),(2,72,38),"deck")
    distant("moon",(-519,57,-242),(2,11,11),"ice")
    distant("shadow",(-517,59,-239),(2,9,7),"deck")
    for i in range(4):
        distant(f"roof.{i}",(-546,89+i*6,-242),(56,6,64-15*i),"steel")
    for i in range(11):
        # A low tree line and alternating roofs, below the title strip.
        pz = -296+40*i if i<2 else 108+40*(i-2)
        top = 38+7*(i%4)
        distant(f"trunk.{i}",(-608,top/2,pz),(9,top,9),"brass")
        distant(f"crown.{i}",(-608,top+14,pz),(32,28,37),"steel")
        distant(f"crest.{i}",(-608,top+35,pz),(21,14,23),"deck")
    for i in range(6):
        h = 42+16*(i%3)
        distant(f"house.{i}",(-641,h/2,-282 if i==0 else 114+73*(i-1)),(24,h,68),"brass")
        distant(f"eave.{i}",(-641,h+4,-282 if i==0 else 114+73*(i-1)),(28,8,73),"deck")
    mark("start",FLIGHT[0],(1,0,0))
    for i,p in enumerate(MEET):
        mark("return."+str(i),p)
    lids = dict(key="room.shiter.park_lids",origin=[0,0,0],parts=[],
                markers=[dict(key="closed",centre=EXITS[0],forward=(0,1,0))])
    for i,(x,y,z) in enumerate(EXITS):
        block(lids,f"lid.{i}",(x,-.25,z),(9,.5,9))
    return dict(rooms=[r,lids],fieldSide=BASELINE,proxyDivisor=PROXY)


class ParkTests(unittest.TestCase):
    def test_entry_and_return(self):
        data = payload()
        self.assertEqual(json.loads(BAKE.with_name("Park.json").read_text()),json.loads(json.dumps(data)))
        boxes = list(solids(data["rooms"][:1]+[build(H)]))
        lids = list(solids(data["rooms"][1:]))
        for x,y,z in EXITS:
            self.assertTrue(any(swept_hit((x,-5,z),(x,5,z),lid,(0,0,0)) for lid in lids))
        lines = [tuple(p["centre"]) for p in data["rooms"][0]["parts"] if p["key"].startswith("line.")]
        self.assertEqual(len(set(lines)),4)
        for body in BODIES.values():
            for a,b in pairwise(FLIGHT):
                self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
            for x,y,z in EXITS:
                for p in MEET:
                    for a,b in pairwise(((x,-6,z),(x,14,z),p)):
                        self.assertFalse(any(swept_hit(a,b,s,body) for s in boxes),(a,b))
        for a,b in combinations(MEET,2):
            self.assertGreater(sum((x-y)**2 for x,y in zip(a,b)),4)

    def test_opening_view(self):
        park = payload()["rooms"][0]
        parts = {p["key"]:p for p in park["parts"]}
        # +X camera, 65 degrees vertical, minimum 4:3. Include both eye and chase.
        targets = [parts["bag.0"]["centre"],(-334,.33,-87),(-102,26,-40)]
        for eye in (FLIGHT[0],(-416,19,-126)):
            for x,y,z in targets:
                depth = x-eye[0]
                self.assertTrue(0 < depth < 400)
                self.assertLess(abs(y-eye[1]),depth*.63)
                self.assertLess(abs(z-eye[2]),depth*.83)
                self.assertFalse(any(swept_hit(eye,(x,y,z),s,(0,0,0)) for s in solids([park])))
        self.assertEqual(parts["blue"]["tint"],"steel")
        self.assertTrue(all(p["tint"]=="deck" for k,p in parts.items() if k.startswith("blade.")))

    def test_tank_and_seat(self):
        boxes = list(solids(payload()["rooms"]))
        for a,b in [((31,90,0),(31,65,0)),((-65,-14,0),(-95,-14,12)),
                    ((58,-30,0),(58,-50,0)),((-108,40,-40),(-90,40,-40))]:
            self.assertTrue(any(swept_hit(a,b,s,(0,0,0)) for s in boxes))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write("Park",payload())
    else:
        unittest.main()
