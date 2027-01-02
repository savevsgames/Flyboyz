"""Author the straight training slice. Run with --write after a scale change."""
from dataclasses import dataclass
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
BAKE = ROOT / "Unity/Assets/Flyboyz/Editor/Generation/TrainingLayout.json"
ROOM = "room.shiter.training"
START = "anchor.shiter.player_start"
ENTRY = "anchor.shiter.training_entry"
ENEMIES = tuple(f"anchor.shiter.training_enemy_{i:02}" for i in range(1, 4))
PROFILES = { # radius, root to bottom, root to top, including skin
    "preview": (.39, .504, .476),
    "kid": (.39, .504, .676),
    "adult": (.54, .762, .878),
}


@dataclass(frozen=True)
class Dimensions:
    hut: tuple = (200, 350, 220)
    seat: float = 74
    throat: float = 44
    pipe: float = 4
    pipe_length: float = 84
    link: float = 12
    link_length: float = 20
    training: tuple = (52, 22, 32)


@dataclass(frozen=True)
class Portal:
    key: str
    source: str
    destination: str
    centre: tuple
    clear: tuple
    normal: tuple
    approach: tuple
    departure: tuple
    variants: tuple = ("intact",)


class Training:
    def __init__(self, dims=Dimensions()):
        self.boxes, self.anchors, self.portals = {}, {}, {}
        self.hazards = {}  # No hazards in this slice.
        w, h, depth = dims.hut
        r, seat, bore = dims.throat / 2, dims.seat, dims.pipe
        rw, rh, rd = dims.training
        link = dims.link
        if not (0 < bore < link < min(rw, rh) and 18 < r < min(w, depth)/2 - 5
                and 24 < seat < h - 16 and dims.link_length > 10 and dims.pipe_length > 16):
            raise ValueError("Invalid clear dimensions")
        z, y = 176, -14
        front, back = z-depth/2, z+depth/2
        a, b = z-r, z+r
        end = b + dims.pipe_length
        face = end + dims.link_length
        self.room = ((0, y, face+rd/2), dims.training)
        self.anchor(START, (0, 44, front-24))
        self.anchor(ENTRY, (0, y, face))
        for key, (x, dy, dz) in zip(ENEMIES, [(-3.5,-1,13), (0,2,18), (3.5,0,13)]):
            self.anchor(key, (x, y+dy, face+dz), 180)
        self.portal("door", "outside", "hut", (0,64,front+1), (36,128),
                    (0,0,1), (0,44,front-6), (0,seat+12,a-18))
        self.portal("seat", "hut", "shaft", (0,seat,z), (2*r,2*r),
                    (0,-1,0), (0,seat+12,z-12), (0,y,z+8))
        self.portal("mouth", "shaft", "pipe", (0,y,b), (bore,bore),
                    (0,0,1), (0,y,b-9), (0,y,b+8))
        self.portal("outlet", "pipe", "link", (0,y,end), (bore,bore),
                    (0,0,1), (0,y,end-8), (0,y,end+4))
        self.portal("entry", "link", ROOM, self.anchors[ENTRY][0], (link,link),
                    (0,0,1), (0,y,face-5), (0,y,face+5))

        box = self.box
        # The trial's 200 x 350 x 220 shell and 44 square seat. The throat
        # extends below grade to a dry catch floor rather than an open tank.
        box("apron", "stone", -w/2,w/2,-2,0,front-48,front)
        box("roof","wood",-w/2,w/2,h-2,h,front,back)
        box("back","wood",-w/2,w/2,0,h-2,back-2,back)
        self.frame("door", w, 0, h-2, front, front+2, "wood")
        box("floor.front","stone",-w/2,w/2,-2,0,front,a-2)
        box("floor.rear","stone",-w/2,w/2,-2,0,b+1,back)
        bottom = y-12
        box("catch","stone",-r,r,bottom-1,bottom,a,b)
        box("shaft.front","wood",-r,r,bottom,seat,a-2,a)
        self.frame("mouth", 2*r, bottom, seat, b, b+1, "wood")
        box("seat.front","gold",-r,r,seat-2,seat,a-10,a-2)
        box("seat.rear","gold",-r,r,seat-2,seat,b+1,b+10)
        for sign,side in [(-1,"left"),(1,"right")]:
            def strip(name,tint,x1,x2,*rest):
                box(name+"."+side,tint,*sorted((sign*x1,sign*x2)),*rest)
            strip("wall","timber",w/2-2,w/2,0,h-2,front+2,back-2)
            strip("floor","stone",r+2,w/2,-2,0,a-2,b+1)
            strip("shaft","timber",r,r+2,bottom,seat,a-2,b+1)
            strip("seat","gold",r+2,r+24,seat-2,seat,a-10,b+10)
            strip("climb","ice",11,12,4,seat-2,a-2.12,a-2,False)
            strip("rim","gold",r-.12,r,seat-2,seat,a,b,False)
            strip("mouth.trim","ice",bore/2,bore/2+.45,y-3,y+3,b-.1,b,False)
            strip("shaft.guide","ice",r-.1,r,y,seat-4,z+5,z+6,False)
        # From the seat the wall opening is nearly edge-on. The catch floor
        # carries a broad arrow pointing forward to the same cyan jambs.
        box("dive.stem","ice",-r*.085,r*.085,bottom,bottom+.04,z-r*.64,z+r*.30,False)
        for step in range(5):
            half = r*(.50-.09*step)
            tip = z+r*(.30+.12*step)
            box(f"dive.tip.{step}","ice",-half,half,bottom,bottom+.04,tip,tip+r*.12,False)
        for i in range(4):
            # A pair of contracting brackets below the seat. No surface
            # projects across the mouth or into the clear collision envelope.
            x = bore/2 + 1 + i*1.6
            base = y+bore/2+1+i*4
            for sign in (-1,1):
                box(f"dive.bracket.{i}.{sign}","ice",sign*x-.7,sign*x+.7,
                    base,base+1.6,b-.12,b,False)
        self.tunnel("pipe", "mouth", b+1, end)
        self.frame("outlet",link,y-link/2,y+link/2,end,end+1,"brass")
        # The last unit is already inside the entry frame. End the
        # lining against its back instead of doubling its front face.
        self.tunnel("link","entry",end+1,face-1)
        self.frame("entry",rw,y-rh/2,y+rh/2,face-1,face,"stone")
        self.tunnel("arena",None,face,face+rd)
        far = face+rd
        box("arena.end","stone",-rw/2,rw/2,y-rh/2,y+rh/2,far,far+1)
        # Flush 4 U floor marks. Leave the original gold approach unobscured.
        floor = y-rh/2
        for i in range(1,int(rw/4)+1):
            x = -rw/2+4*i
            if x >= rw/2-.1:
                break
            box(f"grid.long.{i}","ice",x-.03,x+.03,floor+.001,floor+.012,face,far,False)
        for i in range(1,int(rd/4)+1):
            line = face+4*i
            if line >= far-.1:
                break
            # The last three lines subtend the smallest angle on the approach.
            half = .05 if far-line <= 12 else .03
            box(f"grid.cross.{i}","ice",-rw/2,rw/2,floor+.013,floor+.024,line-half,line+half,False)
        # The screen and the runway share three gold bars. The last bar is
        # directly below a hover point inside strike range of all three roots.
        self.strike_point = (0, y, face+9)
        for i in range(3):
            line = self.strike_point[2] - (2-i)*3
            box("arena.cue"+str(i),"gold",i-4,4-i,y-rh/2,y-rh/2+.05,line-.35,line+.35,False)
        # Recess-free sparring screen. Its bars and ceiling strips are visual only.
        box("screen","coal",-12,12,y-6,y+6,far-.12,far,False)
        for i in range(3):
            x = (i-1)*6
            box("screen.bar"+str(i),"gold",x-1,x+1,y-3,y+3,far-.18,far-.12,False)
        for i,x in enumerate((-rw/4,rw/4)):
            box("fixture."+str(i),"ice",x-.5,x+.5,y+rh/2-.1,y+rh/2,face+4,far-4,False)
            self.anchor("light.arena."+str(i),(x,y+rh/2-1,face+rd/2))
        for i in range(8):
            p = b+2+i*(end-b-4)/7
            box("pipe.guide"+str(i),"ice",-bore/2,bore/2,y+bore/2-.04,y+bore/2,p,p+.35,False)
        self.anchor("light.hut",(0,seat+24,z))
        self.anchor("light.shaft",(0,y+8,b-4))
        self.anchor("light.link",(0,y+link/2-1,end+dims.link_length/2))

    def anchor(self,key,position,yaw=0):
        if key in self.anchors:
            raise ValueError(key)
        self.anchors[key] = (position,yaw)

    def portal(self,*args):
        p = Portal(*args)
        self.portals[p.key] = p

    def box(self,key,tint,x0,x1,y0,y1,z0,z1,solid=True):
        if key in self.boxes or min(x1-x0,y1-y0,z1-z0) <= 0:
            raise ValueError(key)
        self.boxes[key] = (tint, (x0,y0,z0), (x1,y1,z1), solid)

    def frame(self,key,width,low,high,start,end,tint):
        portal = self.portals[key]
        _,y,_ = portal.centre
        half,vertical = (n/2 for n in portal.clear)
        self.box(key+".left",tint,-width/2,-half,low,high,start,end)
        self.box(key+".right",tint,half,width/2,low,high,start,end)
        self.box(key+".top",tint,-half,half,y+vertical,high,start,end)
        if y-vertical > low:
            self.box(key+".base",tint,-half,half,low,y-vertical,start,end)

    def tunnel(self,name,key,start,end):
        (_,y,_),(w,h,_) = self.room
        if key:
            w,h = self.portals[key].clear
        x,low,high = w/2,y-h/2,y+h/2
        self.box(name+".floor","stone",-x,x,low-1,low,start,end)
        self.box(name+".ceiling","timber",-x,x,high,high+1,start,end)
        self.box(name+".west","brass",-x-1,-x,low,high,start,end)
        self.box(name+".east","brass",x,x+1,low,high,start,end)

    def baked(self):
        parts = []
        for key,(tint,lo,hi,solid) in self.boxes.items():
            centre = [round((a+b)/2,5) for a,b in zip(lo,hi)]
            size = [round(b-a,5) for a,b in zip(lo,hi)]
            parts.append(dict(key=key,tint=tint,centre=centre,size=size,solid=solid))
        anchors = [dict(key=k,centre=p,yaw=a) for k,(p,a) in self.anchors.items()]
        return dict(room=ROOM,parts=parts,anchors=anchors)


if __name__ == "__main__":
    if sys.argv[1:] != ["--write"]:
        sys.exit("Pass --write to refresh TrainingLayout.json")
    BAKE.write_text(json.dumps(Training().baked(),separators=(',',':')).replace('},{','},\n{')+'\n',encoding='utf8')
