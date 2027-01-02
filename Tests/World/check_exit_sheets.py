"""Pocket sheets for the two new accessible spaces in VeteranRooms."""
import sys
import unittest
from pathlib import Path
from xml.etree import ElementTree
from check_panels import read
from check_veteran_exit import POWER,HEAVY,VENT,BRACE,DRY,OUT

ROOT = Path(__file__).resolve().parents[2]/"docs/World"


def draw(lab):
    data = read("VeteranExit")
    r = read("VeteranRooms")["rooms"][0 if lab else 1]
    title = "The four jobs" if lab else "Dry entrance"
    route = POWER+HEAVY+VENT+BRACE+[(40,-109,-43),(43,-109,-43),(48,-108,-44)] if lab else DRY+OUT[:3]
    marks = [j["veteran"] for j in data["jobs"]] if lab else [DRY[1],DRY[3],OUT[0],OUT[2]]
    names = ["Jackpot","Lt. Tiny","Scout","Conquer"] if lab else ["Hatch","Regroup","Fight","Tank port"]
    s = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 480 740" width="480" height="740">',
         f'<title>{title} • plan and elevation</title>',
         '<rect width="480" height="740" fill="#101d2c"/>',
         '<g font-family="DejaVu Sans,sans-serif" fill="#f2f7ff">']
    def label(x,y,t,size=16,col="#f2f7ff"):
        s.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{col}">{t}</text>')
    label(20,34,"FLYBOYZ    /    THE WAY OUT    •    ATLAS",15,"#6df6c7")
    label(20,79,title,32)
    for i,n in enumerate(names):
        label(20+113*i,114,f"{i+1}  {n}",15,"#ffda8d")
    for axis,mid in [(2,305),(1,568)]:
        plan = axis==2
        label(20,mid-129,"PLAN     +X right   /   +Z up" if plan else "SIDE     +X right   /   +Y up")
        s.append(f'<rect x="16" y="{mid-116}" width="448" height="226" rx="8" fill="#192d41"/>')
        centre = (17,-110,-53) if lab else (-126,-14,21)
        scale = (5.9 if lab else (2.1 if plan else 4.2))
        def point(p):
            return 240+(p[0]-centre[0])*scale,mid-(p[axis]-centre[axis])*scale
        for p in r["parts"]:
            if not lab and not p["key"].startswith(("exit.","east.","north.","end.","floor.","in.","out.","rail.","light.")):
                continue
            x,y = point(p["centre"])
            w,h = (max(1,p["size"][a]*scale) for a in (0,axis))
            c = "#f37562" if p["key"].startswith("move.") else "#ffbb58" if p["key"].startswith("coil.") else "#7f9aab"
            opacity = .12 if w*h>2400 else .62
            s.append(f'<rect x="{x-w/2:.1f}" y="{y-h/2:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{c}" opacity="{opacity}"/>')
        if not lab:
            for k,c in [("team","#94d9ed"),("flies","#f37562")]:
                for p in data["entrance"][k]:
                    x,y = point(p)
                    s.append(f'<circle cx="{x}" cy="{y}" r="4" fill="{c}"/>')
        path = " ".join("%.1f,%.1f"%point(p) for p in route)
        s.append(f'<polyline points="{path}" fill="none" stroke="#6df6c7" stroke-width="3" stroke-dasharray="6 4"/>')
        for i,p in enumerate(marks):
            x,y = point(p)
            u = (72,189,296,405)[i]
            v = mid-91 if lab else mid+86
            s.append(f'<path d="M{u} {v} L{x} {y}" stroke="#ffda8d"/><circle cx="{x}" cy="{y}" r="3" fill="#ffda8d"/>')
            label(u-4,v-6 if lab else v+16,i+1,16,"#ffda8d")
        s.append(f'<path d="M28 {mid+68}h{10*scale}" stroke="white" stroke-width="3"/>')
        label(28,mid+58,"10 U",13)
    label(20,714,"Dashed   /   pilot route",15,"#6df6c7")
    label(220,714,"Red   /   parked obstacles" if lab else "Blue squad   /   red fruit flies",15)
    return "\n".join(s+["</g></svg>"])+"\n"


class Sheets(unittest.TestCase):
    def test_pair(self):
        for lab,name in enumerate(("DryEntrance","FourJobs")):
            svg = draw(lab)
            ElementTree.fromstring(svg)
            self.assertEqual(svg,(ROOT/(name+".svg")).read_text(encoding="utf8"))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        for lab,name in enumerate(("DryEntrance","FourJobs")):
            (ROOT/(name+".svg")).write_text(draw(lab),encoding="utf8")
    else:
        unittest.main()
