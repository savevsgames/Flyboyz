"""Intact barracks, command and training. Each owns its approach from the atrium."""
import json
from pathlib import Path
import sys
from headquarters import B,C,T,LINKS,ROOMS,Box,shell
from bake_rooms import centre,gallery

BAKE = Path(__file__).resolve().parents[2]/"Unity/Assets/Flyboyz/Editor/Generation/BranchRooms.json"
BRANCHES = {B:"quarters", C:"watch", T:"practice"}


def build(key,rooms=ROOMS,links=LINKS):
    route = BRANCHES[key]
    bounds = rooms[key]
    x,y,z = centre(bounds)
    west,floor,south = bounds.low
    east,roof,north = bounds.high
    parts,markers = [],[]

    def add(name,box,tint,solid=True):
        size = [round(b-a,5) for a,b in zip(box.low,box.high)]
        if min(size)<=0:
            raise ValueError(name)
        parts.append(dict(key=name,centre=centre(box),size=size,tint=tint,solid=solid))

    def block(name,tint,pos,size,solid=True):
        low = tuple(v-d/2 for v,d in zip(pos,size))
        high = tuple(v+d/2 for v,d in zip(pos,size))
        if not bounds.contains(low) or not bounds.contains(high):
            raise ValueError(name+" outside "+key)
        add(name,Box(low,high),tint,solid)

    def socket(name,pos,forward):
        markers.append(dict(key=name,centre=pos,forward=forward))

    for i,box in enumerate(shell(key,"intact",rooms,links)):
        add(f"shell.{i:03}",box,"deck" if box.high[1]<=floor else "steel")
    for i,box in enumerate(gallery(rooms,links,route)):
        add(f"{route}.{i:03}",box,"deck")
    for name,link in links.items():
        for owner,(pos,d,_) in zip((link.source,link.destination),link.terminals()):
            if owner!=key:
                continue
            p = list(pos)
            axis = next(i for i,n in enumerate(d) if n)
            p[axis] = (bounds.high if d[axis]>0 else bounds.low)[axis]
            socket(name,p,d)
    socket("light",(x,roof-1,z),(0,-1,0))
    block("lamp","ice",(x,roof-.12,z),(8,.2,1),False)

    if key == B:
        # Recess the lockers against the rear wall. Keep the future bunk escape clear.
        for i in range(4):
            bx = x+(i-1.5)*7
            block(f"locker.{i}","brass",(bx,floor+4,north-2),(6,8,4))
            for j in range(2):
                block(f"berth.{i}.{j}","deck",(bx,floor+2+j*4,north-4.1),(5,2,.18),False)
                block(f"reader.{i}.{j}","amber",(bx+1.7,floor+2.6+j*4,north-4.24),(.8,.4,.08),False)
        for sign in (-1,1):
            block(f"bench.{sign}","deck",(x+sign*8,floor+1,z-3),(4,2,5))
        socket("meet",(x,floor+4,z),(0,0,1))
    elif key == C:
        # Eight stations form a coalition table with the lake and crater on its face.
        block("map.base","deck",(x+2,floor+2,z),(12,4,10))
        block("lake","ice",(x,floor+4.08,z),(4,.12,6),False)
        block("crater","amber",(x+5,floor+4.08,z-1),(2,.12,2),False)
        for i in range(8):
            px = x+2+(i%4-1.5)*3
            pz = z+(-6 if i<4 else 6)
            block(f"station.{i}","brass",(px,floor+1.5,pz),(2,3,1.5))
        block("briefing","deck",(east-.22,y,z),(.4,9,16))
        for i in range(3):
            block(f"signal.{i}","ice",(east-.5,y,z+(i-1)*4),(.12,4+i,1),False)
        socket("brief",(x+2,floor+6,z),(-1,0,0))
    else:
        # The gym stays empty of obstacles, including in the central dive volume.
        block("sparring","deck",(x,y,north-.11),(24,12,.2),False)
        for i in range(3):
            block(f"bar.{i}","amber",(x+(i-1)*6,y,north-.28),(2,6,.1),False)
        for i in range(-2,3):
            block(f"lane.{i}","ice",(x+6*i,floor+.03,z),(.12,.04,24),False)
        for i in range(-2,3):
            block(f"stride.{i}","ice",(x,floor+.06,z+6*i),(24,.04,.12),False)
        socket("spar",(x,y,z),(0,0,1))
    return dict(key=key,origin=[x,y,z],parts=parts,markers=markers)


def payload():
    return dict(rooms=[build(key) for key in BRANCHES])


if __name__ == "__main__":
    if sys.argv[1:] != ["--write"]:
        sys.exit("Pass --write to bake BranchRooms.json")
    BAKE.write_text(json.dumps(payload(),separators=(',',':')).replace('},{','},\n{')+'\n',encoding="utf8")
