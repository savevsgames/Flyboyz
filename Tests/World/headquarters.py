"""P3 authoring fixture. Python only. Never drives mission state or Unity."""
from dataclasses import dataclass
from itertools import pairwise

A, H, B, T, E, C, L = ("room.shiter." + k for k in
    ("atrium", "hangar", "barracks", "training", "engineering", "i8_command", "serum_lab"))
PODS = {f"anchor.shiter.pod_{i+1:02}": (-5.5+4.5*i, -117, -60) for i in range(5)}
BODIES = { # radius, below root, above root. Includes skin.
    "kid": (.39, .504, .676),
    "adult": (.54, .700, .940),
    "adult_160": (.54, .700, .900),
}
PHASES = ("intact", "rescue", "released", "ring", "ruin")
POOL = dict(zip(PHASES, (None, -123, -121, -119, -116)))


@dataclass(frozen=True)
class Box:
    low: tuple
    high: tuple

    def contains(self, point, body=(0,0,0)):
        r, below, above = body
        return all(a+l <= x <= b-h for a,b,x,l,h in
                   zip(self.low,self.high,point,(r,below,r),(r,above,r)))

    def intersects(self, other):
        return all(a < d and c < b for a,b,c,d in
                   zip(self.low,self.high,other.low,other.high))


def room(x,z,width,depth,floor,roof):
    return Box((x-width/2,floor,z-depth/2),(x+width/2,roof,z+depth/2))


ROOMS = {
    A: room(0,0,52,40,-126,-52), H: room(-59,9,42,32,-77,-53),
    B: room(-47,49,34,24,-85,-69), T: room(6,53,52,32,-89,-67),
    E: room(56,-20,38,34,-106,-86), C: room(52,20,32,26,-98,-79),
    L: room(4,-53,42,28,-120,-101),
}
TANK = room(0,0,160,84,-44,-6)
# Local staging labels, not new actor IDs or persistent gameplay records.
HOLD = ((27,-108,-48),(29,-108,-48),(27,-108,-46),(29,-108,-46))
CROSSING = Box((32.7,-109.05,-44.825),(33.3,-106.95,-43.175))
FORK = (37,-108,-44)
REUNION = (43,-108,-44)
HOOK = ((-17,-68,11),(-9,-78,4),(0,-89,-5),(11,-80,-8),(17,-76,4))


@dataclass(frozen=True)
class Passage:
    source: str
    destination: str
    points: tuple
    width: float = 8
    height: float = 8
    phases: tuple = PHASES

    def cells(self):
        """Axis-aligned clear volumes. Overlap by a half-bore at elbows."""
        if min(self.width,self.height) <= 0:
            raise ValueError("nonpositive aperture")
        half = (self.width/2,self.height/2,self.width/2)
        for a,b in pairwise(self.points):
            if sum(x != y for x,y in zip(a,b)) != 1:
                raise ValueError("expected a single axis per leg")
            yield Box(tuple(min(x,y)-s for x,y,s in zip(a,b,half)),
                      tuple(max(x,y)+s for x,y,s in zip(a,b,half)))

    def terminals(self):
        for a,b in ((self.points[0],self.points[1]), (self.points[-1],self.points[-2])):
            direction = tuple((y>x)-(y<x) for x,y in zip(a,b))
            yield a, direction, tuple(x+3*d for x,d in zip(a,direction))


# Endpoint coordinates lie inside their room, past the wall. Local junctions are
# staging cells between chambers. No final art or construction thickness implied.
LINKS = {
    "intake": Passage("seat", H, ((58,-14,0),(5,-14,0),(-88,-14,0),
        (-88,-14,18),(-88,-64,18),(-72,-64,18)),4,4,("intact",)),
    "arrival": Passage(H,A,((-44,-66,8),(-32,-66,8),(-32,-66,3),(-20,-66,3)),phases=("intact",)),
    "quarters": Passage(A,B,((-17,-76,14),(-17,-76,29),(-45,-76,29),(-45,-76,43))),
    "practice": Passage(A,T,((12,-76,14),(12,-76,28),(20,-76,28),(20,-76,43))),
    "battery": Passage(A,E,((20,-94,-8),(31,-94,-8),(31,-94,-16),(44,-94,-16))),
    "watch": Passage(A,C,((20,-88,10),(31,-88,10),(31,-88,17),(42,-88,17))),
    "lab": Passage(A,L,((-6,-109,-14),(-6,-109,-29),(4,-109,-29),(4,-109,-45)),
                   phases=("intact","ruin")),
    "staging": Passage(L,"hold",((19,-108,-46),(29,-108,-46),(29,-108,-44)),8,10,PHASES[1:]),
    "slot": Passage("hold","fork",((29,-108,-44),FORK),1.65,2.1,PHASES[1:]),
    "leaf": Passage("hold","fork",((29,-108,-44),FORK),8,8,PHASES[2:]),
    "service": Passage("fork",E,(FORK,REUNION,(48,-108,-44),(48,-100,-44),(48,-100,-30)),
                       phases=PHASES[1:]),
    "screen": Passage(T,B,((-14,-77,51),(-25,-77,51),(-25,-77,49),(-36,-77,49)),phases=PHASES[3:]),
    "bunks": Passage(B,H,((-55,-75,43),(-55,-75,32),(-55,-68,32),(-55,-68,19)),phases=PHASES[3:]),
    "fan": Passage(H,"root",((-65,-62,12),(-65,-62,52),(-94,-62,52),
                            (-94,-38,52)),phases=PHASES[3:]),
    "grass": Passage("root","daylight",((-94,-38,52),(-105,-38,52),(-105,-43,52),
        (-105,-43,67),(-124,-43,67),(-124,-19,67),(-137,-19,67),(-137,4,67)),phases=PHASES[3:]),
    "reserve": Passage("root","daylight",((-94,-38,52),(-94,-38,81),(-94,-26,81),
        (-114,-26,81),(-114,-14,81),(-128,-14,81),(-128,4,81)),phases=PHASES[3:]),
}

# Intact arrival, then a different way through the same seven rooms.
INBOUND = ("intake","arrival","quarters","quarters","battery","battery","watch","watch",
           "practice","practice","watch","watch","lab")
OUTBOUND = ("service","battery","watch","watch","practice","screen","bunks","fan")


def flood(phase):
    level = POOL[phase]
    if level is None:
        return {}
    return {key:Box(r.low,(r.high[0],level,r.high[2]))
            for key,r in ROOMS.items() if r.low[1] < level}


def follow(start, keys, phase, body, links=LINKS):
    """Test each leg's swept box. Mission eligibility and steering stay external."""
    node = start
    for key in keys:
        link = links[key]
        if phase not in link.phases or node not in (link.source,link.destination):
            raise ValueError("closed or disconnected " + key)
        if key == "slot":
            # The aperture is a thin leaf. Clear the swept section in YZ only.
            # The actor can extend past its two X faces during the crossing.
            r,below,above = body
            for p in link.points:
                if not (CROSSING.low[1]+below <= p[1] <= CROSSING.high[1]-above and
                        CROSSING.low[2]+r <= p[2] <= CROSSING.high[2]-r):
                    raise ValueError("blocked slot")
        for (a,b),cell in zip(pairwise(link.points),link.cells()):
            if not cell.contains(a,body) or not cell.contains(b,body):
                raise ValueError("blocked " + key)
            if POOL[phase] is not None and min(a[1],b[1])-body[1] <= POOL[phase]:
                raise ValueError("submerged " + key)
        node = link.destination if node == link.source else link.source
    return node
