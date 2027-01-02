"""The retreat passes through the rocks. Fire and Mantis must both stay visible."""
import math
import unittest
from check_panels import read
from check_room_bake import solids
from headquarters import swept_hit


class FinaleView(unittest.TestCase):
    def test_retreat(self):
        rooms = [r for r in read("JanuarySites")["rooms"] if r["key"].endswith(("study_duel","study_ranks"))]
        duel = next(r for r in rooms if r["key"].endswith("duel"))
        marks = {m["key"]: m["centre"] for m in duel["markers"]}
        fire = next(p["centre"] for r in rooms for p in r["parts"] if p["key"]=="glow")
        start,end = marks["retreat"],marks["flight.5"]
        eye = [x+9*(x-y)/math.dist(start,end) for x,y in zip(end,start)]
        eye[1] += .4
        for goal in (fire,start,end):
            self.assertFalse(any(swept_hit(eye,goal,box,(.05,.05,.05)) for box in solids(rooms)),goal)
        # Even before panning, fire is within the normal vertical field.
        for goal in (start,end):
            dot = sum((x-z)*(y-z) for x,y,z in zip(goal,fire,eye))
            self.assertGreater(dot/(math.dist(eye,goal)*math.dist(eye,fire)),math.cos(math.radians(31)))
