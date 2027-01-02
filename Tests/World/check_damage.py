import json
import unittest
from itertools import pairwise, combinations
from pathlib import Path
from headquarters import A,H,BODIES,LINKS,HOOK,POOL,ROOMS,shell,swept_hit
from damage_survey import (PIECES,STATES,RESTORE,SQUAD,CHECKPOINTS,ALL,WAIT,SurveyState,
                           occupied,stable_record,fixture_restore,HAZARDS)


class DamageSurvey(unittest.TestCase):
    def test_stages_and_fan_interlock(self):
        self.assertEqual([s[0] for s in CHECKPOINTS.values()],["Dry","Surge","Rescue","DoorOpen","DoorOpen"])
        for _,phase in CHECKPOINTS.values():
            self.assertFalse(STATES[phase].fan_open)
        for phase in ("released","ring","ruin"):
            for missing in (set(),{"guard"},{"hoist"},{"guard","hoist"}):
                state = SurveyState(phase,ALL,ALL-missing)
                self.assertEqual(state.fan_open,phase != "released" and not missing)
        for k in ("waiting","guard_wait"):
            self.assertTrue(STATES[k].hold_flood)
            with self.assertRaises(ValueError):
                stable_record(k)

    def test_each_actor_can_block_each_sweep(self):
        for piece in PIECES.values():
            wait = WAIT[piece.owner]
            self.assertEqual(occupied(piece,wait),set())
            for actor in SQUAD:
                centre = tuple((a+b)/2 for a,b in zip(piece.sweep.low,piece.sweep.high))
                self.assertEqual(occupied(piece,{**wait,actor:centre}),{actor})
                # Body grazes the edge with the root outside.
                near = (piece.sweep.high[0]+.35,*centre[1:])
                self.assertEqual(occupied(piece,{**wait,actor:near}),{actor})
            with self.assertRaises(ValueError):
                occupied(piece,{})

    def test_pending_sweep_does_not_change_the_safe_pose(self):
        for before,blocked,after in (("released","waiting","crossed"),("crossed","guard_wait","ring")):
            pending = STATES[blocked]
            self.assertEqual(pending.boxes(),STATES[before].boxes())
            self.assertTrue(pending.hold_flood)
            for key in pending.pending:
                piece = PIECES[key]
                anchors = WAIT[piece.owner]
                self.assertEqual(pending.boxes()[key],piece.start)
                self.assertEqual(STATES[after].boxes()[key],piece.end)
                self.assertFalse(occupied(piece,anchors))
                for actor in SQUAD:
                    blocked_at = {**anchors,actor:piece.end.low}
                    self.assertIn(actor,occupied(piece,blocked_at))
                    self.assertFalse(occupied(piece,anchors))
            self.assertFalse(STATES[after].hold_flood)

    def test_dry_restore_without_replay(self):
        ids = json.loads((Path(__file__).resolve().parents[2]/"docs/Names.json").read_text())
        self.assertTrue(set(SQUAD) <= set(ids["actor"]))
        for key in RESTORE:
            record = json.loads(json.dumps(stable_record(key)))
            state = fixture_restore(record)
            self.assertEqual(state,STATES[key])
            self.assertFalse(state.hold_flood)
            positions = record["anchors"]
            self.assertEqual(set(positions),set(SQUAD))
            for a,b in combinations(positions.values(),2):
                self.assertTrue(any(abs(x-y)>=m for x,y,m in zip(a,b,(1.08,1.64,1.08))))
            for p in positions.values():
                self.assertGreater(p[1]-.762,POOL[state.phase])
                if key in ("rescue","released"):
                    link = LINKS["staging" if key=="rescue" else "service"]
                    self.assertTrue(any(c.contains(p,BODIES["adult"]) for c in link.cells()))
                else:
                    self.assertTrue(ROOMS[A if key=="crossed" else H].contains(p,BODIES["adult"]))
                for box in [*state.boxes().values(),*HAZARDS.values()]:
                    self.assertFalse(swept_hit(p,p,box,BODIES["adult"]))

    def test_escape_and_no_return(self):
        for kind,body in BODIES.items():
            for name in ("intake","hoist"):
                piece = PIECES[name]
                legs = list(pairwise(LINKS[piece.connection].points))
                self.assertTrue(any(swept_hit(a,b,piece.end,body) for a,b in legs))
                self.assertFalse(any(swept_hit(a,b,piece.start,body) for a,b in legs))
            for key in ("ring","ruin"):
                state = STATES[key]
                boxes = [*state.boxes().values(),*shell(A,key),*shell(H,key)]
                for route in (HOOK+LINKS["practice"].points, LINKS["bunks"].points+LINKS["fan"].points):
                    for a,b in pairwise(route):
                        self.assertFalse(any(swept_hit(a,b,c,body) for c in boxes),(kind,a,b))
            for key in ("waiting","guard_wait"):
                state = STATES[key]
                for room_id,approach in ((A,LINKS["watch"].points[0]),(H,LINKS["bunks"].points[-1])):
                    for p in WAIT[room_id].values():
                        self.assertFalse(any(swept_hit(approach,p,b,body) for b in state.boxes().values()))


if __name__ == "__main__":
    unittest.main()
