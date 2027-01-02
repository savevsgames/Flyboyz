"""Resolve coincident, same-facing cube patches at authoring time."""
import math


def bounds(part):
    return tuple((round(c-d/2,6),round(c+d/2,6)) for c,d in zip(part["centre"],part["size"]))


def coincident(a,b):
    # Strict positive intersection excludes touching edges and back-to-back faces.
    return (all(min(u,v)>max(l,k) for (l,u),(k,v) in zip(a,b))
            and any(p==q for i,j in zip(a,b) for p,q in zip(i,j)))


def subtract(a,b):
    """Peel up to six exterior slabs. The intersection already belongs to b."""
    core = list(a)
    for i,((lo,hi),(left,right)) in enumerate(zip(a,b)):
        if lo<left:
            yield (*core[:i],(lo,left),*core[i+1:])
        if right<hi:
            yield (*core[:i],(right,hi),*core[i+1:])
        core[i] = (max(lo,left),min(hi,right))


def finish(room):
    # Reserve the smallest panels first. Otherwise larger neighbours
    # can consume an elbow return entirely. Restore source order below.
    parts = room["parts"]
    order = {p["key"]:i for i,p in enumerate(parts)}
    fixed = []
    for part in sorted(parts,key=lambda p:math.prod(p["size"])):
        if part["key"].startswith("hour."):
            # Stack the hour hand just above the minute hand on both watch faces.
            x,y,z = part["centre"]
            part["centre"] = (x,y,round(z+.05*int(part["key"].split(".")[-1]),4))
        a = bounds(part)
        pieces = [a]
        # A new cut can expose another matching plane. Rescan just those pieces.
        clear = []
        while pieces:
            piece = pieces.pop()
            hit = next((b for p,b in fixed if p["solid"]==part["solid"] and coincident(piece,b)),None)
            if hit is None:
                clear.append(piece)
            else:
                pieces.extend(subtract(piece,hit))
        if not clear:
            raise ValueError("Buried part "+part["key"])
        if clear==[a]:
            fixed.append((part,a))
            continue
        for i,b in enumerate(clear):
            key = part["key"] if not i else part["key"]+".cut."+str(i)
            fixed.append((dict(part,key=key,centre=[(l+h)/2 for l,h in b],
                               size=[round(h-l,6) for l,h in b]),b))
    room["parts"] = sorted((p for p,b in fixed), key=lambda p:order[p["key"].split(".cut.")[0]])
