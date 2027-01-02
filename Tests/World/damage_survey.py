"""Static damage fixtures for P3. No callbacks, timers, Unity or gameplay reader."""
from dataclasses import dataclass
from headquarters import A,H,L,HOLD,LINKS,ROOMS,BODIES,Box,room,platforms,swept_hit

CHECKPOINTS = {
    "BeforeSeal": ("Dry","intact"),
    "Protected": ("Surge","breach"),
    "Rescued": ("Rescue","rescue"),
    "Released": ("DoorOpen","released"),
    "Regrouped": ("DoorOpen","released"),
}
SQUAD = ("actor.kid",) + tuple(f"actor.veteran_{i:02}" for i in range(1,5))


@dataclass(frozen=True)
class Piece:
    owner: str
    start: Box
    end: Box
    connection: str
    effect: str

    @property
    def sweep(self):
        # Axis-aligned translation envelope. No rotational overshoot allowed.
        return Box(tuple(map(min,self.start.low,self.end.low)),
                   tuple(map(max,self.start.high,self.end.high)))


PIECES = {
    "roof": Piece(A,room(8,6,8,4,-53,-52),room(8,6,8,4,-126,-125),"","fall"),
    "intake": Piece(H,room(-78,18,4,6,-59,-53),room(-78,18,4,6,-67,-61),"intake","close"),
    "hoist": Piece(H,room(-41,8,6,10,-62,-53),room(-41,8,6,10,-71,-62),"arrival","close"),
    "watch": Piece(A,platforms()["watch"],room(-7,-5,6,2,-87,-81),"","lower"),
    "guard": Piece(H,room(-65,24.5,8,1,-66,-58),room(-74,24.5,8,1,-66,-58),"fan","open"),
}
# Danger volumes are not permanent collision. Trim is presentation only.
HAZARDS = {"curtain": room(8,6,6,3,-124,-52)}
TRIM = ("loose ribbon", "sparks", "dust")
BREACH = frozenset(("roof","intake"))
CROSSING = BREACH | {"watch","hoist"}
ALL = frozenset(PIECES)


@dataclass(frozen=True)
class SurveyState:
    phase: str
    requested: frozenset
    settled: frozenset

    @property
    def pending(self):
        return self.requested - self.settled

    @property
    def hold_flood(self):
        return bool(self.pending)

    @property
    def fan_open(self):
        return self.phase in ("ring","ruin") and {"guard","hoist"} <= self.settled

    def boxes(self):
        result = platforms()
        result.update({k:p.end if k in self.settled else p.start for k,p in PIECES.items()})
        return result


# Example stable and transient snapshots. Only stable rows are restorable.
STATES = {
    "intact": SurveyState("intact",frozenset(),frozenset()),
    "breach": SurveyState("breach",BREACH,BREACH),
    "rescue": SurveyState("rescue",BREACH,BREACH),
    "released": SurveyState("released",BREACH,BREACH),
    "waiting": SurveyState("released",CROSSING,BREACH),
    "crossed": SurveyState("released",CROSSING,CROSSING),
    "guard_wait": SurveyState("ring",ALL,CROSSING),
    "ring": SurveyState("ring",ALL,ALL),
    "ruin": SurveyState("ruin",ALL,ALL),
}


def marks(x,y,z):
    return dict(zip(SQUAD,((x,y,z),(x-2,y,z),(x+2,y,z),(x,y,z-2),(x,y,z+2))))


WAIT = {A: marks(-15,-71,5), H: marks(-56,-66,15)}
# P4 owns pod occupancy. These are dry post-rescue restore fixtures only.
# Exactly the lab wall socket from the staging link, facing +X. Hold order
# follows the four veteran IDs. No second set of pre-release positions.
KID_STAGE = (ROOMS[L].high[0], *LINKS["staging"].points[0][1:])
RESCUE_SOCKETS = dict(zip(SQUAD, ("staging","hold.1","hold.2","hold.3","hold.4")))
RESCUE_MARKS = dict(zip(SQUAD, (KID_STAGE,*HOLD)))
RESTORE = {"rescue":RESCUE_MARKS, "released":marks(43,-108,-44),
           "crossed":WAIT[A], "ring":WAIT[H], "ruin":WAIT[H]}


def occupied(piece, positions):
    if set(positions) != set(SQUAD):
        raise ValueError("incomplete squad")
    return {actor for actor,p in positions.items()
            if swept_hit(p,p,piece.sweep,BODIES["kid" if actor == SQUAD[0] else "adult"])}


def stable_record(key):
    state = STATES[key]
    if state.pending:
        raise ValueError("no transient save")
    return dict(phase=state.phase,settled=sorted(state.settled),anchors=RESTORE[key])


def fixture_restore(record):
    # Reconstruct the settled pose directly. No transition sequence.
    settled = frozenset(record["settled"])
    return SurveyState(record["phase"],settled,settled)
