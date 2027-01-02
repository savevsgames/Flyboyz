"""Checkpoint transforms in each study's own frame. No scene or save order."""
import json
import math
from pathlib import Path
import re
import sys
import unittest
from check_panels import read
from check_room_bake import solids
from headquarters import BODIES,Box,swept_hit
from survey_shapes import write

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT/"docs/StoryProgress.md"
FILE = "CheckpointSurvey"
E,W,N,S = (1,0,0),(-1,0,0),(0,0,1),(0,0,-1)
SITES = {
    "gate": ("JoinedOpeningRooms","hangar"),
    "gym": ("JoinedOpeningRooms","training"),
    "ceremony": ("JoinedOpeningRooms","serum_lab"),
    "pods": ("RescueRooms","serum_lab"),
    "jobs": ("VeteranRooms","serum_lab"),
    "fight": ("VeteranRooms","hangar"),
    "park": ("Park","park"),
    "mitt": ("MittStudy","proposal_mitt"),
    "bench": ("JanuarySites","study_bench"),
    "attic": ("AtticStudy","study_attic"),
    "basket": ("StallStudy","study_stall"),
    "mill": ("MillStudy","study_mill"),
    "lift": ("LiftStudy","study_lift"),
    "farm": ("FarmStudy","study_farm"),
    "ward": ("WardStudy","study_ward"),
    "fence": ("Frontiers","proposal_club"),
    "club": ("JanuarySites","study_floor"),
    "rim": ("JanuarySites","study_duel"),
    "rail": ("RailSpy","curtain_rail"),
}
# For rows with several facts each fact gets an independent socket.
POCKETS = {
    "opening.arrival": ("gate",(31,-14,0),W),
    "opening.scan": ("gate",(5,-14,0),W),
    "opening.briefing": ("gym",(20,-76,43),N),
    "opening.training": ("ceremony",(12.5,-117,-55),S),
    "opening.ceremony": ("ceremony",(12.5,-117,-58),S),
    "opening.seal": ("pods",(12.5,-117,-60),N),
    "opening.rescue": ("pods",(12.5,-117,-53.5),N),
    "rescue.coils": ("jobs",(19,-108,-46),E),
    "rescue.pipe": ("jobs",(27,-108,-44),E),
    "rescue.release": ("jobs",(37,-108,-44),E),
    "rescue.door": ("jobs",(43,-108,-44),E),
    "rescue.reunion": ("fight",(-150,-14,0),E),
    "rescue.ambush": ("fight",(-108,-14,0),E),
    "opening.surface": ("park",(-166,14,74),W),
    "story.title": ("mitt",(0,8,6),N),
    "jackpot.staff": ("rail",(-10,0,0),E),
    "story.rail_leak": ("mitt",(10,12,62),N),
    "lab.breakout": ("bench",(106,6,66),E),
    "story.archive": ("attic",(46,23,10),N),
    "attic.home": ("attic",(19,7.5,57),E),
    "attic.leave": ("mitt",(0,8,12),N),
    "jackpot.pebble": ("mitt",(10,12,58),N),
    "jackpot.reel": ("mitt",(10,12,63),N),
    "basket.caught": ("basket",(27,6,54),N),
    "basket.clue": ("basket",(48,11,68),N),
    "mill.stopped": ("mill",(46,12,44),W),
    "story.mill_exit": ("lift",(46,8,6),N),
    "lift.stiltz": ("lift",(78,9,66),N),
    "story.lift_exit": ("farm",(100,16,3),N),
    "story.farm_lost": ("ward",(26,9,6),N),
    "story.ward": ("ward",(26,9,11),S),
    "rally.veteran_01": ("mitt",(-6,8,31),E),
    "rally.veteran_02": ("mitt",(-3,8,37),S),
    "rally.veteran_03": ("mitt",(3,8,37),S),
    "rally.veteran_04": ("mitt",(6,8,31),W),
    "story.call": ("fence",(0,10,18),N),
    "club.entered": ("club",(75,16,5),N),
    "club.escaped": ("rim",(182,29,274),E),
    "story.mantis_retreat": ("rim",(207,18,246),W),
    "story.complete": ("rim",(190,22,274),E),
}
RALLY = ["event.rally.veteran_%02d"%i for i in range(1,5)]


