"""Settled ring inspection. Copy the seven source rooms, never patch their prefabs."""
from itertools import pairwise
import json
import sys
import bake_branches
import bake_rescue
import bake_rooms
from bake_rooms import centre, gallery, WALL
from damage_survey import PIECES, STATES
from headquarters import A,B,C,E,H,L,T,ROOMS,LINKS,PODS,Box,shell,POOL

OUTPUT = bake_rooms.BAKE.with_name("EscapeRooms.json")
ORDER = (L,E,A,C,T,B,H)
WAKE = tuple(v+d for v,d in zip(PODS["anchor.shiter.pod_05"],(0,0,5)))


def ducts(cells, open_faces):
    """Skin the union, including vertical elbows and the two-way root junction.
    Clip cells at room exteriors first. Omit only the specified terminal planes.
    """
    axes = [sorted({p[i] for c in cells for p in (c.low,c.high)}) for i in range(3)]
    tiles = set()
    for c in cells:
        spans = [range(axis.index(a),axis.index(b)) for axis,a,b in zip(axes,c.low,c.high)]
        tiles.update((i,j,k) for i in spans[0] for j in spans[1] for k in spans[2])
    for tile in sorted(tiles):
        for i in range(3):
            for sign in (-1,1):
                other = list(tile)
                other[i] += sign
                if tuple(other) in tiles:
                    continue
                lo = [axis[j] for axis,j in zip(axes,tile)]
                hi = [axis[j+1] for axis,j in zip(axes,tile)]
                plane = (lo if sign<0 else hi)[i]
                if (i,sign,plane) in open_faces:
                    continue
                lo[i],hi[i] = sorted((plane,plane+sign*WALL))
                yield Box(tuple(lo),tuple(hi))


def passages(rooms,links,exits):
    start = rooms[H].high[2]+WALL
    stop = rooms[B].low[2]-WALL
    names = ("fan","grass","reserve") if exits else ("bunks",)
    ends = {(2,-1,start)}
    if exits:
        ends.update((1,1,links[n].points[-1][1]) for n in names[1:])
    else:
        ends.add((2,1,stop))
    cells = []
    for name in names:
        for c in links[name].cells():
            lo,hi = list(c.low),list(c.high)
            lo[2] = max(start,lo[2])
            if exits:
                if name != "fan":
                    hi[1] = min(hi[1],links[name].points[-1][1])
            else:
                hi[2] = min(stop,hi[2])
            if all(a<b for a,b in zip(lo,hi)):
                cells.append(Box(tuple(lo),tuple(hi)))
    yield from ducts(cells,ends)


