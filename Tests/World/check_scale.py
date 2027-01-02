"""Run with python Tests/World/check_scale.py. Standard library only."""
import csv
import math
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / 'Unity/Assets/Flyboyz/Editor/Generation/ScaleFlight.csv'
with DATA.open(encoding='utf8', newline='') as stream:
    rows = list(csv.reader(stream))[1:]
boxes = {r[0]: tuple(map(float, r[3:9])) for r in rows if r[9] == '1'}


def blocked(start, end, extra=0, height=1.32):
    # Continuous segment against expanded AABBs. Enclose curved solids too.
    for key, box in boxes.items():
        lo, hi = 0., 1.
        for i, margin in enumerate((.39, height/2, .39)):
            half = box[i + 3] / 2 + margin + extra
            offset, delta = box[i] - start[i], end[i] - start[i]
            if not delta:
                if abs(offset) > half:
                    break
            else:
                a, b = (offset - half) / delta, (offset + half) / delta
                lo, hi = max(lo, min(a, b)), min(hi, max(a, b))
                if lo > hi:
                    break
        else:
            return key
    return None


class ScaleFlight(unittest.TestCase):
    def test_data(self):
        self.assertEqual(len(rows), len(set(r[0] for r in rows)))
        for r in rows:
            self.assertEqual(len(r), 10)
            self.assertIn(r[1], ('Cube', 'Sphere', 'Cylinder'))
            self.assertIn(r[2], 'slate coal chalk brass gold ice blue red leaf olive wood timber'.split())
            self.assertIn(r[9], ('0', '1'))
            self.assertTrue(all(math.isfinite(float(v)) for v in r[3:9]))
            self.assertGreater(min(map(float, r[6:9])), 0)
            if r[1] == 'Cylinder':
                self.assertEqual(float(r[6]), float(r[8]))

    def test_reference(self):
        for i in range(1, 6):
            foot, cap = (boxes[f'pod-0{i}-{k}'] for k in ('foot', 'cap'))
            self.assertEqual(foot[0], (i - 3) * 4.5)
            self.assertEqual(foot[3], 3)
            self.assertAlmostEqual(cap[1] + cap[4]/2, 5)
            self.assertAlmostEqual(cap[1] - foot[1] - .8, 3.4)
            self.assertEqual(boxes[f'adult-{i}-helmet'][1], 1.5)
            self.assertIsNone(blocked((foot[0], 2, 16), (foot[0], 2, 21)))
        self.assertEqual(boxes['water'], (0, -36, 176, 160, 16, 84))
        self.assertEqual(boxes['roof'][1]+1, 350)
        self.assertEqual(boxes['seat1'][1]+1, 74)
        self.assertEqual(boxes['pipe-side1'][0]-.25, 2)
        self.assertEqual(boxes['pipe-flat-1'][1]+.25, -16)
        self.assertAlmostEqual(boxes['cell-tip'][1]+.115, 7.77)

    def test_slot(self):
        self.assertAlmostEqual(2 * (boxes["slot-edge1"][0]-26)-boxes["slot-edge1"][3], 1.65)
        self.assertAlmostEqual(6-boxes["slot-top"][4]-boxes["slot-low"][4], 2.1)
        self.assertIsNone(blocked((26,2,24), (26,2,36)))
        self.assertIsNotNone(blocked((26.6,2,24), (26.6,2,36)))

    def test_lap(self):
        route = [(0,2,0),(0,2,13),(0,8,19),(0,8,24),(0,3,29),
                 (0,3,47),(0,3,60),(0,30,80),(0,86,135),(0,86,164),
                 (0,-14,184),(0,-14,305),(0,-22,322),(0,16,335)]
        for a,b in zip(route, route[1:]):
            for height in (1.32, 1.60):
                self.assertIsNone(blocked(a,b,.25,height), (a,b,blocked(a,b,.25,height)))
        for x in (-16,0,16):
            self.assertIsNone(blocked((x,2,26),(x,2,35)))
        self.assertTrue(blocked((0,-14,200),(3,-14,200)))
        self.assertEqual(blocked((0,-14,184),(0,-30,184)), 'water')


if __name__ == '__main__':
    unittest.main()
