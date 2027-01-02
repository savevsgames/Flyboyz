"""Check the provisional P3 survey. Does not generate any additional Unity rooms."""
import json
import unittest
from dataclasses import replace
from itertools import combinations
from pathlib import Path
from headquarters import (A,H,B,T,E,C,L,ROOMS,LINKS,PODS,TANK,PHASES,BODIES,
                          INBOUND,OUTBOUND,HOLD,HOOK,FORK,REUNION,CROSSING,follow,flood)


class Survey(unittest.TestCase):
    def test_registry_and_pods(self):
        names = json.loads((Path(__file__).resolve().parents[2]/"docs/Names.json").read_text())
        self.assertTrue(ROOMS.keys() <= set(names["room"]))
        self.assertTrue(PODS.keys() <= set(names["anchor"]))
        self.assertEqual(len(PODS),5)
        for pos in PODS.values():
            self.assertTrue(ROOMS[L].contains(pos,(1.5,3,2)))
        self.assertTrue(all(ROOMS[A].contains(p,BODIES["adult"]) for p in HOOK))
        for a,b in combinations([*ROOMS.values(),TANK],2):
            self.assertFalse(a.intersects(b))

    def test_ports_and_unintended_intersections(self):
        for key,link in LINKS.items():
            for node,(point,normal,out) in zip((link.source,link.destination),link.terminals()):
                self.assertEqual(sum(abs(n) for n in normal),1)
                self.assertNotEqual(point,out)
                if node in ROOMS:
                    self.assertTrue(ROOMS[node].contains(point,BODIES["adult"]),key)
            for cell in link.cells():
                for node,room in ROOMS.items():
                    if node not in (link.source,link.destination):
                        self.assertFalse(cell.intersects(room),(key,node))
                if key != "intake":
                    self.assertFalse(cell.intersects(TANK),key)
        for (key,a),(other,b) in combinations(LINKS.items(),2):
            common = {a.source,a.destination} & {b.source,b.destination}
            if common & {"hold","fork","root"}:
                continue
            self.assertFalse(any(x.intersects(y) for x in a.cells() for y in b.cells()),(key,other))

    def test_shared_junctions(self):
        for key in ("hold","fork","root"):
            points = set()
            for link in LINKS.values():
                if link.source == key:
                    points.add(link.points[0])
                if link.destination == key:
                    points.add(link.points[-1])
            self.assertEqual(len(points),1,key)
        # The gallery cannot intersect the tank underneath the dry sleeve.
        for box in LINKS["intake"].cells():
            if box.intersects(TANK):
                self.assertGreater(box.low[1],-28)
        for link in LINKS.values():
            for (point,_,approach), cell in zip(link.terminals(),(next(link.cells()),list(link.cells())[-1])):
                self.assertTrue(cell.contains(approach,BODIES["adult"]))
                self.assertTrue(cell.contains(point,BODIES["adult"]))

    def test_opening_and_escape(self):
        for body in BODIES.values():
            self.assertEqual(follow("seat",INBOUND,"intact",body),L)
            self.assertEqual(follow(L,("staging",),"rescue",body),"hold")
            self.assertEqual(follow("hold",("leaf","service"),"released",body),E)
            self.assertEqual(follow(E,("battery","watch","watch"),"released",body),A)
            for exit_key in ("grass","reserve"):
                self.assertEqual(follow(A,OUTBOUND[4:]+(exit_key,),"ring",body),"daylight")
                self.assertEqual(follow("daylight",(exit_key,)+OUTBOUND[::-1]+("leaf","staging"),"ruin",body),L)
            for phase in PHASES[1:]:
                with self.assertRaisesRegex(ValueError,"closed"):
                    follow(H,("intake",),phase,body)
        for phase in ("intact","rescue"):
            with self.assertRaisesRegex(ValueError,"closed"):
                follow("hold",("leaf",),phase,BODIES["adult"])

    def test_bypass_measurements_do_not_grant_access(self):
        self.assertEqual(len(set(HOLD)),4)
        staging = list(LINKS["staging"].cells())
        for p in HOLD:
            self.assertTrue(any(c.contains(p,BODIES["adult"]) for c in staging))
        self.assertEqual(LINKS["service"].points[:2],(FORK,REUNION))
        self.assertAlmostEqual(CROSSING.high[0]-CROSSING.low[0],.6)
        self.assertAlmostEqual(CROSSING.high[1]-CROSSING.low[1],LINKS["slot"].height)
        self.assertAlmostEqual(CROSSING.high[2]-CROSSING.low[2],LINKS["slot"].width)
        for body in BODIES.values():
            self.assertEqual(follow("hold",("slot",),"rescue",body),"fork")
            self.assertEqual(follow("fork",("slot",),"rescue",body),"hold")

    def test_impossible_bore(self):
        links = dict(LINKS, intake=replace(LINKS["intake"],width=.9))
        self.assertEqual(follow("seat",INBOUND,"intact",BODIES["kid"],links),L)
        with self.assertRaisesRegex(ValueError,"blocked intake"):
            follow("seat",INBOUND,"intact",BODIES["adult"],links)
        links["intake"] = replace(links["intake"],width=.6)
        with self.assertRaisesRegex(ValueError,"blocked intake"):
            follow("seat",INBOUND,"intact",BODIES["kid"],links)

    def test_flood_separate_from_structure(self):
        self.assertFalse(flood("intact"))
        self.assertEqual(set(flood("ruin")),{A,L})
        self.assertNotIn(L,flood("rescue"))
        self.assertTrue(all(flood("ruin")[L].contains(p) for p in PODS.values()))
        self.assertFalse(flood("ruin")[L].contains((4,-113,-45)))


if __name__ == "__main__":
    unittest.main()