def build(key,rooms=ROOMS,links=LINKS):
    source = (bake_rescue if key in (L,E) else
              bake_rooms if key in (A,H) else bake_branches)
    data = source.build(key,rooms,links)
    parts = data["parts"]
    parts[:] = [p for p in parts if not p["key"].startswith(("shell.","leaf.","arrival."))]
    bounds = rooms[key]
    x,y,z = centre(bounds)
    west,floor,south = bounds.low
    east,roof,north = bounds.high

    def add(name,pos,size,tint="brass",solid=True):
        if min(size)<=0:
            raise ValueError(name)
        parts.append(dict(key=name,centre=pos,size=size,tint=tint,solid=solid))

    def box(name,b,tint="deck",solid=True):
        add(name,centre(b),[round(v-u,5) for u,v in zip(b.low,b.high)],tint,solid)

    for i,b in enumerate(shell(key,"ring",rooms,links,WALL)):
        box(f"shell.{i:03}",b,"deck" if b.high[1]<=floor else "steel")
    if key in (T,E):
        route = "screen" if key==T else "battery"
        for i,b in enumerate(gallery(rooms,links,route)):
            box(f"{route}.{i:03}",b)
    if key in (H,B):
        for i,b in enumerate(passages(rooms,links,key==H)):
            box(f"duct.{i:03}",b,"steel")
    # Discontinuous bands on the floor of each level run. A pair marks the reserve.
    runs = {E:("battery",),T:("screen",),B:("bunks",),H:("fan","grass","reserve")}
    for name in runs.get(key,()):
        link = links[name]
        for i,(a,b) in enumerate(pairwise(link.points)):
            if a[1]!=b[1] or max(abs(u-v) for u,v in zip(a,b))<7:
                continue
            along_x = a[0]!=b[0]
            for j in range(2 if name=="reserve" else 1):
                step = j*.7
                pos = ((a[0]+b[0])/2+(step if along_x else 0),a[1]-link.height/2+.04,
                       (a[2]+b[2])/2+(0 if along_x else step))
                size = (.32,.06,4) if along_x else (4,.06,.32)
                add(f"band.{name}.{i}.{j}",pos,size,"ice" if name=="reserve" else "amber",False)
    for name,piece in PIECES.items():
        if piece.owner==key and name!="watch":
            box("wreck."+name,STATES["ring"].boxes()[name],"brass")
    if key in (L,A):
        level = POOL["ring"]
        add("pool.ring",(x,level-.03,z),(east-west,.06,north-south),"ice",False)

    if key==L:
        data["markers"].append(dict(key="wake",centre=WAKE,forward=(0,0,-1)))
        # A dry shelf above the final waterline and a broken return lintel.
        add("ledge",(west+3,-113.5,z),(6,1,10),"deck")
        add("return.jam",(links["lab"].points[-1][0],-109,north-1),(8,8,2),"steel")
        for i in range(3):
            add(f"return.stripe.{i}",(2+2*i,-109,north-2.05),(.6,4,.08),"red",False)
    elif key==E:
        # Under the torn feed to the isolator, or over it west of the battery.
        add("feed",(x-4,y,z-5),(13,2,2))
        add("fracture",(x+2.6,y,z-5),(.2,2.1,2.1),"red",False)
        add("shelf",(west+3,y+2,z-5),(6,1,8),"deck")
    elif key==A:
        watch = PIECES["watch"]
        shift = [b-a for a,b in zip(centre(watch.start),centre(watch.end))]
        for p in parts:
            if p["key"].startswith(("watch","minute.","hour.","dial.")):
                p["centre"] = [v+d for v,d in zip(p["centre"],shift)]
            if p["key"].startswith("cable."):
                p["size"][1] -= 4
                p["centre"][1] += 2
    elif key==C:
        # Two consoles have skidded to the foot of the dark status column.
        for p in parts:
            if p["key"] in ("station.3","station.7"):
                p["centre"] = (east-4,floor+1,z+(3 if p["key"].endswith("3") else -3))
                p["size"] = (3,2,1.5)
            if p["key"]=="signal.2":
                p["tint"]="deck"
    elif key==T:
        _,sy,sz = links["screen"].points[0]
        for i,h in enumerate((2,1,3)):
            add(f"tear.{i}",(west+.5,sy+4+h/2,sz-2+2*i),(1,h,1),"amber")
        add("fallen.rig",(x,floor+3,z),(3,6,14),"steel")
    elif key==B:
        for p in parts:
            if p["key"].startswith(("locker.0","berth.0.","reader.0.")):
                # Quarter turn around X. Berths and lamps now face up.
                u,v,w = p["centre"]
                p["centre"] = (u,floor+north-w,north-9+v-floor)
                a,b,c = p["size"]
                p["size"] = (a,c,b)
    elif key==H:
        for p in parts:
            if p["key"].startswith("lintel."):
                p["tint"] = "ice" if p["key"] in ("lintel.fan","lintel.bunks") else "red"
        for name in ("grass","reserve"):
            end = links[name].points[-1]
            data["markers"].append(dict(key=name,centre=end,forward=(0,1,0)))
            for sign in (-1,1):
                add(f"grate.{name}.{sign}",(end[0]+sign*4.5,end[1],end[2]),(1,.5,9),"amber")
    return data


def payload():
    return dict(rooms=[build(k) for k in ORDER])


if __name__=="__main__":
    if sys.argv[1:] != ["--write"]:
        sys.exit("Pass --write to bake EscapeRooms.json")
    OUTPUT.write_text(json.dumps(payload(),separators=(',',':')).replace('},{','},\n{')+'\n',encoding="utf8")
