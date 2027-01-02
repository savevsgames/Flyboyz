"""Solid geometry regression for the first two rooms of the full-base survey."""
import unittest
from itertools import pairwise
from headquarters import A,H,ROOMS,LINKS,HOOK,BODIES,platforms,shell,swept_hit,room


class Shells(unittest.TestCase):
    def test_both_envelopes_through_openings(self):
        for phase in ("intact","rescue","released","ring","ruin"):
            for key in (A,H):
                walls = list(shell(key,phase))
                for name,link in LINKS.items():
                    if key not in (link.source,link.destination):
                        continue
                    for body in BODIES.values():
                        hits = any(swept_hit(a,b,tile,body) for a,b in pairwise(link.points)
                                   for tile in walls)
                        self.assertEqual(hits,phase not in link.phases,(key,name,phase,body))

    def test_inbound_and_hook(self):
        obstacles = platforms()
        for k in (A,H):
            obstacles.update({(k,i):v for i,v in enumerate(shell(k,"intact"))})
        route = (LINKS["intake"].points[-1],(-54,-66,10),*LINKS["arrival"].points,
                 *HOOK,LINKS["practice"].points[0])
        for profile,body in BODIES.items():
            for a,b in pairwise(route):
                for name,box in obstacles.items():
                    self.assertFalse(swept_hit(a,b,box,body),(profile,a,b,name))
            self.assertTrue(swept_hit((-9,-81,-5),(5,-81,-5),obstacles["watch"],body))

    def test_room_resize_moves_walls(self):
        for width in (50,52,54):
            bounds = dict(ROOMS)
            bounds[A] = room(0,0,width,40,-126,-52)
            walls = list(shell(A,"intact",bounds))
            self.assertEqual(max(w.high[0] for w in walls),width/2+.5)
            for link in LINKS.values():
                if A in (link.source,link.destination) and "intact" in link.phases:
                    for a,b in pairwise(link.points):
                        self.assertFalse(any(swept_hit(a,b,w,BODIES["adult"]) for w in walls))


if __name__ == "__main__":
    unittest.main()
