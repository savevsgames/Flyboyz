"""Shared blockout authoring helpers. Coordinates are world space."""
import json
from itertools import product
from bake_rooms import BAKE, WALL, centre
from headquarters import Box


def write(name,data):
    BAKE.with_name(name+".json").write_text(
        json.dumps(data,separators=(',',':')).replace('},{','},\n{')+'\n',encoding="utf8")


def block(data,key,pos,size,tint="steel",solid=True):
    if min(size)<=0:
        raise ValueError(key)
    data["parts"].append(dict(key=key,centre=pos,size=size,tint=tint,solid=solid))


def panels(data,name,boxes,tint="deck"):
    for i,b in enumerate(boxes):
        block(data,f"{name}.{i:03}",centre(b),[v-u for u,v in zip(b.low,b.high)],tint)


def skin(cells,openings):
    """External faces of overlapping clear cells. Omit explicit terminal planes."""
    axes = [sorted({p[i] for c in cells for p in (c.low,c.high)}) for i in range(3)]
    tiles = set()
    for c in cells:
        tiles.update(product(*(range(axis.index(a),axis.index(b))
                               for axis,a,b in zip(axes,c.low,c.high))))
    for tile in sorted(tiles):
        for i,sign in product(range(3),(-1,1)):
            other = list(tile)
            other[i] += sign
            if tuple(other) in tiles:
                continue
            lo = [axis[j] for axis,j in zip(axes,tile)]
            hi = [axis[j+1] for axis,j in zip(axes,tile)]
            plane = (lo if sign<0 else hi)[i]
            if (i,sign,plane) in openings:
                continue
            lo[i],hi[i] = sorted((plane,plane+sign*WALL))
            yield Box(tuple(lo),tuple(hi))


def joined_links(bounds,links):
    """Move the quarters elbow past both wall thicknesses behind the hangar."""
    from dataclasses import replace
    from headquarters import H
    q = links["quarters"]
    a,b,c,d = q.points
    z = max(b[2],bounds[H].high[2]+2*WALL+q.width/2)
    return {**links,"quarters":replace(q,points=(a,(*b[:2],z),(*c[:2],z),d))}
