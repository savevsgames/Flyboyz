"""Closed-leaf rescue inspection. No mission, layer or input changes at runtime."""
from pathlib import Path
import json
import sys
from headquarters import (L,E,ROOMS,LINKS,HOLD,FORK,REUNION,CROSSING,PODS,Box,shell)
from bake_rooms import centre, WALL

OUTPUT = Path(__file__).resolve().parents[2]/"Unity/Assets/Flyboyz/Editor/Generation/RescueRooms.json"


def build(key, rooms=ROOMS, links=LINKS, pods=PODS):
    parts, sockets = [], []
    bounds = rooms[key]

    def add(name, tint, x,X,y,Y,z,Z, solid=True):
        size = [round(b-a,5) for a,b in ((x,X),(y,Y),(z,Z))]
        if min(size) <= 0:
            raise ValueError(name)
        parts.append(dict(key=name,tint=tint,centre=[(x+X)/2,(y+Y)/2,(z+Z)/2],size=size,solid=solid))

    def socket(name, pos, facing=(0,0,1)):
        sockets.append(dict(key=name,centre=pos,forward=facing))

    for i,b in enumerate(shell(key,"rescue",rooms,links,WALL)):
        x,y,z = b.low
        X,Y,Z = b.high
        add(f"shell.{i:03}","deck" if Y <= bounds.low[1] else "steel",x,X,y,Y,z,Z)
    for name,link in links.items():
        for owner,(p,d,_) in zip((link.source,link.destination),link.terminals()):
            if owner != key or "rescue" not in link.phases:
                continue
            axis = next(i for i,n in enumerate(d) if n)
            pos = list(p)
            pos[axis] = (bounds.high if d[axis]>0 else bounds.low)[axis]
            socket(name,pos,d)
    x,y,z = centre(bounds)
    socket("light",(x,bounds.high[1]-1,z),(0,-1,0))
    add("lamp","ice",x-5,x+5,bounds.high[1]-.15,bounds.high[1],z-.5,z+.5,False)
    if key == E:
        # Suspended AA with two bands and a wide workbench. Leave both portals free.
        x += 7
        add("hoist","brass",x-5,x+5,y+5,y+6,z-2,z+2)
        add("cell","deck",x-3.89,x+3.89,y,y+2.23,z-1.115,z+1.115)
        for i,dx in enumerate((-2.65,2.65)):
            add(f"strap.{i}","amber",x+dx-.24,x+dx+.24,y+2.23,y+5,z-.3,z+.3)
        add("bench","brass",x-6,x+6,bounds.low[1],bounds.low[1]+3,z-4,z+4)
        add("isolation","red",x-6,x+6,bounds.low[1]+3,bounds.low[1]+3.06,z-3.5,z-3,False)
    else:
        for i,(name,(px,py,pz)) in enumerate(pods.items(),1):
            socket(name,(px,py,pz))
            tint = "amber" if i==5 else "ice"
            add(name+".base","brass",px-1.5,px+1.5,py-3,py-2.2,pz-1.5,pz+1.5)
            add(name+".cap",tint,px-1.5,px+1.5,py+1.2,py+2,pz-1.5,pz+1.5)
            add(name+".back","deck",px-1.5,px+1.5,py-2.2,py+1.2,pz-1.5,pz-1.2)
            for side in (-1,1):
                axis = px+side*1.35
                add(name+f".rail.{side}",tint,axis-.15,axis+.15,py-2.2,py+1.2,pz-1.2,pz+1.5)
        # Corridor spans the lab's east opening, then rises to Engineering's south opening.
        stage = list(links["staging"].cells())
        service = list(links["service"].cells())
        a = bounds.high[0]+WALL
        bottom,top = stage[0].low[1],stage[0].high[1]
        back = min(c.low[2] for c in stage)
        front = max(c.high[2] for c in stage)
        left, right = service[-1].low[0],service[-1].high[0]
        rear = service[-2].low[2]
        lid,step = service[-1].high[1],service[-1].low[1]
        exit_z = rooms[E].low[2]-WALL
        add("bay.floor","deck",a,right,bottom-WALL,bottom,back,front)
        add("bay.back","steel",a,right,bottom,top,back-WALL,back)
        add("bay.front","steel",a,left,bottom,top,front,front+WALL)
        add("bay.end","steel",right,right+WALL,bottom,top,back,front)
        add("bay.lid","deck",a,left,top,top+WALL,back,front)
        add("bay.corner","deck",left,right,top,top+WALL,back,rear)
        add("rise.left","steel",left-WALL,left,top,lid,rear,front)
        add("rise.right","steel",right,right+WALL,top,lid,rear,front)
        add("rise.back","steel",left,right,top,lid,rear-WALL,rear)
        add("rise.lid","deck",left,right,lid,lid+WALL,rear,exit_z)
        add("rise.sill","brass",left,right,bottom,step,front,front+WALL)
        add("rise.floor","deck",left,right,step-WALL,step,front,exit_z)
        for side,x0 in (("left",left-WALL),("right",right)):
            add("rise.exit."+side,"steel",x0,x0+WALL,step,lid,front,exit_z)
        # Four removable panels, never infer actor eligibility from the slot.
        x0,y0,z0 = CROSSING.low
        x1,y1,z1 = CROSSING.high
        add("leaf.south","brass",x0,x1,bottom,top,back,z0)
        add("leaf.north","brass",x0,x1,bottom,top,z1,front)
        add("leaf.upper","amber",x0,x1,y1,top,z0,z1)
        add("leaf.lower","amber",x0,x1,bottom,y0,z0,z1)
        socket("crossing",centre(CROSSING),(1,0,0))
        for i,p in enumerate(HOLD,1):
            socket(f"hold.{i}",p,(1,0,0))
        socket("far_fork",FORK,(0,0,-1))
        socket("reunion",REUNION,(1,0,0))
        socket("light.bay",(FORK[0],top-1,FORK[2]),(0,-1,0))
        fx,fy,fz = FORK
        for sign in (-1,1):
            t = fx+sign*.7
            add(f"fork.{sign}","ice",t-.2,t+.2,fy-1,fy+1,fz-1.65,fz-1.4,False)
        add("fork.bar","ice",fx-.9,fx+.9,fy-1,fy-.65,fz-1.65,fz-1.4,False)
    return dict(key=key,origin=centre(bounds),parts=parts,markers=sockets)


def payload():
    return dict(rooms=[build(E),build(L)])


if __name__ == "__main__":
    if sys.argv[1:] != ["--write"]:
        sys.exit("Pass --write to bake RescueRooms.json")
    OUTPUT.write_text(json.dumps(payload(),separators=(',',':')).replace('},{','},\n{')+'\n',encoding="utf8")
