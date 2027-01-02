"""Baked sight lines and 1080p composition. Rendering is still checked in PlayMode."""
import json
import math
from pathlib import Path
import unittest

root = Path(__file__).resolve().parents[2] / 'Unity/Assets/Flyboyz/Editor/Generation'


def solids(layout):
    for room in json.loads((root / (layout + '.json')).read_text())['rooms']:
        for part in room['parts']:
            if part['solid']:
                yield part


def clear(test, parts, point, padding):
    for p in parts:
        test.assertTrue(any(abs(a-b) > s/2+r for a,b,s,r in
                            zip(point,p['centre'],p['size'],padding)), (point,p['key']))


class OpeningShots(unittest.TestCase):
    def test_actor_views(self):
        for layout, eye, actors in [
            ('JoinedOpeningRooms', (55.45,-95.71,10.45), [(54,-96.22,12.9)]),
            ('RescueRooms', (14.95,-116.38,-55.35), [(12.5,-117,-60),(11.35,-117,-57.72)])]:
            parts = list(solids(layout))
            for actor in actors:
                for step in range(101):
                    point = [a+(b-a)*step/100 for a,b in zip(eye,actor)]
                    clear(self,parts,point,(.05,.05,.05))

    def test_fan_return(self):
        for layout in ['JoinedSettledRooms','SettledRooms']:
            parts = list(solids(layout))
            for x,z in [(0,19),(-1.6,17),(1.6,17),(-1.6,15),(1.6,15)]:
                clear(self,parts,(-65+x,-62,z),(.55,.95,.55))

    def test_panels(self):
        width,height = 1920,1080
        font = min(28,max(14,height//45))
        top = (16,16,min(width-32,950),5*font)
        bottom = (16,height-6*font-16,top[2],6*font)
        self.assertEqual(top,(16,16,950,120))
        self.assertEqual(bottom,(16,920,950,144))
        self.assertGreater(bottom[1] - (top[1]+top[3]), height/2)
        self.assertLessEqual(10+4*math.ceil(font*1.25),bottom[3])


if __name__ == '__main__':
    unittest.main()
