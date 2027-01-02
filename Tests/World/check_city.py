"""Draw the city board from map coordinates. No graphics dependency."""
from html import escape
import json
from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[2]/"docs/World"
DATA = json.loads((ROOT/"City.json").read_text(encoding="utf8"))
SITES = DATA["sites"]
ROUTES = DATA["routes"]
INK = "#102c35"
CREAM = "#fff3d6"
COLORS = dict(main="#c54823",clue="#006378",option="#735768")


def draw():
    items = ['<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="800" viewBox="0 0 1200 800">',
             '<title>Quarryton. Proposed flight routes between mountains, lake and crater.</title>']
    def path(d,color,width=0,dash="none"):
        items.append(f'<path d="{d}" fill="{"none" if width else color}" stroke="{color}" stroke-width="{width}" stroke-linejoin="round" stroke-dasharray="{dash}"/>')
    def label(x,y,s,size=16,color=INK,anchor="middle",weight=700):
        items.append(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="DejaVu Sans,sans-serif" font-weight="{weight}" font-size="{size}" fill="{color}">{escape(s)}</text>')
    def rect(x,y,w,h,color,rad=0):
        items.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rad}" fill="{color}"/>')
    rect(0,0,1200,800,"#efe5cb")
    for x in range(225,970,66):
        path(f"M{x} 155 l-100 510","#ded3b7",3)
    for y in range(190,613,55):
        path(f"M150 {y} l900 80","#ded3b7",3)
    path("M0 70 H300 L190 180 Q110 240 184 335 T109 501 L180 730 H0Z","#75b8be")
    for y in range(366,468,20):
        path(f"M16 {y} q15 -6 32 0 t32 0 t32 0","#badecf",3)
    label(65,523,"LAKE",16)
    for x,h in enumerate([85,66,110,84,70,120,92,77,104,82,64,108]):
        a=x*110-55
        path(f"M{a} 75 L{a+68} {75+h} L{a+165} 75Z","#8ca294")
        path(f"M{a+60} 79 l12 {h-19} l20 -35","#66897d",3)
    label(600,128,"M O U N T A I N S",16)
    for radius,fill in [(124,"#c99868"),(108,"#ecc58d"),(85,"#ae805b"),(67,"#dbae7c")]:
        items.append(f'<circle cx="1100" cy="379" r="{radius}" fill="{fill}"/>')
    label(1100,385,"CRATER")
    for i in range(10):
        x=300+i*53
        path(f"M{x} 706 l70 -113","%s"%("#87a16d" if i%2 else "#a6b67b"),40)
    rect(0,0,1200,82,INK)
    label(38,55,"QUARRYTON",38,CREAM,"start")
    label(375,51,"I8   /   PROPOSED FLIGHT ROUTES",18,CREAM,"start")
    label(1160,51,"NORTH ↑    /    NOT TO SCALE",15,CREAM,"end")
    for child,parent in DATA["inside"].items():
        x,y = SITES[parent][:2]
        rect(x-118,y-47,236,SITES[child][1]-y+94,"#c7bba4",20)
    for a,b,mode,_,_ in ROUTES:
        x,y = SITES[a][:2]
        u,v = SITES[b][:2]
        bends = "".join(f" L{px} {py}" for px,py in DATA["via"].get(a+":"+b,[]))
        d = f"M{x} {y}{bends} L{u} {v}"
        path(d,CREAM,12)
        path(d,COLORS[mode],6,dict(main="none",clue="14 6",option="4 7")[mode])
    # The mitt appears twice in the story. Point out which leg brings the kid back.
    path("M324 406 l-5 14 16 -3Z",COLORS["main"])
    label(371,431,"Back to mitt",13,INK)
    for key,(x,y,title,cue,*_) in SITES.items():
        w = max(168,len(title)*10+45)
        rect(x-w/2,y-34,w,68,INK,9)
        label(x,y-6,f"{DATA['ids'][key]}  {title}",16,CREAM)
        label(x,y+17,cue,14,"#a7d9d2",weight=400)
    rect(0,723,1200,77,INK)
    for i,(k,c) in enumerate(COLORS.items()):
        x=37+i*389
        rect(x,750,51,20,CREAM,3)
        path(f"M{x+5} 760 h41",c,5,["none","10 4","3 4"][i])
        label(x+64,766,["Core route","Inside the club","Optional connection"][i],17,CREAM,"start")
    return "\n".join(items+["</svg>",""])


class City(unittest.TestCase):
    def test_board(self):
        from xml.etree import ElementTree as ET
        ET.fromstring(draw())
        self.assertEqual(draw(),(ROOT/"City.svg").read_text(encoding="utf8"))
        self.assertEqual(SITES["home"][4:],[80,36,96])
        self.assertEqual(SITES["club"][4:],[84,42,96])
        for a,b,kind,_,length in ROUTES:
            self.assertIn(a,SITES)
            self.assertIn(b,SITES)
            self.assertIn(kind,COLORS)
            self.assertGreaterEqual(length,12 if kind=="clue" else 120)

    def test_routes(self):
        core = [(a,b) for a,b,kind,_,_ in ROUTES if kind!="option"]
        seq = "park safehouse lab attic safehouse home capture mill ridge crops ward club army rim".split()
        self.assertEqual(core,list(zip(seq,seq[1:])))
        self.assertFalse(any(a=="lab" and b=="club" for a,b,*_ in ROUTES))
        self.assertEqual(DATA["inside"],{"army":"club"})
        self.assertEqual(set(SITES),set(DATA["ids"]))
        self.assertEqual(len(set(DATA["ids"].values())),len(SITES))
        self.assertEqual(SITES["attic"][4:],[92,46,112])
        self.assertEqual([b for a,b,*_ in ROUTES if a=="lab"],["attic"])
        self.assertEqual(SITES["safehouse"][4:],[42,22,68])
        self.assertEqual(SITES["army"][4:],[144,64,196])


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        (ROOT/"City.svg").write_text(draw(),encoding="utf8")
    else:
        unittest.main()
