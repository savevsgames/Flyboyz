"""Orthographic study sheets from the exact Unity review snapshot."""
import json
import math
import sys
import unittest
from pathlib import Path
from xml.etree import ElementTree
from bake_rooms import BAKE

ROOT = Path(__file__).resolve().parents[2]/"docs/World"
DATA = json.loads(BAKE.with_name("AtlasTour.json").read_text())
INK = dict(deck="#4d6882",steel="#7f9aab",brass="#d48e50",ice="#94d9ed",red="#f37562",amber="#ffbb58")
NOTES = [
    ("Button table","Thumb door","button","next",""),
    ("Dojo","Meditation","dojo","meditate","flight."),
    ("Family bed","Mother","sleep","mother","arrival."),
    ("Book cover","Lure","sneak","bait",""),
    ("Questioning","Scout","question","scout","chase."),
    ("Switch","Bypass chute","divert","bypass","low."),
    ("Leg cluster","Flask team","foot.2","flask.1","orbit."),
    ("Troops","Saved basket","troop.0.4.proxy","save","flight."),
    ("Landing","Bed","land","bed","visit."),
    ("Smitty","Stiltz","smitty","stiltz",""),
    ("Bar","Dance floor","bar","tile.3.2","flight."),
    ("Infusion line","Vent","cup.1","vent","flight."),
    ("Reflector","Retreat","reflector","retreat","flight.")]
MINT = "#6df6c7"


def sheet(i,r,stop):
    a,b,key1,key2,prefix = NOTES[i]
    parts = [p for p in r["parts"] if i!=2 or p["centre"][1]>=-1]
    points = {p["key"]:p["centre"] for p in r["parts"]+r["markers"]}
    line = [v for k,v in points.items() if prefix and k.startswith(prefix)]
    if i==6:
        line = [(46+22*math.cos(t/10),8,56+22*math.sin(t/10)) for t in range(64)]
    if not line:
        line = [stop["eye"],stop["target"]]
    s = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 480 850" width="480" height="850">',
         f'<title>{stop["label"]} • plan and elevation</title>',
         '<rect width="480" height="850" fill="#101d2c"/>',
         '<g font-family="DejaVu Sans,sans-serif" fill="#f2f7ff">']
    def label(x,y,t,size=15,col="#f2f7ff"):
        s.append(f'<text x="{x}" y="{y}" fill="{col}" font-size="{size}">{t}</text>')
    label(24,33,f'FLYBOYZ    /    FIELD STUDY    {i+1:02}    •    ATLAS',14,MINT)
    label(24,74,stop["label"],31)
    label(24,108,"1   "+a,17,"#ffda8d")
    label(248,108,"2   "+b,17,"#ffda8d")
    for u,v,y,h,title in [(0,2,161,344,"PLAN     +X right   /   +Z up"),(2,1,588,166,"SIDE     +Z right   /   +Y up")]:
        label(24,y-14,title)
        def extent(axis):
            return (min([p["centre"][axis]-p["size"][axis]/2 for p in parts]+[p[axis] for p in line]),
                    max([p["centre"][axis]+p["size"][axis]/2 for p in parts]+[p[axis] for p in line]))
        l,rt = extent(u)
        d,t = extent(v)
        scale = min(410/(rt-l),(h-16)/(t-d))
        def pos(p):
            return (240+(p[u]-(l+rt)/2)*scale,y+h/2-(p[v]-(d+t)/2)*scale)
        s.append(f'<rect x="20" y="{y}" width="440" height="{h}" rx="8" fill="#192d41"/>')
        for p in sorted(parts,key=lambda p:-p["size"][u]*p["size"][v]):
            x,z = pos(p["centre"])
            w,ht = (max(1,p["size"][j]*scale) for j in (u,v))
            opacity = .18 if w*ht>8000 else .7
            s.append(f'<rect x="{x-w/2:.1f}" y="{z-ht/2:.1f}" width="{w:.1f}" height="{ht:.1f}" fill="{INK[p["tint"]]}" fill-opacity="{opacity}" stroke="#0c1926" stroke-width=".65"/>')
        path = " ".join("%.1f,%.1f"%pos(p) for p in line)
        s.append(f'<polyline points="{path}" fill="none" stroke="{MINT}" stroke-width="3" stroke-dasharray="6 4"/>')
        prev = None
        for n,k in enumerate((key1,key2),1):
            x,z = pos(points[k])
            if prev and math.dist(prev,(x,z))<26:
                original = (x,z)
                x = prev[0]+30 if prev[0]<400 else prev[0]-30
                s.append(f'<path d="M{original[0]} {original[1]}L{x} {z}" stroke="#ffda8d"/>')
            prev = (x,z)
            s.append(f'<circle cx="{x:.1f}" cy="{z:.1f}" r="11" fill="#ffda8d"/>')
            label(round(x)-5,round(z)+5,n,16,"#101d2c")
        width = 10 if scale<10 else 5
        s.append(f'<path d="M24 {y+h+15}h{width*scale:.2f}" stroke="#eff6ff" stroke-width="3"/>')
        label(round(34+width*scale),y+h+20,str(width)+" U",13)
    label(24,815,"Dashed   /   "+("Flight line" if prefix else "View direction"),15,MINT)
    label(288,815,"1 U = 1 adult fly",15)
    return "\n".join(s+["</g></svg>"])+"\n"


def outputs():
    index = ["# Flyboyz · pocket atlas","",
             "Each phone sheet pairs a plan and a side elevation at independent scales. Surfaces overlap transparently. The attic sheet omits the separate downstairs flashback. Numbers identify landmarks in both projections. Choose a stop below.",""]
    for i,(r,stop) in enumerate(zip(DATA["rooms"],DATA["stops"])):
        name = "Study"+str(i+1).zfill(2)+".svg"
        index.append(f'- [{i+1:02} · {stop["label"]}]({name})')
        yield ROOT/name,sheet(i,r,stop)
    index.extend(["","P3-PLATES-01 · Original diagrams by ATLAS with ChatGPT/Codex for Greg, January 2, 2027. Python 3.12, no imported graphics, seed or embedded fonts. Source P3-TOUR-01. Run python Tests/World/check_plates.py --write then without --write. Outputs this index and Study01.svg through Study13.svg alongside City.svg. Disclose AI assistance."])
    yield ROOT/"PocketAtlas.md","\n".join(index)+"\n"


class Plates(unittest.TestCase):
    def test_all(self):
        self.assertEqual(len(DATA["rooms"]),len(NOTES))
        for path,body in outputs():
            self.assertEqual(path.read_text(encoding="utf8"),body)
            if path.suffix==".svg":
                ElementTree.fromstring(body)
                self.assertEqual(body.count("<circle "),4)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        for path,body in outputs():
            path.write_text(body,encoding="utf8")
    else:
        unittest.main()