def payload():
    rows = []
    for event,(site,p,f) in sorted({**POCKETS,"rally.all":("fence",(-26,10,10),N)}.items()):
        source,key = SITES[site]
        derived = event=="rally.all"
        fact = "" if derived else "event."+event
        rows.append(dict(key="checkpoint."+(event if derived else fact),eventId=fact,
                         requires=RALLY if derived else [],source=source,
                         room=key if site=="rail" else "room.shiter."+key,centre=p,forward=f))
    return dict(rows=rows)


def table(text):
    body = text.split("## Milestones and checkpoints")[1].split("Notes:")[0]
    facts = []
    derived = 0
    for line in body.splitlines():
        if not line.startswith("|") or "Chapter ·" in line or "---" in line:
            continue
        cell = line.split("|")[3]
        ids = re.findall(r"`(event\.[a-z0-9_.]+)`",cell)
        if "worked out from the four" in cell:
            derived += 1
        elif ids==RALLY[:1] and "_04" in cell:
            facts.extend(RALLY)
        elif ids:
            facts.extend(ids)
        else:
            raise ValueError(line)
    return facts,derived


class Pockets(unittest.TestCase):
    def test_contract(self):
        data = read(FILE)
        self.assertEqual(data,json.loads(json.dumps(payload())))
        rows = data["rows"]
        self.assertEqual(len({r["key"] for r in rows}),len(rows))
        events = [r["eventId"] for r in rows if r["eventId"]]
        self.assertEqual(len(events),len(set(events)))
        self.assertEqual([r["requires"] for r in rows if not r["eventId"]],[RALLY])
        if SOURCE.exists():
            expected,derived = table(SOURCE.read_text(encoding="utf8"))
            self.assertCountEqual(events,expected)
            self.assertEqual(derived,1)
        else:  # Temporary #219 inspection parent predates StoryProgress.
            self.assertEqual(len(events),40)
        names = json.loads((ROOT/"docs/Names.json").read_text(encoding="utf8"))
        self.assertFalse(set(events)-set(names["event"]))

    def test_safety(self):
        for row in payload()["rows"]:
            p,f = row["centre"],row["forward"]
            self.assertEqual(math.hypot(*f),1)
            q = tuple(a+.75*b for a,b in zip(p,f))
            if row["source"]=="RailSpy":
                boxes = [Box((x-3,-3.5,1.75),(x+3,1.5,2.25)) for x in (-10,0,10)]
                boxes.append(Box((-22,-2.6,-.8),(22,-1,.8)))
            else:
                r = next(r for r in read(row["source"])["rooms"] if r["key"]==row["room"])
                boxes = list(solids([r]))
            if row["source"]=="LiftStudy":
                boxes.append(Box((30,0,36),(62,15,76)))
            for body in BODIES.values():
                for b in boxes:
                    self.assertFalse(swept_hit(p,q,b,body),(row["key"],b))

    def test_threats(self):
        d = read("VeteranExit")
        for k,(site,p,f) in POCKETS.items():
            if site=="jobs":
                self.assertGreater(p[1]-.9,-116)
                for j in d["jobs"]:
                    if j["size"]:
                        a,b = j["obstacle"],j["rest"]
                        lo = tuple(min(x,y)-v/2 for x,y,v in zip(a,b,j["size"]))
                        hi = tuple(max(x,y)+v/2 for x,y,v in zip(a,b,j["size"]))
                        self.assertFalse(swept_hit(p,p,Box(lo,hi),BODIES["adult"]),k)
            if site=="mill":
                for g in ((54,12,24),(69,17,109)):
                    self.assertGreater(math.dist(p,g),18)
            if site=="bench":
                guard = next(r for r in read("CoverSurvey")["guards"] if r["room"].endswith("bench"))
                self.assertGreater(math.dist(p,guard["eye"]),18)
            if site=="attic":
                for m in read("AtticStudy")["rooms"][0]["markers"]:
                    if m["key"].startswith(("spider.","moth.")):
                        self.assertGreater(math.dist(p,m["centre"]),3)
            if site=="fight":
                self.assertGreater(min(math.dist(p,x) for x in d["entrance"]["flies"]),10)
            if site=="farm":
                farm = read("FarmStudy")
                self.assertGreater(min(v[2] for v in farm["swarm"])-4.5-p[2],25)


if __name__=="__main__":
    if sys.argv[1:]==["--write"]:
        write(FILE,payload())
    else:
        unittest.main()
