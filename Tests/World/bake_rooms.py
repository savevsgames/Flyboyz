"""Bake the two intact survey rooms, independent of the short training route."""
import json
from itertools import pairwise
from pathlib import Path
import sys

from headquarters import A, H, ROOMS, LINKS, Box, platforms, shell

BAKE = Path(__file__).resolve().parents[2] / "Unity/Assets/Flyboyz/Editor/Generation/SurveyRooms.json"
WALL = .5


def gallery(rooms, links, name="arrival"):
    """Boundary of a level passage between opposing room faces, in either X or Z."""
    link = links[name]
    axis = next(i for i,d in enumerate(next(link.terminals())[1]) if d)
    if axis not in (0,2):
        raise ValueError("Expected horizontal departure")
    def orient(box):
        if axis == 0:
            return box
        return Box(box.low[::-1],box.high[::-1])
    cells = [orient(c) for c in link.cells()]
    first,second = sorted((orient(rooms[n]) for n in (link.source,link.destination)),
                          key=lambda box:box.low[0])
    for panel in gallery_panels(cells,first.high[0]+WALL,second.low[0]-WALL):
        yield orient(panel)


def gallery_panels(cells, low, high):
    floor, roof = cells[0].low[1], cells[0].high[1]
    if low >= high or any((c.low[1], c.high[1]) != (floor, roof) for c in cells):
        raise ValueError("Gallery needs a positive gap and level floor")
    xs = sorted({low, high} | {p[0] for c in cells for p in (c.low,c.high) if low < p[0] < high})
    zs = sorted({p[2] for c in cells for p in (c.low,c.high)})
    tiles = {(i,j) for i,(x,X) in enumerate(pairwise(xs)) for j,(z,Z) in enumerate(pairwise(zs))
             if any(c.contains(((x+X)/2, floor, (z+Z)/2)) for c in cells)}
    for i,j in sorted(tiles):
        x,X = xs[i:i+2]
        z,Z = zs[j:j+2]
        yield Box((x,floor-WALL,z),(X,floor,Z))
        yield Box((x,roof,z),(X,roof+WALL,Z))
        if i and (i-1,j) not in tiles:
            yield Box((x-WALL,floor,z),(x,roof,Z))
        if X < high and (i+1,j) not in tiles:
            yield Box((X,floor,z),(X+WALL,roof,Z))
        if (i,j-1) not in tiles:
            yield Box((x,floor,z-WALL),(X,roof,z))
        if (i,j+1) not in tiles:
            yield Box((x,floor,Z),(X,roof,Z+WALL))


def centre(box):
    return [(a+b)/2 for a,b in zip(box.low,box.high)]


def build(key, rooms=ROOMS, links=LINKS):
    parts, markers = [], []
    bounds = rooms[key]
    origin = centre(bounds)

    def part(name, box, tint, solid=True):
        size = [round(b-a,5) for a,b in zip(box.low,box.high)]
        if min(size) <= 0:
            raise ValueError(name)
        parts.append(dict(key=name,centre=centre(box),size=size,tint=tint,solid=solid))

    def paint(name, point, size, tint):
        a = tuple(x-s/2 for x,s in zip(point,size))
        b = tuple(x+s/2 for x,s in zip(point,size))
        part(name,Box(a,b),tint,False)

    for i,box in enumerate(shell(key,"intact",rooms,links,WALL)):
        tint = "deck" if box.high[1] <= bounds.low[1] else "steel"
        part(f"shell.{i:03}",box,tint)
    if key == H:
        for i,box in enumerate(gallery(rooms,links)):
            part(f"arrival.{i:03}",box,"deck")
    for name,link in links.items():
        for node,(point,direction,_) in zip((link.source,link.destination),link.terminals()):
            if node != key:
                continue
            axis = next(i for i,v in enumerate(direction) if v)
            edge = bounds.high if direction[axis] > 0 else bounds.low
            pos = list(point)
            pos[axis] = edge[axis]
            markers.append(dict(key=name,centre=pos,forward=direction))
            # A closed emergency route gets a different coloured lintel.
            if axis != 1:
                pos = pos.copy()
                pos[axis] -= .05*direction[axis]
                pos[1] += link.height/2+.25
                size = [link.width,.35,link.width]
                size[axis] = .08
                paint("lintel."+name,pos,size,"amber" if "intact" in link.phases else "red")
    for name,box in platforms().items():
        if not bounds.contains(centre(box)):
            continue
        part(name,box,"brass" if name == "watch" else "deck")
        x,y,z = centre(box)
        if name in ("arrival_pad","star","balcony"):
            for sign in (-1,1):
                paint(name+".edge."+str(sign),(x,box.high[1]+.03,z+sign*(box.high[2]-z-.3)),
                      (box.high[0]-box.low[0]-.6,.05,.17),"amber")
        if name == "watch":
            for sign in (-1,1):
                face = z+sign*(box.high[2]-z+.03)
                paint("dial."+str(sign),(x,y,face),(5.4,5.4,.05),"deck")
                paint("minute."+str(sign),(x,y+1,face+sign*.05),(.15,2,.04),"ice")
                paint("hour."+str(sign),(x+.7*sign,y,face+sign*.05),(1.4,.18,.04),"amber")
                length = bounds.high[1]-box.high[1]
                paint("cable."+str(sign),(x+sign*2,box.high[1]+length/2,z),(.14,length,.14),"brass")
    if key == A:
        # Three large visual references at different elevations. Stay flush with the walls.
        east = bounds.high[0]-.12
        crest_y = bounds.high[1]-14
        paint("landmark.crest",(east,crest_y,origin[2]),(.2,6,3),"amber")
        for side in (-1,1):
            for tier in range(3):
                span = 8-2*tier
                paint(f"landmark.wing.{side}.{tier}",
                      (east,crest_y+2-2*tier,origin[2]+side*(2.2+span/2)),(.2,1.1,span),"amber")
        # A vertical gauge on the west return wall. Longer ticks every 20 U.
        west = bounds.low[0]+.12
        for i in range(1,int((bounds.high[1]-bounds.low[1])/10)+1):
            level = bounds.low[1]+10*i
            if level >= bounds.high[1]-.5:
                break
            paint(f"landmark.gauge.{i}",(west,level,bounds.low[2]+7),
                  (.2,.8,8 if i%2==0 else 4),"ice")
        # Outline the lowest dry edge of the sump so a steep dive has a floor reference.
        x,z = origin[0],origin[2]
        level = bounds.low[1]+.12
        for side in (-1,1):
            paint(f"landmark.sump.x.{side}",(x+side*9,level,z),(1,.2,17),"red")
            paint(f"landmark.sump.z.{side}",(x,level,z+side*9),(19,.2,1),"red")
    for i,sign in enumerate((-1,1)):
        x = origin[0]+sign*(bounds.high[0]-origin[0])/2
        paint(f"lamp.{i}",(x,bounds.high[1]-.07,origin[2]),(1,.12,8),"ice")
        markers.append(dict(key=f"light.{i}",centre=(x,bounds.high[1]-1,origin[2]),forward=(0,-1,0)))
    return dict(key=key,origin=origin,parts=parts,markers=markers)


def payload():
    return {"rooms":[build(H),build(A)]}


if __name__ == "__main__":
    if sys.argv[1:] != ["--write"]:
        sys.exit("Pass --write to update SurveyRooms.json")
    BAKE.write_text(json.dumps(payload(),separators=(',',':')).replace('},{','},\n{')+'\n',encoding="utf8")
