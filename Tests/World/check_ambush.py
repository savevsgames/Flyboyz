"""Check the seven dry gallery spawn candidates against the replacement rooms."""
from pathlib import Path
import itertools
import json
import math
import re
import unittest

root = Path(__file__).resolve().parents[2] / 'Unity/Assets/Flyboyz'


class Ambush(unittest.TestCase):
    def test_entrance(self):
        code = (root / 'Runtime/OpeningDirector.cs').read_text().split('private void EntranceFight()')[1]
        source = code.split('fight.BeginEntrance(room,')[1].split('});')[0]
        slots = [tuple(map(float, xyz.split(','))) for xyz in re.findall(r'new Vector3\((.*?)\)', source)]
        self.assertEqual(len(slots), 7)
        for a, b in itertools.combinations(slots, 2):
            self.assertGreaterEqual(math.dist(a, b), 2.5)
        self.assertEqual(slots, [tuple(p) for p in json.loads((root / 'Editor/Generation/VeteranExit.json').read_text())['entrance']['flies']])
        for name in ['VeteranRooms']:
            rooms = json.loads((root / f'Editor/Generation/{name}.json').read_text())['rooms']
            self.assertTrue(any(r['key'] == 'room.shiter.hangar' for r in rooms))
            for room in rooms:
                for p in room['parts']:
                    if not p['solid']:
                        continue
                    for slot in slots:
                        self.assertTrue(any(abs(a-b) > size/2 + radius for a,b,size,radius in
                            zip(slot, p['centre'], p['size'], (.55, .94, .55))), (name, slot, p['key']))


if __name__ == '__main__':
    unittest.main()
