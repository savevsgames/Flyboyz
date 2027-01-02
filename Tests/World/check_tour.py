"""Bundle exact source rooms so a review never needs a stack of branches."""
import json
import sys
import unittest
from bake_rooms import BAKE
from check_room_bake import solids
from headquarters import swept_hit
from survey_shapes import write

# The club interior, ranks and rim share a frame and spacing.
STOPS = [
    ("MittStudy","proposal_mitt","Safehouse",(0,11,17),(0,5,34)),
    ("JanuarySites","study_bench","Cage dojo",(30,22,36),(28,4,17)),
    ("AtticStudy","study_attic","Family attic",(46,25,8),(46,12,58)),
    ("Frontiers","proposal_home","Kitchen crossing",(0,13,5),(2,10,54)),
    ("StallStudy","study_stall","Fruit stall",(13,20,21),(27,8,45)),
    ("MillStudy","study_mill","Ant grain mill",(39,23,8),(48,20,54)),
    ("LiftStudy","study_lift","Mountain lift",(68,32,13),(46,15,67)),
    ("FarmStudy","study_farm","Local farms",(100,21,3),(119,26,58)),
    ("WardStudy","study_ward","Clock ward",(26,13,19),(26,4,43)),
    ("Frontiers","proposal_club","Recruitment line",(25,20,48),(6,9,76)),
    ("JanuarySites","study_floor","Club floor",(78,24,12),(51,14,62)),
    ("JanuarySites","study_ranks","Infusion chambers",(75,38,218),(75,18,270)),
    ("JanuarySites","study_duel","Crater rim",(207,18,246),(141,79,304)),
]
FILE = "AtlasTour"


def source(file,key):
    path = BAKE.with_name(file+".json")
    rows = json.loads(path.read_text())["rooms"]
    return next(r for r in rows if r["key"]=="room.shiter."+key)


def pack():
    return dict(rooms=[source(f,k) for f,k,*_ in STOPS],stops=[
        dict(source=f,key=k,label=label,eye=p,target=q,offset=[min(i,10)*512,0,0])
        for i,(f,k,label,p,q) in enumerate(STOPS)])


class Tour(unittest.TestCase):
    def test_snapshot(self):
        data = json.loads(BAKE.with_name(FILE+".json").read_text())
        self.assertEqual(len(data["rooms"]),len(STOPS))
        self.assertEqual(len(data["stops"]),len(STOPS))
        for i,(f,k,label,p,q) in enumerate(STOPS):
            r = data["rooms"][i]
            self.assertEqual(r["key"],"room.shiter."+k)
            self.assertEqual(data["stops"][i],dict(source=f,key=k,label=label,eye=list(p),
                             target=list(q),offset=[min(i,10)*512,0,0]))
            self.assertTrue(all(-128<t["centre"][0]-t["size"][0]/2 and
                                t["centre"][0]+t["size"][0]/2<384 for t in r["parts"]))
            for b in solids([r]):
                self.assertFalse(swept_hit(p,p,b,(.25,.25,.25)),(label,b))


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(FILE,pack())
    elif sys.argv[1:]==["--verify"]:
        unittest.TestCase().assertEqual(json.loads(BAKE.with_name(FILE+".json").read_text()),
                                        json.loads(json.dumps(pack())))
    else:
        unittest.main()
