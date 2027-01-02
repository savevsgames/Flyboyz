"""The displayed route must clear each set of survey solids, including the closed crack."""
import re
import unittest
from itertools import pairwise
from check_panels import read
from check_room_bake import solids
from headquarters import BODIES, swept_hit
from bake_rooms import BAKE


class Guide(unittest.TestCase):
    def test_both_layouts(self):
        source = (BAKE.parents[2] / 'Runtime' / 'OpeningGuide.cs').read_text()
        groups = {}
        for name, path in re.findall(r'(\w+) => new\[\] \{([^}]+)\}', source):
            groups[name] = [tuple(float(x.strip('f')) for x in v.split(','))
                            for v in re.findall(r'new Vector3\(([^)]+)\)', path)]
        self.assertEqual(len(groups), 10)
        park = read('Park')['rooms']
        for prefix in ('', 'Joined'):
            for rooms, points, body in (
                (read(prefix+'OpeningRooms')['rooms'] + park,
                 sum((groups[k] for k in ('Arrival','Scan','Briefing','Training','Ceremony','Seal')), []), 'adult'),
                (read('RescueRooms')['rooms'], [(25,-108,-46)] + groups['Release'], 'kid'),
                (read('VeteranRooms')['rooms'] + [r for r in read(prefix+'SettledRooms')['rooms'] if r['key'] not in ('room.shiter.serum_lab','room.shiter.hangar')] + park[:1],
                 [(37,-108,-44)] + groups['Reunion'] + groups['_'], 'kid')):
                boxes = list(solids(rooms))
                for a, b in pairwise(points):
                    self.assertFalse(any(swept_hit(a,b,box,BODIES[body]) for box in boxes), (prefix,a,b))


if __name__ == '__main__':
    unittest.main()
