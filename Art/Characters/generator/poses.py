"""Original poses and clips, written as directions so one set fits every preset.

Limb directions are (out, forward, up): arms relative to the chest, legs to the
hips, wings to the chest. Limbs listed in `world` aim in the heading frame instead,
so a strike lands dead ahead whatever the torso does. `flat` turns the soles to a
surface whatever the shins do: 0 is the floor, -90 a wall ahead. `_L`/`_R` keys override the symmetric one. Turns are
(pitch forward, yaw left, bank right) in degrees. Root never moves: gameplay
owns translation, heading and the real flight path.

`grip` is the direction, in the heading frame, of what his right hand holds. `barrel` also settles which way it
faces. `second` puts his left fist on it, that many units up from the right one.
"""
import math

from mathutils import Matrix, Quaternion, Vector

V = Vector
FPS = 60
WINGBEAT = 12            # visible flaps per second. Divides FPS, so loops close.
LIMBS = {"arm": ("ArmUpper", "ArmLower"), "mid": ("MidArmUpper", "MidArmLower"), "leg": ("LegUpper", "LegLower")}

BASE = dict(hips=(0, 0, 0), chest=(0, 0, 0), head=(0, 0, 0), abdomen=(0, 0, 0), lid=0, foot=35, flat=None,
            arm=((.62, .20, -.76), (.05, .92, .10)), mid=((.75, .45, -.45), (-.35, .9, .1)),
            leg=((.28, .50, -.82), (.08, -.62, -.78)), stroke=(0, 48), plane=35, sweep=0, world=(), scarf=(0, .50, -.60))


def pose(base=BASE, **kw):
    """A variation on base. Setting both sides at once replaces any one-sided setting it inherits."""
    both = [k for k in kw if k in LIMBS]
    return {**{k: v for k, v in base.items() if k[:-2] not in both}, **kw}


P = {}
P["hover"] = pose(hips=(6, 0, 0), head=(-4, 0, 0))
P["stand"] = pose(flat=0, arm=((.45, .05, -.9), (.15, .45, -.85)), leg=((.16, .05, -.98), (.05, -.05, -1)), foot=0,
                  stroke=None, scarf=(0, .25, -.97))
P["guard"] = pose(hips=(16, -24, 0), chest=(4, -8, 0), head=(-12, 26, 0), lid=16, plane=46, stroke=(12, 42),
                  arm_L=((.45, .80, -.40), (-.25, .62, .74)), arm_R=((.60, .05, -.78), (-.20, .72, .66)),
                  leg_L=((.15, .92, -.36), (.05, -.45, -.9)), leg_R=((.35, -.10, -.93), (.05, -.85, -.5)))
P["forward"] = pose(hips=(54, 0, 0), chest=(4, 0, 0), head=(-36, 0, 0), abdomen=(-16, 0, 0), foot=70,
                    arm=((.50, -.25, -.83), (.10, .25, -.96)), mid=((.55, .0, -.83), (-.1, .35, -.93)),
                    leg=((.16, .10, -.98), (.05, -.35, -.93)), stroke=(12, 40), plane=76, sweep=0, scarf=(0, 1, .10))
P["boost"] = pose(P["forward"], hips=(74, 0, 0), head=(-44, 0, 0), lid=14,
                  world=("arm_L",),
                  arm_L=((.34, .90, -.28), (-.10, .99, .05)), arm_R=((.40, -.25, -.88), (.02, -.05, -1)),
                  leg_L=((.10, .45, -.89), (.04, -.75, -.66)), leg_R=((.10, -.06, -.99), (.02, -.08, -1)),
                  stroke=(14, 30), plane=82, sweep=12, scarf=(0, 1, .02))
P["brake"] = pose(hips=(-34, 0, 0), chest=(-4, 0, 0), head=(32, 0, 0), abdomen=(30, 0, 0), lid=4, foot=-15,
                  arm=((.86, .45, -.05), (.45, .70, .55)), mid=((.85, .5, .0), (.3, .85, .4)),
                  leg=((.34, .92, -.20), (.12, .55, -.82)), stroke=(4, 52), plane=15, sweep=-8, scarf=(0, -.55, .25))
P["climb"] = pose(hips=(-4, 0, 0), chest=(-8, 0, 0), head=(-26, 0, 0), foot=75,
                  arm=((.42, -.12, -.90), (.08, .05, -1)), leg=((.10, .14, -.98), (.03, -.18, -.98)),
                  stroke=(8, 46), plane=45, scarf=(0, .25, -1))
P["dive"] = pose(P["forward"], hips=(122, 0, 0), head=(-34, 0, 0), arm=((.34, -.30, -.89), (.02, -.15, -.98)),
                 stroke=(30, 20), plane=82, sweep=15, scarf=(0, .45, 1))
P["bank_L"] = pose(P["forward"], hips=(46, 10, -42), head=(-32, 12, 14), arm_L=((.80, .05, -.55), (.35, .45, -.8)))
P["bank_R"] = pose(P["forward"], hips=(46, -10, 42), head=(-32, -12, -14), arm_R=((.80, .05, -.55), (.35, .45, -.8)))
P["land"] = pose(flat=0, hips=(34, 0, 0), chest=(8, 0, 0), head=(-26, 0, 0), lid=12, foot=5,
                 arm_L=((.35, .62, -.75), (.10, .30, -.95)), arm_R=((.75, -.62, .15), (.55, -.60, .58)),
                 leg_L=((.38, .96, .12), (.05, .30, -.95)), leg_R=((.55, .62, -.55), (.15, -.95, -.30)),
                 stroke=(26, 24), plane=60, scarf=(0, .4, .5))
P["punch_wind"] = pose(P["guard"], hips=(20, -46, 0), chest=(0, -14, 0), head=(-10, 58, 0), lid=20,
                       arm_R=((.72, -.60, -.35), (.10, .85, .35)))
P["punch_hit"] = pose(P["guard"], hips=(44, 24, 0), chest=(8, 22, 0), head=(-34, -34, 0), lid=22,
                      world=("arm_R",),
                      arm_R=((.10, .99, .0), (-.06, 1, .04)), arm_L=((.62, -.35, -.70), (.10, .75, .55)),
                      leg_L=((.15, .55, -.82), (.05, -.60, -.8)), leg_R=((.20, -.45, -.87), (.05, -.50, -.86)),
                      stroke=(8, 36), plane=70, sweep=10, scarf=(0, 1, -.05))
P["upkick_wind"] = pose(P["guard"], hips=(26, 0, 0), head=(-46, 0, 0), leg_R=((.20, .55, -.80), (.05, -.90, -.42)),
                        leg_L=((.20, .70, -.68), (.05, -.70, -.70)), scarf=(0, .5, .6))
P["upkick_hit"] = pose(P["guard"], hips=(-52, 0, -8), chest=(-6, 0, 0), head=(20, 0, 0), abdomen=(26, 0, 0), lid=18, foot=70,
                       world=("leg_R",),
                       leg_R=((.02, .55, .84), (.00, .42, .91)), leg_L=((.22, .25, -.94), (.05, -.80, -.6)),
                       arm=((.85, -.30, -.42), (.50, .35, -.78)), stroke=(14, 42), scarf=(0, .15, -1))
P["sidekick_hit"] = pose(P["guard"], hips=(4, 84, -52), chest=(0, -14, 14), head=(0, -62, 30), lid=18, foot=20,
                         world=("leg_R",),
                         leg_R=((.06, .99, .0), (.0, 1, .06)), leg_L=((.10, .66, -.74), (-.15, -.66, -.73)),
                         arm_R=((.70, .20, -.66), (.55, .50, .6)), arm_L=((.35, .55, -.75), (-.35, .70, .62)),
                         scarf=(.2, .8, -.35))
P["counter_block"] = pose(P["guard"], hips=(-4, 0, 0), chest=(0, 0, 0), head=(4, 0, 0), lid=24,
                          arm=((.25, .86, .10), (-.62, .30, .73)), mid=((.45, .85, -.2), (-.75, .55, .3)), stroke=(0, 30))
P["counter_hit"] = pose(P["guard"], hips=(36, 0, 0), chest=(4, 0, 0), head=(-28, 0, 0), lid=20,
                        world=("arm_L", "arm_R"),
                        arm=((.16, .95, -.28), (-.14, .97, -.20)), mid=((.30, .92, .1), (.0, .96, .28)),
                        leg=((.22, -.30, -.92), (.05, -.50, -.86)), stroke=(8, 50), plane=65, sweep=10, scarf=(0, 1, .1))
TUCK = pose(hips=(20, 0, 0), chest=(22, 0, 0), head=(18, 0, 0), abdomen=(-35, 0, 0), lid=10,
            arm=((.45, .85, -.28), (-.55, .60, -.55)), leg=((.22, .97, .05), (.02, -.35, -.93)),
            stroke=(10, 20), sweep=40, scarf=(0, .8, .2))
for _a in (0, 90, 180, 270, 360):
    P[f"evade_{_a}"] = pose(TUCK, hips=(20, 0, _a))
P["hurt"] = pose(hips=(-46, 22, 24), chest=(-10, 0, 0), head=(-8, -12, 10), lid=46, foot=50,
                 arm_L=((.85, .30, .42), (.60, .55, .58)), arm_R=((.90, .25, -.15), (.45, .80, -.30)),
                 leg_L=((.35, .90, -.05), (.1, .40, -.90)), leg_R=((.40, .55, -.72), (.1, -.35, -.93)),
                 stroke=(25, 25), sweep=-10, scarf=(0, -.5, .35))



# ---- Freeflow: strikes that carry him to the next target --------------------
def flipped(ps):
    """The same pose for the other side of the body."""
    swap = {"_L": "_R", "_R": "_L"}
    name = lambda k: k[:-2] + swap[k[-2:]] if k[-2:] in swap else k
    out = {name(k): v for k, v in ps.items()}
    for k in ("hips", "chest", "head"):
        out[k] = (ps[k][0], -ps[k][1], -ps[k][2])
    out["world"] = tuple(name(k) for k in ps["world"])
    out["scarf"] = (-ps["scarf"][0], *ps["scarf"][1:])
    return out


def spun(name, base, turns, axis):
    """Keys of one pose at several angles, for spins (axis 1) and flips (axis 0)."""
    for a in turns:
        h = list(base["hips"])
        h[axis] = a
        P[f"{name}_{a}"] = pose(base, hips=tuple(h))


SWEPT = dict(stroke=(20, 26), plane=80, sweep=14, scarf=(0, 1, .05), lid=18)
P["coil"] = pose(P["guard"], hips=(34, -34, 0), chest=(8, -10, 0), head=(-28, 36, 0), lid=20,
                 leg=((.30, .88, -.36), (.05, -.72, -.69)), stroke=(34, 20), scarf=(0, .3, .6))
P["dash"] = pose(P["guard"], hips=(76, -22, 0), head=(-46, 18, 0), world=("arm_L",), arm_L=((.30, .94, .0), (-.1, .98, .1)),
                 arm_R=((.72, -.62, -.30), (.05, .55, -.83)), leg_L=((.10, .30, -.95), (.04, -.55, -.83)), leg_R=((.12, -.12, -.98), (.03, -.2, -.98)), **SWEPT)
P["dashpunch_hit"] = pose(P["dash"], hips=(66, 30, 0), chest=(4, 24, 0), head=(-44, -40, 0), world=("arm_R",),
                          arm_R=((.06, 1, .0), (-.04, 1, .02)), arm_L=((.66, -.50, -.56), (.30, .30, -.90)),
                          leg_L=((.14, .92, -.37), (.04, -.75, -.66)), leg_R=((.12, -.16, -.98), (.03, -.12, -.99)))
P["flykick_tuck"] = pose(P["sidekick_hit"], hips=(4, 76, -44), world=(), leg_R=((.62, .70, -.35), (-.10, -.35, -.93)), **SWEPT)
P["flykick_hit"] = pose(P["sidekick_hit"], hips=(0, 84, -66), head=(0, -60, 36), leg_L=((.10, .86, -.50), (-.05, -.80, -.60)), **SWEPT)
WHIRL = pose(P["guard"], hips=(6, 0, -20), head=(-6, 20, 0), leg_R=((.84, .34, -.42), (.55, -.45, -.70)), leg_L=((.15, .55, -.82), (.05, -.7, -.7)),
             arm=((.80, .30, -.52), (-.30, .85, .43)), scarf=(-.8, .5, 0), stroke=(18, 24))
spun("whirl", WHIRL, (80, 180, 280), 1)
P["spinkick_hit"] = pose(P["guard"], hips=(6, 52, -58), chest=(0, -20, 10), head=(0, -24, 40), lid=18, foot=70, world=("leg_R",),
                         leg_R=((.06, .99, .05), (.02, 1, .0)), leg_L=((.10, .35, -.93), (.0, -.55, -.83)),
                         arm_R=((.75, -.45, -.48), (.60, -.20, -.77)), arm_L=((.55, .62, -.55), (-.55, .55, .62)), scarf=(-.7, .6, -.1))
FLIP = pose(TUCK, chest=(14, 0, 0), stroke=(26, 16), sweep=14)
spun("flip", FLIP, (110, 225, 320), 0)
P["stomp_hit"] = pose(P["guard"], hips=(-16, 0, 0), chest=(10, 0, 0), head=(26, 0, 0), lid=22, foot=10, world=("leg_R",),
                      leg_R=((-.02, .42, -.91), (.0, .42, -.91)), leg_L=((.30, .95, -.05), (.05, .0, -1)),
                      arm=((.80, -.15, .58), (.30, .25, .92)), stroke=(38, 18), plane=40, scarf=(0, .25, .97))
P["uppercut_wind"] = pose(P["guard"], hips=(40, -66, 0), chest=(8, -10, 0), head=(-44, 60, 0), lid=20, leg=((.34, .90, -.25), (.05, -.70, -.70)),
                          arm_R=((.50, .05, -.87), (-.05, .55, -.83)), stroke=(36, 18), scarf=(0, .3, .6))
SCREW = pose(P["climb"], hips=(-4, 0, 0), arm_R=((.35, .50, .79), (-.20, .10, .97)), arm_L=((.45, .60, -.66), (-.60, .60, .5)), head=(-16, 0, 0), scarf=(.3, .2, -.93))
spun("screw", SCREW, (50, 165, 275), 1)
P["uppercut_hit"] = pose(SCREW, hips=(-10, 26, 0), chest=(-6, 10, -6), head=(-20, -28, 0), lid=18, world=("arm_R",),
                         arm_R=((-.10, .34, .94), (-.14, .24, .96)), leg_L=((.20, .80, -.56), (.04, -.55, -.83)), leg_R=((.08, -.10, -.99), (.03, -.12, -.99)))
P["flipkick_hit"] = pose(P["guard"], hips=(-84, 0, 0), chest=(-10, 0, 0), head=(-4, 0, 0), lid=18, foot=75, world=("leg_L", "leg_R"),
                         leg_R=((.02, .36, .93), (.0, .30, .95)), leg_L=((.10, .66, .74), (.04, .30, .95)),
                         arm=((.90, -.20, .35), (.60, -.1, .8)), stroke=(8, 30), scarf=(0, .1, -1))
spun("backflip", pose(FLIP, scarf=(0, .1, -1)), (-165, -260), 0)
P["backkick_hit"] = pose(P["guard"], hips=(64, 24, 0), chest=(6, 10, 0), head=(-8, 62, 20), lid=18, foot=-10, world=("leg_R",),
                         leg_R=((-.10, -.99, .06), (-.08, -1, .06)), leg_L=((.20, .90, -.36), (.05, -.45, -.9)),
                         arm=((.62, .62, -.48), (-.25, .75, .6)), stroke=(30, 22), plane=70, scarf=(0, -1, .1))
P["backkick_tuck"] = pose(P["backkick_hit"], world=(), hips=(40, 12, 0), leg_R=((.20, .93, -.30), (.02, -.50, -.86)))
P["left_tuck"] = pose(P["guard"], hips=(4, 0, 30), chest=(0, 0, -8), head=(0, 44, -18), leg_L=((.70, .62, -.35), (-.20, .0, -.98)),
                      arm=((.55, .60, -.58), (-.5, .6, .62)), scarf=(-1, .2, 0))
P["left_hit"] = pose(P["left_tuck"], hips=(0, 0, 62), head=(0, 50, -40), lid=18, foot=20, world=("leg_L",),
                     leg_L=((.99, .05, .0), (1, .02, .05)), leg_R=((.15, .78, -.60), (.0, -.70, -.70)))
P["right_tuck"], P["right_hit"] = flipped(P["left_tuck"]), flipped(P["left_hit"])
P["vault_plant"] = pose(P["dash"], hips=(84, 0, 0), head=(-40, 0, 0), world=("arm_L", "arm_R"), arm=((.22, .86, -.46), (.02, .90, -.43)),
                        leg=((.24, .30, -.92), (.05, -.45, -.89)))
spun("vault", pose(FLIP, leg=((.55, .80, -.20), (.30, .30, -.90)), scarf=(0, .9, .3)), (170, 275), 0)
P["hammer_wind"] = pose(P["guard"], hips=(-26, 0, 0), chest=(-10, 0, 0), head=(20, 0, 0), lid=22, world=("arm_L", "arm_R"),
                        arm=((.22, -.25, .94), (-.32, -.60, .73)), leg=((.30, .62, -.72), (.05, -.80, -.60)), stroke=(36, 20), scarf=(0, .5, .6))
P["hammer_hit"] = pose(P["hammer_wind"], hips=(70, 0, 0), chest=(14, 0, 0), head=(-36, 0, 0), arm=((-.02, .95, -.31), (-.30, .87, -.40)),
                       leg=((.22, -.35, -.91), (.05, -.60, -.80)), stroke=(20, 24), plane=70, scarf=(0, .5, .86))
P["punch_L_hit"] = flipped(P["punch_hit"])
P["knee_hit"] = pose(P["guard"], hips=(-14, 20, 0), chest=(8, 0, 0), head=(6, -18, 0), lid=20, world=("leg_R",),
                     leg_R=((-.05, .97, .22), (.0, -.25, -.97)), leg_L=((.15, -.15, -.98), (.05, -.45, -.89)), arm=((.45, .55, -.70), (-.15, .95, -.1)))

# ---- Block, parry and attacks slow enough to read ---------------------------
CURLED = ((.25, .95, -.15), (.05, -.30, -.95))
P["block"] = pose(P["guard"], hips=(2, 0, 0), chest=(8, 0, 0), head=(4, 0, 0), lid=26, world=("arm_L", "arm_R"),
                  arm_L=((.42, .86, .30), (-.72, .22, .66)), arm_R=((.42, .80, .18), (-.72, .38, .58)), leg=CURLED, stroke=(4, 34), scarf=(0, .3, -.9))
P["block_hit"] = pose(P["block"], hips=(-24, 0, 0), chest=(14, 0, 0), head=(16, 0, 0), lid=44, leg=((.30, .90, .28), (.08, .20, -.97)),
                      stroke=(20, 30), sweep=-10, scarf=(0, -.5, .35))
P["parry_in"] = pose(P["guard"], hips=(8, -30, 0), chest=(2, -12, 0), head=(-4, 40, 0), lid=20, world=("arm_L",),
                     arm_L=((-.05, .95, .20), (-.60, .35, .72)))
P["parry_out"] = pose(P["guard"], hips=(4, 30, 14), chest=(0, 14, 6), head=(-2, -40, -14), lid=18, world=("arm_L",),    # reads past his wings from behind
                      arm_L=((.96, .20, .20), (.72, -.05, .69)), arm_R=((.55, -.60, -.58), (.05, .85, .50)),
                      leg_L=((.66, .50, -.56), (.50, -.10, -.86)), stroke=(38, 8), sweep=22, scarf=(1, .3, -.3))
P["parried"] = pose(P["hurt"], hips=(-30, 30, 12), chest=(-14, 10, 0), head=(6, -26, 0), lid=40, world=("arm_L", "arm_R"),
                    arm_R=((.88, -.30, .36), (.70, -.35, .62)), arm_L=((.90, .05, -.42), (.75, .30, -.58)),
                    leg_L=((.48, .78, -.40), (.25, .10, -.96)), leg_R=((.52, .30, -.80), (.25, -.45, -.86)))
P["attack_punch_wind"] = pose(P["guard"], hips=(-6, -40, -24), chest=(-6, -14, -10), head=(4, 52, 26), lid=12, world=("arm_L", "arm_R"),    # shows on one side of whoever he faces
                              arm_R=((.97, -.16, .18), (.62, -.20, .76)), arm_L=((.28, .95, .05), (.02, 1, .08)),
                              leg_L=((.20, .95, -.24), (.05, .10, -1)), leg_R=((.62, -.20, -.76), (.35, -.50, -.79)), stroke=(30, 20), scarf=(0, .6, .1))
P["attack_kick_wind"] = pose(P["guard"], hips=(-24, 16, 0), chest=(4, 0, 0), head=(18, -16, 0), lid=12, world=("leg_R", "arm_L", "arm_R"),
                             leg_R=((.10, .80, .60), (.05, -.10, -.99)), leg_L=((.20, -.10, -.97), (.05, -.55, -.83)),
                             arm=((.90, -.10, .42), (.55, .20, .81)), stroke=(30, 20), scarf=(0, .5, -.4))
P["attack_kick_hit"] = pose(P["attack_kick_wind"], hips=(-34, 10, 0), head=(26, -10, 0), foot=5, leg_R=((.02, 1, .04), (.0, 1, .04)),
                            arm=((.80, -.50, -.30), (.50, .20, -.84)), stroke=(6, 44), scarf=(0, .9, -.1))

# ---- Level strikes at the head and the legs ---------------------------------
P["highpunch_hit"] = pose(P["guard"], hips=(14, 30, -10), chest=(-4, 24, 0), head=(-14, -46, 6), lid=20, world=("arm_R",),
                          arm_R=((.36, .72, .60), (-.42, .74, .52)), arm_L=((.55, -.10, -.83), (-.20, .80, .56)),
                          leg_L=((.18, .60, -.78), (.05, -.50, -.86)), leg_R=((.25, -.50, -.83), (.05, -.40, -.91)), stroke=(8, 40), scarf=(-.5, .8, -.1))
P["lowpunch_hit"] = pose(P["guard"], hips=(50, 18, 0), chest=(14, 18, 0), head=(-44, -28, 0), lid=22, world=("arm_R",),
                         arm_R=((.10, .78, -.62), (-.06, .84, -.54)), arm_L=((.60, .30, -.74), (-.30, .70, .64)),
                         leg_L=((.20, .20, -.96), (.05, -.70, -.71)), leg_R=((.22, -.35, -.91), (.05, -.60, -.80)), stroke=(10, 34), scarf=(0, .9, .3))
P["lowkick_hit"] = pose(P["guard"], hips=(-8, 46, -22), chest=(6, -16, 8), head=(6, -30, 14), lid=18, foot=40, world=("leg_R",),
                        leg_R=((.10, .78, -.62), (-.02, .84, -.54)), leg_L=((.20, .55, -.81), (.0, -.70, -.71)),
                        arm_R=((.75, -.10, -.66), (.50, .45, .74)), arm_L=((.35, .70, -.62), (-.40, .60, .69)), scarf=(.2, .7, -.5))

# ---- Heavy attacks that break a guard, and hooks that go around it ----------
P["heavy_hold"] = pose(P["guard"], hips=(4, -30, 20), chest=(0, -14, 8), head=(-4, 42, -22), lid=24, world=("arm_L", "arm_R"),    # from behind, the fist is drawn back clear of him and his wings
                       arm_R=((.76, -.63, .13), (.70, -.58, .42)), arm_L=((.62, .76, -.20), (.05, .95, .30)),
                       leg_L=((.30, .94, -.14), (.05, -.50, -.86)), leg_R=((.50, -.10, -.86), (.15, -.70, -.68)), stroke=(44, 8), sweep=26, scarf=(-.3, .8, .2))
P["heavypunch_hit"] = pose(P["guard"], hips=(62, 34, 0), chest=(10, 26, 0), head=(-50, -48, 0), lid=24, world=("arm_R",),
                           arm_R=((.06, 1, .0), (-.04, 1, .03)), arm_L=((.75, -.62, -.20), (.30, -.50, -.81)),
                           leg_L=((.24, .15, -.96), (.10, -.55, -.83)), leg_R=((.30, -.55, -.78), (.15, -.45, -.88)), stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .05))
P["heavykick_wind"] = pose(P["guard"], hips=(-18, 0, 0), chest=(16, 0, 0), head=(4, 0, 0), lid=24, world=("leg_L", "leg_R"),
                           leg=((.20, .86, .46), (.05, .28, -.96)), arm=((.85, -.30, .42), (.50, -.20, .84)), stroke=(34, 14), scarf=(0, .4, .6))
P["heavykick_hit"] = pose(P["guard"], hips=(-62, 0, 0), chest=(6, 0, 0), head=(44, 0, 0), lid=20, foot=-8, world=("leg_L", "leg_R"),
                          leg=((.10, .99, .04), (-.02, 1, .03)), arm=((.80, -.45, -.38), (.50, -.50, -.70)), stroke=(8, 30), plane=30, sweep=16, scarf=(0, 1, -.1))
P["heavykick_hold"] = pose(P["guard"], hips=(26, -34, 0), chest=(-10, -10, 0), head=(-12, 42, 0), lid=24, world=("leg_R", "arm_L", "arm_R"),     # the leg is drawn back and out, clear of him from behind
                           leg_R=((.52, -.82, -.24), (.35, -.60, .72)), leg_L=((.16, .62, -.77), (.05, -.45, -.88)),
                           arm_L=((.55, .78, -.10), (.05, .80, .60)), arm_R=((.85, .10, -.20), (.45, .60, .66)), stroke=(40, 10), sweep=22, scarf=(-.3, .8, .2))
P["guard_broken"] = pose(P["hurt"], hips=(-38, 0, 0), chest=(-16, 0, 0), head=(-12, 0, 8), lid=50, world=("arm_L", "arm_R"),
                         arm=((.86, -.12, .50), (.62, -.40, .67)), leg=((.44, .82, -.36), (.25, .25, -.93)), stroke=(34, 12), sweep=-10, scarf=(0, -.6, .4))
P["hook_R_hit"] = pose(P["guard"], hips=(44, 10, -28), chest=(10, 6, -10), head=(-44, -14, 34), lid=20, world=("arm_R", "arm_L", "leg_R"),    # arm and leg show on the striking side, the scarf on the other
                       arm_R=((.94, .30, -.14), (-.42, .88, -.22)), arm_L=((.10, .50, -.86), (-.30, .55, .78)),
                       leg_L=((.10, .60, -.79), (.05, -.50, -.86)), leg_R=((.84, -.20, -.50), (.70, -.45, -.55)), stroke=(4, 20), plane=80, sweep=24, scarf=(.8, .5, -.1))
P["hook_R_wind"] = pose(P["guard"], hips=(8, -26, 24), chest=(0, -12, 10), head=(-4, 36, -28), lid=20, world=("arm_R",),
                        arm_R=((.98, -.20, -.10), (.72, .55, .42)), stroke=(40, 10), sweep=20)
P["hook_L_hit"], P["hook_L_wind"] = flipped(P["hook_R_hit"]), flipped(P["hook_R_wind"])

# ---- Found weapons: a guard, light attacks, a charge and a heavy attack each ----
def armed(base=None, **kw):
    return pose(P["guard"] if base is None else base, **{"world": ("arm_R",), **kw})


P["needle_guard"] = armed(arm_R=((.72, .30, -.62), (.10, .95, .05)), grip=(-.15, .62, .77), arm_L=((.82, .10, -.10), (.35, .35, .85)))
P["needle_slash_wind"] = armed(P["needle_guard"], hips=(10, -44, 10), chest=(0, -14, 4), head=(-6, 54, -12), arm_R=((.88, -.30, .36), (.45, .10, .88)), grip=(.62, -.62, .48))
P["needle_slash_hit"] = armed(P["needle_guard"], hips=(40, 22, -10), chest=(8, 14, -4), head=(-36, -32, 12), arm_R=((.45, .88, -.05), (-.10, .99, -.05)), grip=(-.10, .99, -.06),
                              arm_L=((.75, -.55, -.35), (.30, -.50, -.80)), leg_L=((.20, .55, -.80), (.05, -.55, -.83)), leg_R=((.35, -.50, -.80), (.10, -.50, -.86)), stroke=(8, 30), plane=70, sweep=14, scarf=(.3, 1, 0))
P["needle_slash_follow"] = armed(P["needle_slash_hit"], hips=(34, 44, -16), chest=(8, 26, -6), head=(-28, -60, 18), arm_R=((-.35, .92, -.25), (-.80, .50, -.30)), grip=(-.93, .05, -.36))
P["needle_thrust_wind"] = armed(P["needle_guard"], hips=(18, -48, 0), chest=(0, -14, 0), head=(-10, 58, 0), arm_R=((.70, -.65, -.25), (.05, .92, .38)), grip=(-.04, 1, .04), arm_L=((.30, .90, .10), (-.10, .95, .25)))
P["needle_thrust_hit"] = armed(P["needle_guard"], hips=(62, 30, 0), chest=(8, 24, 0), head=(-50, -44, 0), lid=22, arm_R=((.12, .99, .05), (-.02, .99, -.14)), grip=(-.03, 1, .03),
                               arm_L=((.75, -.60, -.10), (.45, -.70, -.50)), leg_L=((.20, .35, -.92), (.05, -.55, -.83)), leg_R=((.25, -.55, -.80), (.10, -.35, -.93)), stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .05))
P["needle_charge"] = armed(P["needle_guard"], hips=(-10, -20, 8), chest=(-8, -8, 4), head=(14, 28, -10), lid=24, arm_R=((.80, .10, .60), (.05, -.10, .99)), grip=(.45, -.72, .52), second=-.075,
                           leg_L=((.25, .92, -.20), (.05, -.45, -.88)), leg_R=((.45, -.20, -.87), (.10, -.75, -.65)), stroke=(38, 10), sweep=24, scarf=(0, .8, .1))
P["needle_cleave_hit"] = armed(P["needle_guard"], hips=(58, 0, 0), chest=(14, 0, 0), head=(-54, 0, 0), lid=24, arm_R=((.24, .95, .05), (-.30, .94, -.10)), grip=(0, .99, -.10), second=-.075,
                               leg=((.24, .10, -.96), (.08, -.60, -.80)), stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .3))
P["needle_cleave_follow"] = armed(P["needle_cleave_hit"], hips=(66, 0, 0), arm_R=((.28, .70, -.66), (-.30, .45, -.84)), grip=(0, .25, -.97))

P["nunchuck_guard"] = armed(hips=(12, -18, 0), head=(-8, 20, 0), arm_R=((.92, .10, -.38), (.40, .80, .45)), grip=(.15, .55, .82), arm_L=((.45, .80, -.40), (-.25, .62, .74)))
P["nunchuck_wind"] = armed(P["nunchuck_guard"], hips=(10, -44, 12), chest=(0, -14, 4), head=(-6, 54, -14), arm_R=((.90, -.35, .25), (.45, -.10, .89)), grip=(.45, -.45, .77))
P["nunchuck_hit"] = armed(P["nunchuck_guard"], hips=(38, 20, -10), chest=(8, 14, -4), head=(-34, -30, 12), arm_R=((.45, .88, -.10), (-.05, .99, .05)), grip=(-.12, .96, .22),
                          arm_L=((.75, -.50, -.40), (.10, .40, .90)), leg_L=((.20, .55, -.80), (.05, -.55, -.83)), leg_R=((.35, -.50, -.80), (.10, -.50, -.86)), stroke=(8, 30), plane=70, sweep=14, scarf=(.3, 1, 0))
P["nunchuck_back_wind"] = armed(P["nunchuck_hit"], hips=(24, 48, -14), chest=(4, 24, -6), head=(-20, -62, 16), arm_R=((-.20, .94, .10), (-.90, .25, .35)), grip=(-.80, -.20, .55))
P["nunchuck_back_hit"] = armed(P["nunchuck_hit"], hips=(36, -20, 10), chest=(8, -12, 4), head=(-32, 30, -12), arm_R=((.05, .99, .0), (-.10, .98, .10)), grip=(.0, .98, .20))
P["nunchuck_charge"] = armed(P["nunchuck_guard"], hips=(-4, -34, 14), chest=(-6, -14, 6), head=(8, 46, -16), lid=24, arm_R=((.86, -.25, .44), (.25, -.05, .97)), grip=(.20, -.30, .93),
                             arm_L=((.40, .88, .05), (-.10, .95, .25)), leg_L=((.25, .92, -.20), (.05, -.45, -.88)), leg_R=((.45, -.20, -.87), (.10, -.75, -.65)), stroke=(40, 10), sweep=24, scarf=(0, .8, .1))
P["nunchuck_smash_hit"] = armed(P["nunchuck_hit"], hips=(60, 10, 0), chest=(12, 10, 0), head=(-54, -18, 0), lid=24, arm_R=((.28, .95, .05), (-.05, .99, -.05)), grip=(-.05, .99, .0),
                                leg=((.24, .10, -.96), (.08, -.60, -.80)), stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .3))

P["staff_guard"] = armed(hips=(10, -30, 0), chest=(2, -10, 0), head=(-8, 36, 0), arm_R=((.72, .05, -.69), (.05, .90, .0)), grip=(-.66, .48, .58), second=.26)
P["staff_sweep_wind"] = armed(P["staff_guard"], hips=(12, -72, 8), chest=(0, -28, 4), head=(-6, 92, -10), arm_R=((.55, -.80, -.20), (.40, -.55, .20)), grip=(.90, -.05, .25), second=None, arm_L=((.40, .90, -.10), (-.35, .90, .25)))
P["staff_sweep_hit"] = armed(P["staff_guard"], hips=(30, -14, -8), chest=(6, -6, -4), head=(-26, 16, 10), lid=20, arm_R=((.75, .05, -.62), (-.45, .88, .0)), grip=(-.04, 1, .0), second=.15,
                             leg_L=((.20, .55, -.80), (.05, -.55, -.83)), leg_R=((.35, -.50, -.80), (.10, -.50, -.86)), stroke=(8, 30), plane=60, sweep=14, scarf=(.4, 1, 0))
P["staff_sweep_follow"] = armed(P["staff_sweep_hit"], hips=(20, 46, -14), chest=(4, 20, -6), head=(-16, -56, 16), arm_R=((.45, .80, -.30), (-.50, .85, .0)), grip=(-.96, .10, -.05), second=None, arm_L=((.85, .20, -.30), (.30, .85, .30)))
P["staff_jab_wind"] = armed(P["staff_guard"], hips=(14, -40, 0), chest=(0, -16, 0), head=(-8, 52, 0), arm_R=((.55, -.75, -.35), (.20, -.20, -.40)), grip=(-.08, .99, .10), second=.24)
P["staff_jab_hit"] = armed(P["staff_sweep_hit"], hips=(50, -10, 0), chest=(8, -6, 0), head=(-44, 14, 0), arm_R=((.45, .60, -.62), (-.20, .96, .15)), grip=(-.03, 1, .0), second=.07, stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .05))
P["staff_charge"] = armed(P["staff_guard"], hips=(-12, -8, 0), chest=(-10, 0, 0), head=(18, 8, 0), lid=24, arm_R=((.62, .10, .78), (-.25, -.05, .96)), grip=(.16, -.82, .55), second=-.14,
                          leg_L=((.25, .92, -.20), (.05, -.45, -.88)), leg_R=((.45, -.20, -.87), (.10, -.75, -.65)), stroke=(38, 10), sweep=24, scarf=(0, .8, .1))
P["staff_slam_hit"] = armed(P["staff_sweep_hit"], hips=(58, 0, 0), chest=(14, 0, 0), head=(-54, 0, 0), lid=24, arm_R=((.24, .95, .05), (-.25, .95, -.10)), grip=(0, .99, -.08), second=-.14,
                            leg=((.24, .10, -.96), (.08, -.60, -.80)), stroke=(4, 20), plane=80, sweep=24, scarf=(0, 1, .3))
P["staff_slam_follow"] = armed(P["staff_slam_hit"], hips=(64, 0, 0), arm_R=((.26, .80, -.55), (-.25, .70, -.68)), grip=(0, .55, -.84))

P["pebble_guard"] = armed(hips=(8, -14, 0), head=(-6, 16, 0), arm_R=((.80, .05, .60), (.15, .10, .98)), grip=(.10, .15, .98), arm_L=((.50, .78, -.35), (-.10, .95, .25)))
P["pebble_wind"] = armed(P["pebble_guard"], hips=(4, -40, 10), chest=(-2, -14, 4), head=(0, 50, -12), arm_R=((.85, -.40, .34), (.35, -.45, .82)), grip=(.25, -.50, .83))
P["pebble_throw_hit"] = armed(P["pebble_guard"], hips=(50, 26, 0), chest=(8, 20, 0), head=(-42, -38, 0), lid=20, arm_R=((.18, .98, .05), (-.02, 1, .04)), grip=(0, .97, .24),
                              arm_L=((.75, -.50, -.35), (.40, -.30, -.85)), leg_L=((.20, .35, -.92), (.05, -.55, -.83)), leg_R=((.25, -.55, -.80), (.10, -.35, -.93)), stroke=(6, 24), plane=78, sweep=20, scarf=(0, 1, .05))
P["pebble_haul"] = armed(P["pebble_guard"], hips=(-8, -20, 6), head=(8, 24, -6), arm_R=((.80, -.20, -.10), (.10, .85, .50)), grip=(.0, .70, .70))
P["pebble_charge"] = armed(P["pebble_guard"], hips=(-8, -18, 6), chest=(-6, -6, 2), head=(12, 24, -8), lid=24, arm_R=((.62, .0, .80), (.05, .0, 1)), grip=(.05, .0, 1),
                           leg_L=((.25, .92, -.20), (.05, -.45, -.88)), leg_R=((.45, -.20, -.87), (.10, -.75, -.65)))
P["pebble_slam_hit"] = armed(P["pebble_throw_hit"], hips=(60, 8, 0), chest=(14, 6, 0), head=(-56, -12, 0), lid=24, arm_R=((.22, .96, -.05), (-.05, .95, -.28)), grip=(0, .95, -.28), scarf=(0, 1, .4))

P["reel_guard"] = armed(hips=(8, -20, 0), head=(-6, 22, 0), arm_R=((.62, .45, -.64), (-.10, .99, .12)), grip=(0, .05, 1), barrel=(0, 1, .05), arm_L=((.45, .70, -.55), (-.45, .88, .15)))
P["reel_aim"] = armed(P["reel_guard"], hips=(6, -30, 0), head=(-4, 32, 0), lid=26, arm_R=((.35, .93, -.05), (-.05, .99, .06)), barrel=(0, 1, 0), arm_L=((.35, .85, -.40), (-.55, .82, .15)))
P["reel_fire_hit"] = armed(P["reel_aim"], hips=(-14, -26, 0), chest=(-4, -6, 0), head=(18, 30, 0), arm_R=((.42, .85, .32), (.0, .90, .42)), grip=(0, -.20, .98), barrel=(0, .98, .20), leg=((.25, .85, -.45), (.08, .10, -.99)), scarf=(0, -.3, .5))
P["reel_pull_a"] = armed(P["reel_guard"], hips=(-30, -20, 0), chest=(-4, -6, 0), head=(32, 24, 0), lid=26, arm_R=((.55, .78, -.30), (-.05, .99, .05)), grip=(0, .0, 1), barrel=(0, 1, .0),
                         arm_L=((.30, .90, .20), (-.45, .70, .55)), leg=((.28, .90, -.33), (.10, .55, -.83)), stroke=(10, 46), plane=20, scarf=(0, .5, -.6))
P["reel_pull_b"] = armed(P["reel_pull_a"], hips=(-38, -26, 4), head=(40, 30, -4), arm_R=((.75, .25, -.60), (-.05, .99, .12)), arm_L=((.55, .60, -.58), (-.60, .78, .10)))
P["reel_tow_a"] = armed(P["forward"], hips=(76, 0, -8), head=(-60, 0, 6), lid=6, arm_R=((-.05, .99, .10), (-.30, .95, .05)), grip=(0, .05, 1), barrel=(0, 1, .05), second=-.02, leg=((.30, .0, -.95), (.10, -.25, -.96)), stroke=(2, 18), plane=84, sweep=26, scarf=(0, 1, .2))
P["reel_tow_b"] = armed(P["reel_tow_a"], hips=(66, 6, 14), head=(-52, -4, -10), leg_L=((.45, .30, -.84), (.10, -.10, -.99)), leg_R=((.30, -.25, -.92), (.20, -.60, -.77)))
P["reel_payout"] = armed(P["forward"], hips=(50, 0, -34), chest=(4, -14, 0), head=(-34, 10, 16), lid=16, arm_R=((.88, -.25, -.30), (.55, -.75, -.25)), grip=(.20, .25, .95), barrel=(.30, -.95, .0),
                         arm_L=((.34, .90, -.28), (-.10, .99, .05)), world=("arm_L", "arm_R"))
P["reel_hook_wind"] = armed(P["reel_guard"], hips=(20, -10, 0), arm_L=((.55, -.20, -.80), (-.10, .75, -.65)))
P["reel_hook_hit"] = armed(P["reel_guard"], hips=(40, -34, 0), chest=(6, -14, 0), head=(-32, 44, 0), world=("arm_L", "arm_R"), arm_R=((.80, -.25, -.54), (.20, .75, .62)), arm_L=((.10, .99, .0), (-.06, 1, .0)))
P["snared_a"] = pose(hips=(14, 14, 10), chest=(6, 0, 4), head=(-10, -8, 8), lid=8, arm=((.16, .04, -.99), (-.30, .25, -.92)), leg=((.03, .18, -.98), (-.01, -.20, -.98)), stroke=(-34, 8), sweep=-10, plane=20, scarf=(0, .3, .8))
P["snared_b"] = pose(P["snared_a"], hips=(-10, -16, -12), chest=(-6, 0, -6), head=(14, 12, -10), leg=((.03, .50, -.86), (-.01, -.65, -.76)))

# ---- Perch on a surface, then launch off it ---------------------------------
P["reach_ahead"] = pose(P["guard"], hips=(-40, 0, 0), chest=(4, 0, 0), head=(34, 0, 0), flat=-90, world=("leg_L", "leg_R"),
                        leg=((.20, .97, .10), (.02, .99, .05)), arm=((.85, .15, -.45), (.40, .70, .55)), stroke=(0, 50), plane=20, scarf=(0, -.5, .3))
P["perch_ahead"] = pose(P["reach_ahead"], hips=(4, 0, 0), chest=(16, 0, 0), head=(-16, 0, 0), lid=18,
                        leg=((.46, .62, .64), (-.10, .72, -.69)), arm=((.72, .30, -.62), (-.10, .97, .1)), stroke=(26, 16), plane=60, scarf=(0, .4, -.8))
P["press_ahead"] = pose(P["perch_ahead"], hips=(18, 0, 0), leg=((.52, .36, .78), (-.14, .56, -.82)), arm=((.60, -.45, -.66), (.20, .30, -.93)), stroke=(40, 10))
P["push_ahead"] = pose(P["reach_ahead"], hips=(-56, 0, 0), chest=(-8, 0, 0), head=(40, 0, 0), lid=18,
                       arm=((.45, .30, .84), (.05, .20, .98)), stroke=(-10, 30), plane=30, scarf=(0, -1, .1))
P["reach_below"] = pose(P["guard"], hips=(-6, 0, 0), head=(4, 0, 0), flat=0, world=("leg_L", "leg_R"),
                        leg=((.20, .20, -.96), (.02, -.04, -1)), arm=((.90, .10, .20), (.60, .30, .74)), stroke=(10, 50), scarf=(0, .2, 1))
P["perch_below"] = pose(P["reach_below"], hips=(34, 0, 0), chest=(8, 0, 0), head=(-34, 0, 0), lid=16,
                        leg=((.50, .82, -.28), (-.10, -.50, -.86)), arm=((.55, .45, -.70), (.0, .80, -.60)), stroke=(24, 18), plane=60, scarf=(0, .5, -.5))
P["press_below"] = pose(P["perch_below"], hips=(46, 0, 0), head=(-46, 0, 0), leg=((.55, .83, -.05), (-.10, -.62, -.78)),
                        arm=((.50, -.60, -.62), (.15, -.45, -.88)), stroke=(42, 10))
P["push_below"] = pose(P["reach_below"], hips=(20, 0, 0), chest=(-6, 0, 0), head=(-16, 0, 0), lid=18, leg=((.12, -.34, -.93), (.02, -.40, -.92)),
                       arm=((.30, .45, .84), (.0, .35, .94)), stroke=(-10, 30), scarf=(0, .5, -.9))
spun("springback", pose(FLIP, scarf=(0, -.6, .6)), (-130, -235), 0)

# ---- Fighting near the ground. He skims it on his wings, so this blends into flight.
LOW = dict(flat=0, world=("leg_L", "leg_R"))
P["ground_guard"] = pose(P["guard"], hips=(14, -24, 0), stroke=(18, 22), **LOW, leg_L=((.24, .62, -.75), (.04, -.30, -.95)), leg_R=((.42, -.05, -.91), (.10, -.55, -.83)))
P["glide_a"] = pose(P["ground_guard"], hips=(32, -10, 0), head=(-24, 10, 0), leg_L=((.18, .74, -.65), (.03, -.10, -.99)), leg_R=((.20, -.40, -.89), (.04, -.80, -.60)),
                    flat_R=38, arm=((.50, -.10, -.86), (-.05, .85, .0)), stroke=(20, 30), plane=60, scarf=(0, 1, .0))
P["glide_b"] = pose(P["glide_a"], hips=(32, 10, 0), head=(-24, -10, 0), leg_R=((.18, .74, -.65), (.03, -.10, -.99)), leg_L=((.20, -.40, -.89), (.04, -.80, -.60)),
                    flat_R=0, flat_L=38)
P["glide_back"] = pose(P["ground_guard"], hips=(-10, -20, 0), head=(8, 20, 0), leg_L=((.20, .86, -.47), (.05, .28, -.96)), leg_R=((.28, .15, -.95), (.05, -.55, -.83)),
                       flat_L=-24, scarf=(0, -.8, .1))
P["glide_left"] = pose(P["ground_guard"], hips=(12, -8, -22), head=(-8, 10, 18), leg_L=((.10, .40, -.91), (-.05, -.35, -.93)), leg_R=((.62, .10, -.78), (.40, -.30, -.86)), scarf=(-1, .2, 0))
P["glide_right"] = pose(P["ground_guard"], hips=(12, -30, 22), head=(-8, 30, -18), leg_R=((.10, .20, -.97), (-.05, -.40, -.91)), leg_L=((.62, .40, -.68), (.40, -.10, -.91)), scarf=(1, .2, 0))
P["jab_hit"] = pose(P["ground_guard"], hips=(24, 30, 0), chest=(6, 20, 0), head=(-26, -46, 0), lid=20, world=("leg_L", "leg_R", "arm_R"), arm_R=((.08, 1, .02), (-.04, 1, .04)),
                    leg_L=((.26, .66, -.70), (.05, -.45, -.89)), leg_R=((.30, -.45, -.84), (.06, -.50, -.86)), scarf=(0, 1, -.1))
P["cross_hit"] = flipped(P["jab_hit"])
CROUCH = pose(P["ground_guard"], hips=(30, 0, 0), chest=(10, 0, 0), head=(-26, 10, 0), lid=20, leg_L=((.40, .86, -.30), (-.05, -.62, -.78)),
              arm=((.80, .30, -.52), (.20, .80, .30)), flat_R=None, foot=10, world=("leg_L",), leg_R=((.95, .25, -.20), (.97, .15, -.18)), scarf=(-.8, .5, 0))
spun("sweep", CROUCH, (-70, 40, 150, 250), 1)
P["sweep_hit"] = pose(CROUCH, hips=(26, 330, 0), head=(-22, 40, 0), foot=20, world=("leg_L", "leg_R"), leg_R=((.10, .96, -.28), (.05, .97, -.25)))
P["roundhouse_hit"] = pose(P["spinkick_hit"], hips=(4, 62, -34), world=("leg_L", "leg_R"), flat_L=0, leg_L=((.14, .10, -.98), (.02, -.22, -.97)),
                           leg_R=((.06, .97, .24), (.02, .97, .24)))
P["slide_hit"] = pose(P["ground_guard"], hips=(-52, 16, 0), chest=(14, 0, 0), head=(38, -14, 0), lid=20, foot=10, flat=None, world=("leg_L", "leg_R"),
                      leg_R=((.08, .99, -.10), (.02, .99, -.14)), leg_L=((.40, .80, .44), (-.25, -.10, -.96)),
                      arm_L=((.70, -.55, -.45), (.50, -.10, -.86)), arm_R=((.70, .45, .20), (-.1, .8, .55)), stroke=(24, 20), plane=20, scarf=(0, 1, .2))
P["launcher_wind"] = pose(P["uppercut_wind"], flat=0, world=("leg_L", "leg_R"), leg=((.46, .84, -.28), (-.08, -.55, -.83)))
P["launcher_hit"] = pose(P["uppercut_hit"], hips=(-4, 26, 0), arm_R=((-.08, .74, .67), (-.12, .55, .83)))

# ---- Reactions and the ally's half of a shared launch -----------------------
LIMP = pose(hips=(18, 0, 8), chest=(14, 0, 0), head=(18, 0, 14), lid=52, arm=((.42, .15, -.9), (.10, .30, -.95)), leg=((.22, .30, -.93), (.08, -.40, -.91)),
            stroke=(12, 16), scarf=(0, .2, -1))
P["stun_a"], P["stun_b"] = LIMP, flipped(LIMP)
FLUNG = pose(P["hurt"], hips=(-60, 0, 0), chest=(20, 0, 0), head=(20, 0, 0), arm_L=((.50, .85, .15), (.15, .95, .28)), arm_R=((.55, .80, -.2), (.20, .97, .1)),
             leg_L=((.28, .95, .10), (.08, .80, -.60)), leg_R=((.34, .90, -.25), (.10, .60, -.80)), stroke=(-20, 14))
spun("flung", FLUNG, (-60, -150, -240, -330), 0)
P["splat"] = pose(P["hurt"], hips=(-12, 0, 0), head=(-20, 0, 12), lid=60, flat=None, arm=((.96, .0, .28), (.80, .10, .59)), leg=((.62, .0, -.78), (.50, .05, -.86)), stroke=(0, 4), plane=0)
P["brace"] = pose(P["guard"], hips=(22, 0, 0), chest=(10, 0, 0), head=(-36, 0, 0), flat=0, world=("arm_L", "arm_R", "leg_L", "leg_R"),
                  arm=((.20, .74, -.64), (-.42, .90, -.12)), leg=((.46, .62, -.64), (.0, -.40, -.92)), stroke=(20, 40))
P["brace_low"] = pose(P["brace"], hips=(34, 0, 0), head=(-46, 0, 0), arm=((.18, .66, -.73), (-.42, .88, -.24)), leg=((.52, .78, -.35), (-.02, -.58, -.81)))
P["toss_hit"] = pose(P["brace"], hips=(-12, 0, 0), chest=(-10, 0, 0), head=(-28, 0, 0), lid=12, arm=((.16, .52, .84), (-.22, .40, .89)),
                     leg=((.20, .10, -.97), (.02, -.10, -.99)), stroke=(-10, 60))

# ---- The left punch, a kick that sends the target up, grabs, throws and dodges -
P["punch_L_wind"] = flipped(P["punch_wind"])
P["guard_L"] = flipped(P["guard"])
P["launchkick_wind"] = pose(P["guard"], hips=(18, 0, 0), chest=(10, 0, 0), head=(-18, 0, 0), lid=20, leg_R=((.20, .90, .10), (.02, -.55, -.83)),
                            leg_L=((.24, .30, -.92), (.05, -.72, -.69)), stroke=(34, 18), scarf=(0, .5, .6))
P["launchkick_hit"] = pose(P["guard"], hips=(-30, 0, -6), chest=(4, 0, 0), head=(20, 0, 0), lid=20, foot=55, world=("leg_R",),
                           leg_R=((.0, .92, .38), (.0, .90, .44)), leg_L=((.18, .05, -.98), (.05, -.72, -.69)),
                           arm=((.80, -.35, -.48), (.45, .45, -.77)), stroke=(10, 42), plane=30, scarf=(0, .4, -.9))
P["launchkick_follow"] = pose(P["launchkick_hit"], hips=(-54, 0, -8), head=(26, 0, 0), foot=70, leg_R=((.0, .42, .91), (.0, .34, .94)), scarf=(0, .1, -1))
P["grab_hit"] = pose(P["guard"], hips=(40, 0, 0), chest=(4, 0, 0), head=(-34, 0, 0), lid=18, world=("arm_L", "arm_R"),
                     arm=((.34, .93, -.10), (-.16, .98, .04)), leg=((.20, -.25, -.95), (.05, -.50, -.86)), stroke=(10, 44), plane=66, sweep=10, scarf=(0, 1, .05))
P["grab_hold"] = pose(P["grab_hit"], hips=(8, 0, 0), chest=(6, 0, 0), head=(-8, 0, 0), arm=((.48, .66, -.58), (-.30, .94, .18)),
                      leg=((.28, .45, -.85), (.05, -.60, -.80)), stroke=(8, 44), plane=40, sweep=0, scarf=(0, .5, -.6))
P["throw_wind"] = pose(P["grab_hold"], hips=(-14, 0, 0), chest=(-6, 0, 0), head=(14, 0, 0), lid=22, arm=((.84, -.20, -.50), (-.50, .84, .22)),
                       leg=((.30, .80, -.52), (.05, -.60, -.80)), stroke=(36, 18))
P["throw_ahead_hit"] = pose(P["grab_hit"], hips=(48, 0, 0), head=(-42, 0, 0), lid=22, arm=((.20, .97, .12), (-.06, .99, .12)),
                            leg=((.18, -.50, -.85), (.05, -.40, -.92)))
P["throw_left_wind"] = pose(P["grab_hold"], hips=(14, -52, 10), chest=(0, -16, 0), head=(-8, 60, 0), lid=22, world=(),
                            arm=((.34, .80, -.50), (-.25, .95, .10)), stroke=(34, 18), scarf=(-.5, .7, 0))
P["throw_left_hit"] = pose(P["grab_hold"], hips=(20, 66, -14), chest=(0, 20, 0), head=(-12, -26, 0), lid=22, world=("arm_L", "arm_R"),
                           arm_L=((.96, .28, .02), (.99, .05, .10)), arm_R=((-.55, .80, -.10), (-.97, .22, .08)), stroke=(8, 42), scarf=(.8, .5, 0))
P["throw_right_wind"], P["throw_right_hit"] = flipped(P["throw_left_wind"]), flipped(P["throw_left_hit"])
P["throw_back_wind"] = pose(P["grab_hold"], hips=(30, 0, 0), chest=(8, 0, 0), head=(-26, 0, 0), lid=22, arm=((.44, .74, -.52), (-.30, .80, -.52)),
                            leg=((.34, .90, -.25), (.05, -.70, -.70)), stroke=(36, 18))
P["throw_back_hit"] = pose(P["grab_hold"], hips=(-68, 0, 0), chest=(-14, 0, 0), head=(-24, 0, 0), lid=22, foot=70, arm=((.24, -.62, .75), (-.06, -.86, .50)),
                           leg=((.18, .35, -.92), (.05, -.20, -.98)), stroke=(4, 40), scarf=(0, .3, -.95))
P["held_a"] = pose(P["hurt"], hips=(-12, 0, 8), chest=(-6, 0, 0), head=(14, 10, 8), lid=34, arm=((.52, .66, .40), (-.62, .50, .60)),
                   leg_L=((.24, .78, -.58), (.05, -.20, -.98)), leg_R=((.24, -.20, -.95), (.05, -.85, -.52)), stroke=(-4, 26), sweep=0, scarf=(0, .2, -.98))
P["held_b"] = flipped(P["held_a"])
spun("evade", TUCK, (-90, -180, -270, -360), 2)
spun("backtuck", pose(TUCK, scarf=(0, -.5, .6)), (-65, -165, -260), 0)
spun("fronttuck", pose(TUCK, scarf=(0, .9, .3)), (100, 200, 300), 0)

# ---- Walking. Wings folded, and the feet follow a path, so a boot on the floor stays put.
# gait: (stride, lift, duty) in body lengths and share of the cycle each boot is down.
P["walk"] = pose(P["stand"], hips=(7, 0, 0), chest=(2, 0, 0), head=(-8, 0, 0), gait=(.44, .11, .60), swing=.34, scarf=(0, .55, -.83))
P["run"] = pose(P["walk"], hips=(22, 0, 0), chest=(4, 0, 0), head=(-22, 0, 0), lid=12, gait=(.60, .20, .50), swing=.75,
                arm=((.42, .05, -.90), (-.05, .92, .15)), stroke=(20, 30), plane=60, scarf=(0, 1, -.15))
P["run_push"] = pose(P["forward"], hips=(38, 0, 0), head=(-34, 0, 0), flat_R=40, world=("leg_L", "leg_R"), leg_L=((.14, .88, -.46), (.04, -.35, -.94)),
                     leg_R=((.10, -.48, -.87), (.03, -.62, -.78)), arm_L=((.50, -.60, -.62), (.10, .40, -.91)), arm_R=((.42, .75, -.50), (-.10, .80, .58)), stroke=(-6, 40))
P["run_reach"] = pose(P["brake"], hips=(-6, 0, 0), chest=(0, 0, 0), head=(4, 0, 0), flat_L=-14, world=("leg_L", "leg_R"), leg_L=((.14, .72, -.68), (.03, .28, -.96)),
                      leg_R=((.14, .20, -.97), (.04, -.70, -.71)), stroke=(18, 46), scarf=(0, .8, .3))
STEP = .5                                            # seconds for two steps

# clip: (loops, [(seconds, pose)]). Hit frames are the keys named *_hit.
def between(a, b, k):
    """A pose part of the way from a to b. Limb directions do not need to be unit length."""
    def mix(x, y):
        return tuple(mix(i, j) for i, j in zip(x, y)) if isinstance(x, tuple) else x + (y - x) * k
    a, b = ({**{l + s: p[l] for l in LIMBS for s in ("_L", "_R")}, **p} for p in (a, b))
    return {n: mix(a[n], b[n]) if n in a and b[n] is not None and a[n] is not None and n not in ("world", "flat") else v for n, v in b.items()}


# Let go too early: half the swing, and his weight runs past it.
for _miss, _from, _to, _k in (("heavy", "heavy_hold", "heavypunch_hit", .55), ("heavykick", "heavykick_hold", "lowkick_hit", .6), ("needle", "needle_charge", "needle_cleave_hit", .5),
                              ("nunchuck", "nunchuck_charge", "nunchuck_smash_hit", .55), ("staff", "staff_charge", "staff_slam_hit", .5), ("pebble", "pebble_charge", "pebble_slam_hit", .5)):
    P[_miss + "_miss"] = pose(between(P[_from], P[_to], _k), lid=46)

CLIPS = {
    "Hover": (True, [(0, "hover"), (2, "hover")]),
    "Stand": (True, [(0, "stand"), (2, "stand")]),
    "Guard": (True, [(0, "guard"), (1, "guard")]),
    "FlyForward": (True, [(0, "forward"), (1, "forward")]),
    "Boost": (True, [(0, "boost"), (1, "boost")]),
    "Climb": (True, [(0, "climb"), (1, "climb")]),
    "Dive": (True, [(0, "dive"), (1, "dive")]),
    "BankLeft": (True, [(0, "bank_L"), (1, "bank_L")]),
    "BankRight": (True, [(0, "bank_R"), (1, "bank_R")]),
    "BrakeToHover": (False, [(0, "forward"), (.15, "brake"), (.40, "brake"), (.75, "hover")]),
    "Land": (False, [(0, "hover"), (.20, "land"), (.45, "land"), (.85, "stand")]),
    "StrikePunch": (False, [(0, "guard"), (.10, "punch_wind"), (.18, "punch_hit"), (.30, "punch_hit"), (.55, "guard")]),
    "StrikeUp": (False, [(0, "guard"), (.12, "upkick_wind"), (.22, "upkick_hit"), (.36, "upkick_hit"), (.65, "guard")]),
    "StrikeSide": (False, [(0, "guard"), (.20, "sidekick_hit"), (.34, "sidekick_hit"), (.62, "guard")]),
    "Counter": (False, [(0, "guard"), (.08, "counter_block"), (.25, "counter_block"), (.33, "counter_hit"), (.45, "counter_hit"), (.75, "guard")]),
    "EvadeRoll": (False, [(0, "hover"), (.10, "evade_0"), (.17, "evade_90"), (.24, "evade_180"), (.31, "evade_270"), (.38, "evade_360"), (.60, "hover")]),
    "StrikeDashPunch": (False, [(0, "guard"), (.10, "coil"), (.18, "dash"), (.34, "dashpunch_hit"), (.44, "dashpunch_hit"), (.72, "guard")]),
    "StrikeFlyingKick": (False, [(0, "guard"), (.10, "coil"), (.20, "flykick_tuck"), (.36, "flykick_hit"), (.48, "flykick_hit"), (.78, "guard")]),
    "StrikeSpinKick": (False, [(0, "guard"), (.10, "coil"), (.18, "whirl_80"), (.25, "whirl_180"), (.32, "whirl_280"), (.40, "spinkick_hit"), (.50, "spinkick_hit"), (.80, "guard")]),
    "StrikeDiveStomp": (False, [(0, "guard"), (.10, "coil"), (.18, "flip_110"), (.26, "flip_225"), (.32, "flip_320"), (.40, "stomp_hit"), (.52, "stomp_hit"), (.82, "guard")]),
    "StrikeUppercut": (False, [(0, "guard"), (.12, "uppercut_wind"), (.19, "screw_50"), (.25, "screw_165"), (.31, "screw_275"), (.38, "uppercut_hit"), (.50, "uppercut_hit"), (.80, "guard")]),
    "StrikeFlipKick": (False, [(0, "guard"), (.12, "coil"), (.34, "flipkick_hit"), (.42, "flipkick_hit"), (.52, "backflip_-165"), (.60, "backflip_-260"), (.80, "guard")]),
    "StrikeBackKick": (False, [(0, "guard"), (.14, "backkick_tuck"), (.30, "backkick_hit"), (.42, "backkick_hit"), (.72, "guard")]),
    "StrikeLeft": (False, [(0, "guard"), (.14, "left_tuck"), (.30, "left_hit"), (.42, "left_hit"), (.72, "guard")]),
    "StrikeRight": (False, [(0, "guard"), (.14, "right_tuck"), (.30, "right_hit"), (.42, "right_hit"), (.72, "guard")]),
    "EvadeVault": (False, [(0, "guard"), (.10, "coil"), (.18, "dash"), (.30, "vault_plant"), (.40, "vault_170"), (.50, "vault_275"), (.78, "guard")]),
    "StrikeHammer": (False, [(0, "guard"), (.24, "hammer_wind"), (.32, "hammer_wind"), (.42, "hammer_hit"), (.58, "hammer_hit"), (.95, "guard")]),
    "StrikeFlurry": (False, [(0, "guard"), (.08, "punch_wind"), (.15, "punch_hit"), (.27, "punch_L_hit"), (.39, "punch_hit"), (.53, "knee_hit"), (.63, "knee_hit"), (.90, "guard")]),
    "StrikePunchLeft": (False, [(0, "guard_L"), (.10, "punch_L_wind"), (.18, "punch_L_hit"), (.30, "punch_L_hit"), (.55, "guard")]),
    "StrikeLaunchKick": (False, [(0, "guard"), (.14, "launchkick_wind"), (.26, "launchkick_hit"), (.36, "launchkick_follow"), (.46, "launchkick_follow"), (.78, "guard")]),
    "EvadeRollLeft": (False, [(0, "hover"), (.10, "evade_0"), (.17, "evade_-90"), (.24, "evade_-180"), (.31, "evade_-270"), (.38, "evade_-360"), (.60, "hover")]),
    "EvadeForward": (False, [(0, "hover"), (.10, "fronttuck_100"), (.20, "fronttuck_200"), (.30, "fronttuck_300"), (.60, "hover")]),
    "EvadeBackflip": (False, [(0, "hover"), (.10, "backtuck_-65"), (.20, "backtuck_-165"), (.30, "backtuck_-260"), (.60, "hover")]),
    # Grab, hold, then throw. Every throw starts from the hold
    "GrabReach": (False, [(0, "guard"), (.08, "coil"), (.18, "grab_hit"), (.22, "grab_hit"), (.38, "grab_hold")]),
    "GrabHold": (True, [(0, "grab_hold"), (1, "grab_hold")]),
    "ThrowAhead": (False, [(0, "grab_hold"), (.14, "throw_wind"), (.26, "throw_ahead_hit"), (.38, "throw_ahead_hit"), (.68, "guard")]),
    "ThrowBack": (False, [(0, "grab_hold"), (.14, "throw_back_wind"), (.32, "throw_back_hit"), (.38, "throw_back_hit"), (.48, "backflip_-165"), (.57, "backflip_-260"), (.80, "guard")]),
    "ThrowLeft": (False, [(0, "grab_hold"), (.14, "throw_left_wind"), (.28, "throw_left_hit"), (.40, "throw_left_hit"), (.72, "guard")]),
    "ThrowRight": (False, [(0, "grab_hold"), (.14, "throw_right_wind"), (.28, "throw_right_hit"), (.40, "throw_right_hit"), (.72, "guard")]),
    "Grabbed": (True, [(0, "held_a"), (.375, "held_b"), (.75, "held_a")]),
    # Surfaces: fly in and plant, hold, then push off
    "PerchAhead": (False, [(0, "forward"), (.16, "reach_ahead"), (.30, "perch_ahead"), (.40, "perch_ahead")]),
    "PerchAheadHold": (True, [(0, "perch_ahead"), (1, "perch_ahead")]),
    "PerchBelow": (False, [(0, "hover"), (.16, "reach_below"), (.30, "perch_below"), (.40, "perch_below")]),
    "PerchBelowHold": (True, [(0, "perch_below"), (1, "perch_below")]),
    "LaunchTurn": (False, [(0, "perch_ahead"), (.08, "press_ahead"), (.18, "push_ahead"), (.30, "flip_110"), (.44, "dash"), (.70, "hover")]),
    "LaunchFlip": (False, [(0, "perch_ahead"), (.08, "press_ahead"), (.18, "push_ahead"), (.30, "springback_-130"), (.40, "springback_-235"), (.66, "guard")]),
    "LaunchUp": (False, [(0, "perch_below"), (.08, "press_below"), (.18, "push_below"), (.34, "climb"), (.66, "hover")]),
    "AssistLaunch": (False, [(0, "ground_guard"), (.20, "brace"), (.46, "brace"), (.54, "brace_low"), (.64, "toss_hit"), (.78, "toss_hit"), (1.1, "ground_guard")]),
    # Near the ground: the same hover, kept low
    "Walk": (True, [(0, "walk"), (STEP, "walk")]),
    "WalkTakeOff": (False, [(0, "walk"), (.25, "run"), (.36, "run_push"), (.44, "run_push"), (.70, "forward")]),
    "WalkLanding": (False, [(0, "forward"), (.16, "run_reach"), (.30, "run"), (.70, "walk")]),
    "GroundGuard": (True, [(0, "ground_guard"), (1, "ground_guard")]),
    "GroundForward": (True, [(0, "glide_a"), (.25, "glide_b"), (.5, "glide_a")]),
    "GroundBack": (True, [(0, "glide_back"), (.5, "glide_back")]),
    "GroundLeft": (True, [(0, "glide_left"), (.5, "glide_left")]),
    "GroundRight": (True, [(0, "glide_right"), (.5, "glide_right")]),
    "TakeOff": (False, [(0, "ground_guard"), (.10, "press_below"), (.20, "push_below"), (.55, "hover")]),
    "StrikeGroundJab": (False, [(0, "ground_guard"), (.09, "jab_hit"), (.15, "jab_hit"), (.25, "cross_hit"), (.34, "cross_hit"), (.60, "ground_guard")]),
    "StrikeGroundSweep": (False, [(0, "ground_guard"), (.08, "sweep_-70"), (.15, "sweep_40"), (.22, "sweep_150"), (.28, "sweep_250"), (.34, "sweep_hit"), (.44, "sweep_hit"), (.74, "ground_guard")]),
    "StrikeGroundKick": (False, [(0, "ground_guard"), (.12, "whirl_280"), (.24, "roundhouse_hit"), (.36, "roundhouse_hit"), (.66, "ground_guard")]),
    "StrikeGroundSlide": (False, [(0, "ground_guard"), (.08, "glide_a"), (.22, "slide_hit"), (.42, "slide_hit"), (.72, "ground_guard")]),
    "StrikeGroundLauncher": (False, [(0, "ground_guard"), (.14, "launcher_wind"), (.28, "launcher_hit"), (.42, "launcher_hit"), (.72, "hover")]),
    # Reactions, for anyone on this rig
    "Stunned": (True, [(0, "stun_a"), (.75, "stun_b"), (1.5, "stun_a")]),
    "Knockback": (True, [(0, "flung_-60"), (.12, "flung_-150"), (.24, "flung_-240"), (.36, "flung_-330"), (.5, "flung_-60")]),
    "KnockbackImpact": (False, [(0, "flung_-60"), (.06, "splat"), (.45, "splat"), (.9, "stun_a")]),
    "Hurt": (False, [(0, "hover"), (.08, "hurt"), (.30, "hurt"), (.70, "hover")]),
    "Block": (True, [(0, "block"), (1, "block")]),
    "BlockHit": (False, [(0, "block"), (.06, "block_hit"), (.14, "block_hit"), (.35, "block")]),
    "Parry": (False, [(0, "guard"), (.05, "parry_in"), (.12, "parry_out"), (.25, "parry_out"), (.50, "guard")]),
    "Parried": (False, [(0, "guard"), (.08, "parried"), (.60, "parried"), (.90, "guard")]),
    "HeavyHold": (True, [(0, "heavy_hold"), (1, "heavy_hold")]),
    "HeavyPunch": (False, [(0, "heavy_hold"), (.20, "heavypunch_hit"), (.40, "heavypunch_hit"), (.85, "guard")]),
    "HeavyHoldKick": (True, [(0, "heavykick_hold"), (1, "heavykick_hold")]),
    "HeavyMiss": (False, [(0, "heavy_hold"), (.16, "heavy_miss"), (.26, "heavy_miss"), (.55, "guard")]),
    "HeavyKickMiss": (False, [(0, "heavykick_hold"), (.18, "heavykick_miss"), (.28, "heavykick_miss"), (.60, "guard")]),
    "HeavyKick": (False, [(0, "heavykick_hold"), (.12, "heavykick_wind"), (.28, "heavykick_hit"), (.48, "heavykick_hit"), (.95, "guard")]),
    "GuardBroken": (False, [(0, "block"), (.08, "guard_broken"), (.90, "guard_broken"), (1.2, "guard")]),
    "StrikeHookRight": (False, [(0, "guard"), (.10, "hook_R_wind"), (.22, "hook_R_hit"), (.34, "hook_R_hit"), (.62, "guard")]),
    "StrikeHookLeft": (False, [(0, "guard"), (.10, "hook_L_wind"), (.22, "hook_L_hit"), (.34, "hook_L_hit"), (.62, "guard")]),
    "StrikeHighPunch": (False, [(0, "guard"), (.10, "punch_wind"), (.18, "highpunch_hit"), (.30, "highpunch_hit"), (.55, "guard")]),
    "StrikeLowPunch": (False, [(0, "guard"), (.10, "punch_wind"), (.18, "lowpunch_hit"), (.30, "lowpunch_hit"), (.55, "guard")]),
    "StrikeLowKick": (False, [(0, "guard"), (.20, "lowkick_hit"), (.34, "lowkick_hit"), (.62, "guard")]),
    "AttackPunch": (False, [(0, "guard"), (.20, "attack_punch_wind"), (.55, "attack_punch_wind"), (.70, "punch_hit"), (.95, "punch_hit"), (1.2, "guard")]),
    "AttackKick": (False, [(0, "guard"), (.20, "attack_kick_wind"), (.55, "attack_kick_wind"), (.70, "attack_kick_hit"), (.95, "attack_kick_hit"), (1.2, "guard")]),
}

# Found weapons. Staff, pebble and reel land on the contact times in Astra's WeaponRow. Snared is for whoever is caught.
WEAPON_CLIPS = {
    "NeedleGuard": (True, [(0, "needle_guard"), (1, "needle_guard")]),
    "NeedleSlash": (False, [(0, "needle_guard"), (.09, "needle_slash_wind"), (.18, "needle_slash_hit"), (.27, "needle_slash_follow"), (.34, "needle_slash_follow"), (.58, "needle_guard")]),
    "NeedleThrust": (False, [(0, "needle_guard"), (.11, "needle_thrust_wind"), (.20, "needle_thrust_hit"), (.32, "needle_thrust_hit"), (.58, "needle_guard")]),
    "NeedleCharge": (True, [(0, "needle_charge"), (1, "needle_charge")]),
    "NeedleCleave": (False, [(0, "needle_charge"), (.20, "needle_cleave_hit"), (.30, "needle_cleave_follow"), (.44, "needle_cleave_follow"), (.85, "needle_guard")]),
    "NeedleMiss": (False, [(0, "needle_charge"), (.16, "needle_miss"), (.26, "needle_miss"), (.55, "needle_guard")]),
    "NunchuckGuard": (True, [(0, "nunchuck_guard"), (1, "nunchuck_guard")]),
    "NunchuckWhip": (False, [(0, "nunchuck_guard"), (.08, "nunchuck_wind"), (.16, "nunchuck_hit"), (.24, "nunchuck_hit"), (.44, "nunchuck_guard"), (.55, "nunchuck_guard")]),
    "NunchuckFlurry": (False, [(0, "nunchuck_guard"), (.08, "nunchuck_wind"), (.16, "nunchuck_hit"), (.23, "nunchuck_back_wind"), (.30, "nunchuck_back_hit"), (.37, "nunchuck_wind"), (.44, "nunchuck_hit"), (.52, "nunchuck_hit"), (.72, "nunchuck_guard"), (.85, "nunchuck_guard")]),
    "NunchuckCharge": (True, [(0, "nunchuck_charge"), (1, "nunchuck_charge")]),
    "NunchuckSmash": (False, [(0, "nunchuck_charge"), (.20, "nunchuck_smash_hit"), (.30, "nunchuck_smash_hit"), (.58, "nunchuck_guard"), (.85, "nunchuck_guard")]),
    "NunchuckMiss": (False, [(0, "nunchuck_charge"), (.16, "nunchuck_miss"), (.26, "nunchuck_miss"), (.55, "nunchuck_guard")]),
    "StaffGuard": (True, [(0, "staff_guard"), (1, "staff_guard")]),
    "StaffSweep": (False, [(0, "staff_guard"), (.12, "staff_sweep_wind"), (.24, "staff_sweep_hit"), (.34, "staff_sweep_follow"), (.42, "staff_sweep_follow"), (.72, "staff_guard")]),
    "StaffJab": (False, [(0, "staff_guard"), (.13, "staff_jab_wind"), (.24, "staff_jab_hit"), (.34, "staff_jab_hit"), (.62, "staff_guard")]),
    "StaffCharge": (True, [(0, "staff_charge"), (1, "staff_charge")]),
    "StaffSlam": (False, [(0, "staff_charge"), (.24, "staff_slam_hit"), (.32, "staff_slam_follow"), (.48, "staff_slam_follow"), (.90, "staff_guard")]),
    "StaffMiss": (False, [(0, "staff_charge"), (.18, "staff_miss"), (.28, "staff_miss"), (.60, "staff_guard")]),
    "PebbleGuard": (True, [(0, "pebble_guard"), (1, "pebble_guard")]),
    "PebbleThrow": (False, [(0, "pebble_guard"), (.12, "pebble_wind"), (.22, "pebble_throw_hit"), (.34, "pebble_throw_hit"), (.50, "pebble_haul"), (.80, "pebble_guard")]),
    "PebbleCharge": (True, [(0, "pebble_charge"), (1, "pebble_charge")]),
    "PebbleSlam": (False, [(0, "pebble_charge"), (.32, "pebble_slam_hit"), (.50, "pebble_slam_hit"), (.66, "pebble_haul"), (1, "pebble_guard")]),
    "PebbleMiss": (False, [(0, "pebble_charge"), (.20, "pebble_miss"), (.30, "pebble_miss"), (.60, "pebble_guard")]),
    "ReelGuard": (True, [(0, "reel_guard"), (1, "reel_guard")]),
    "ReelFire": (False, [(0, "reel_guard"), (.10, "reel_aim"), (.14, "reel_fire_hit"), (.22, "reel_aim"), (.36, "reel_aim"), (.60, "reel_pull_a")]),
    "ReelPull": (True, [(0, "reel_pull_a"), (.25, "reel_pull_b"), (.5, "reel_pull_a")]),
    "ReelTow": (True, [(0, "reel_tow_a"), (.5, "reel_tow_b"), (1, "reel_tow_a")]),
    "ReelPayOut": (True, [(0, "reel_payout"), (1, "reel_payout")]),
    "ReelHook": (False, [(0, "reel_guard"), (.14, "reel_hook_wind"), (.30, "reel_hook_hit"), (.44, "reel_hook_hit"), (.75, "reel_guard")]),
    "Snared": (True, [(0, "snared_a"), (.25, "snared_b"), (.5, "snared_a")]),
}
CLIPS.update(WEAPON_CLIPS)

# Posed and checked, but not exported until they are agreed.
DRAFTS = set()

# Travel for gameplay to apply. The clips stay in place: whoever owns PlayerRoot moves it.
# toward: direction of the target from him, as (right, up, forward). tip: bone that lands the blow.
# "Hands" is the point between both. contacts: when the blow would land. Combat decides if it does.
# travel: (seconds, share of the gap covered). lift: height of the arc as a share of the gap.
# past: units to carry on beyond the target, spread over the 0.3 s after travel ends.
# Times are at normal playback speed.
_UP, _DOWN = (0, .94, .34), (0, -.91, .42)
MOVES = {
    "HeavyPunch": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.20], travel=[(.04, 0), (.20, 1)], lift=0, past=0),
    "HeavyKick": dict(toward=(0, 0, 1), tip="Feet", contacts=[.28], travel=[(.12, 0), (.28, 1)], lift=0, past=0),
    "StrikeHookRight": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.22], travel=[(.06, 0), (.22, 1)], lift=0, past=0),
    "StrikeHookLeft": dict(toward=(0, 0, 1), tip="Hand_L", contacts=[.22], travel=[(.06, 0), (.22, 1)], lift=0, past=0),
    "StrikeHighPunch": dict(toward=(0, .62, .78), tip="Hand_R", contacts=[.18], travel=[(.05, 0), (.18, 1)], lift=0, past=0),
    "StrikeLowPunch": dict(toward=(0, -.34, .94), tip="Hand_R", contacts=[.18], travel=[(.05, 0), (.18, 1)], lift=0, past=0),
    "StrikeLowKick": dict(toward=(0, -.55, .84), tip="Foot_R", contacts=[.20], travel=[(.05, 0), (.20, 1)], lift=0, past=0),
    "AttackPunch": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.70], travel=[(.55, 0), (.70, 1)], lift=0, past=0),
    "AttackKick": dict(toward=(0, 0, 1), tip="Foot_R", contacts=[.70], travel=[(.55, 0), (.70, 1)], lift=0, past=0),
    "StrikeDashPunch": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.34], travel=[(.10, 0), (.34, 1)], lift=0, past=0),
    "StrikeFlyingKick": dict(toward=(0, 0, 1), tip="Foot_R", contacts=[.36], travel=[(.10, 0), (.36, 1)], lift=.10, past=0),
    "StrikeSpinKick": dict(toward=(0, 0, 1), tip="Foot_R", contacts=[.40], travel=[(.10, 0), (.36, 1)], lift=0, past=0),
    "StrikeHammer": dict(toward=(0, -.26, .97), tip="Hands", contacts=[.42], travel=[(.06, 0), (.40, 1)], lift=.25, past=0),
    "StrikeDiveStomp": dict(toward=_DOWN, tip="Foot_R", contacts=[.40], travel=[(.10, 0), (.40, 1)], lift=.15, past=0),
    "StrikeUppercut": dict(toward=_UP, tip="Hand_R", contacts=[.38], travel=[(.12, 0), (.38, 1)], lift=0, past=0),
    "StrikeFlipKick": dict(toward=_UP, tip="Foot_R", contacts=[.34], travel=[(.12, 0), (.34, 1)], lift=0, past=0),
    "StrikeBackKick": dict(toward=(0, 0, -1), tip="Foot_R", contacts=[.30], travel=[(.06, 0), (.30, 1)], lift=0, past=0),
    "StrikeLeft": dict(toward=(-1, 0, 0), tip="Foot_L", contacts=[.30], travel=[(.06, 0), (.30, 1)], lift=0, past=0),
    "StrikeRight": dict(toward=(1, 0, 0), tip="Foot_R", contacts=[.30], travel=[(.06, 0), (.30, 1)], lift=0, past=0),
    "EvadeVault": dict(toward=(0, -.43, .90), tip="Hands", contacts=[.30], travel=[(.10, 0), (.30, 1)], lift=.20, past=1.4),
    "StrikeFlurry": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.15, .27, .39, .53], travel=[(0, 0), (.15, 1)], lift=0, past=0),
    "StrikeGroundJab": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.09, .25], travel=[(0, 0), (.09, 1)], lift=0, past=0),
    "StrikeGroundSweep": dict(toward=(0, -.58, .81), tip="Foot_R", contacts=[.34], travel=[(.04, 0), (.30, 1)], lift=0, past=0),
    "StrikeGroundKick": dict(toward=(0, 0, 1), tip="Foot_R", contacts=[.24], travel=[(.04, 0), (.24, 1)], lift=0, past=0),
    "StrikeGroundSlide": dict(toward=(0, -.58, .81), tip="Foot_R", contacts=[.22], travel=[(.06, 0), (.30, 1)], lift=0, past=0),
    "StrikeGroundLauncher": dict(toward=(0, .77, .64), tip="Hand_R", contacts=[.28], travel=[(.06, 0), (.26, 1)], lift=0, past=0),
    "PerchAhead": dict(toward=(0, 0, 1), tip="Feet", contacts=[.16], travel=[(0, 0), (.16, 1)], lift=0, past=0),
    "PerchBelow": dict(toward=(0, -1, 0), tip="Feet", contacts=[.16], travel=[(0, 0), (.16, 1)], lift=0, past=0),
    "StrikePunch": dict(toward=(0, 0, 1), tip="Hand_R", contacts=[.18], travel=[(.05, 0), (.18, 1)], lift=0, past=0),
    "StrikePunchLeft": dict(toward=(0, 0, 1), tip="Hand_L", contacts=[.18], travel=[(.05, 0), (.18, 1)], lift=0, past=0),
    "StrikeLaunchKick": dict(toward=(0, .38, .92), tip="Foot_R", contacts=[.26], travel=[(.06, 0), (.26, 1)], lift=0, past=0),
    "GrabReach": dict(toward=(0, 0, 1), tip="Hands", contacts=[.18], travel=[(.05, 0), (.18, 1)], lift=0, past=0),
    "StrikeUp": dict(toward=(0, .88, .47), tip="Foot_R", contacts=[.22], travel=[(.06, 0), (.22, 1)], lift=0, past=0),
    "StrikeSide": dict(toward=(0, 0, 1), tip="Foot_R", contacts=[.20], travel=[(.05, 0), (.20, 1)], lift=0, past=0),
    "Counter": dict(toward=(0, 0, 1), tip="Hands", contacts=[.33], travel=[(.25, 0), (.33, 1)], lift=0, past=0),
}

# Feet stay planted on the surface between these times, so PlayerRoot moves around them.
PLANTED = {"PerchAhead": (.16, .40), "PerchAheadHold": (0, 1), "LaunchTurn": (0, .18), "LaunchFlip": (0, .18),
           "PerchBelow": (.16, .40), "PerchBelowHold": (0, 1), "LaunchUp": (0, .18)}
# press: when he starts to shove. release: when his feet leave. away: direction he leaves in, before any turn.
# turn: (start, end, degrees) of heading change gameplay applies to PlayerRoot.
LAUNCHES = {
    "LaunchTurn": dict(away=(0, .26, -.97), press=.08, release=.18, turn=(.18, .40, 180)),
    "LaunchFlip": dict(away=(0, .50, -.87), press=.08, release=.18, turn=None),
    "LaunchUp": dict(away=(0, .91, .41), press=.08, release=.18, turn=None),
}
# Ally's half of a shared launch: the flyer's LaunchUp starts at `hold`, so both let go together.
ASSIST = dict(ally="AssistLaunch", flyer="LaunchUp", hold=.46, release=.64)
# release: when his hands let go. away: direction the thrown body leaves in, relative to his heading.
THROWS = {
    "ThrowAhead": dict(away=(0, .12, .99), release=.26),
    "ThrowBack": dict(away=(0, .50, -.87), release=.32),
    "ThrowLeft": dict(away=(-.99, .10, 0), release=.28),
    "ThrowRight": dict(away=(.99, .10, 0), release=.28),
}
# Clips that keep the boots on the floor, with how firmly: (seconds, 0 to 1). Hips dip, PlayerRoot does not.
_ALWAYS = [(0, 1)]
GROUNDED = {"Walk": _ALWAYS, "WalkTakeOff": [(.34, 1), (.46, 0)], "WalkLanding": [(.10, 0), (.20, 1)], "Stand": _ALWAYS, "Land": [(.10, 0), (.20, 1)], "GroundGuard": _ALWAYS, "GroundForward": _ALWAYS, "GroundBack": _ALWAYS,
            "GroundLeft": _ALWAYS, "GroundRight": _ALWAYS, "AssistLaunch": _ALWAYS, "StrikeGroundJab": _ALWAYS, "StrikeGroundSweep": _ALWAYS,
            "StrikeGroundKick": _ALWAYS, "StrikeGroundSlide": _ALWAYS, "TakeOff": [(.16, 1), (.26, 0)], "StrikeGroundLauncher": [(.16, 1), (.26, 0)]}

ENDS_ON_STEP = ("WalkLanding",)                     # steps timed so the clip ends where Walk begins


def turn(t):
    """(pitch forward, yaw left, bank right) as a rotation in authoring space."""
    x, y, z = (math.radians(a) for a in t)
    return (Matrix.Rotation(y, 3, "Z") @ Matrix.Rotation(-z, 3, "Y") @ Matrix.Rotation(x, 3, "X")).to_quaternion()


def point(d, s):
    return V((d[0] * s, -d[1], d[2])).normalized()


def off_back(d, torso):
    """Lift a scarf direction that runs down his back clear of it."""
    back, down = torso @ V((0, 1, 0)), torso @ V((0, 0, -1))
    short = .42 - d.dot(back)
    if short > 0 and d.dot(down) > 0:
        d = d + back * short * min(1, d.dot(down) / .5)
    return d.normalized()


def gripped(socket, w, along, barrel):
    """Turn his right hand so that what it holds runs `along`. barrel also settles which way it faces, for the reel."""
    if barrel is None:
        return (w @ socket @ V((0, 1, 0))).rotation_difference(along) @ w
    fire = point(barrel, -1)
    up = (along - fire * along.dot(fire)).normalized()
    return Matrix((up.cross(-fire), up, -fire)).transposed().to_quaternion() @ socket.inverted()


def chain(rig, turns, bone, lift=0.0):
    """Matrix of one bone under local turns, without touching the scene."""
    b, out = rig.data.bones[bone], Matrix.Identity(4)
    while b:
        rel = b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local
        own = turns.get(b.name, Quaternion()).to_matrix().to_4x4()
        if b.name == "Hips":
            own = Matrix.Translation((0, lift, 0)) @ own
        out, b = rel @ own @ out, b.parent
    return out


def second_hand(rig, out, at, share):
    """Bring his left fist to a point `at` units along what the right one holds. share eases it in and out."""
    grip, rest = chain(rig, out, "Socket_Hand_R"), {b.name: b.matrix_local.to_quaternion() for b in rig.data.bones}
    along = (grip.to_3x3() @ V((0, 1, 0))).normalized()
    goal, chest = grip.translation + along * at, chain(rig, out, "Chest").to_quaternion() @ rest["Chest"].inverted()
    shoulder, elbow, wrist, palm = (rig.data.bones[n].head_local for n in ("ArmUpper_L", "ArmLower_L", "Hand_L", "Socket_Hand_L"))
    a, c, fist = (elbow - shoulder).length, (wrist - elbow).length, (palm - wrist).length
    root, low = chain(rig, out, "ArmUpper_L").translation, None
    for _ in range(4):                               # the fist reaches past the wrist along the forearm
        d = goal - (low * fist if low else V()) - root
        n = max(abs(a - c) + .01, min(d.length, (a + c) * .998))
        d.normalize()
        bend = math.acos(max(-1, min(1, (a * a + n * n - c * c) / (2 * a * n))))
        out_down = chest @ V((.75, .25, -.60))
        pole = (out_down - d * out_down.dot(d)).normalized()
        up = d * math.cos(bend) + pole * math.sin(bend)
        low = (d * n - up * a).normalized()
    axis = (elbow - shoulder).normalized()
    upper = (chest @ axis).rotation_difference(up) @ chest
    lower = (upper @ axis).rotation_difference(low) @ upper
    held = lower @ rest["Socket_Hand_L"] @ V((0, 1, 0))
    hand = held.rotation_difference(along if held.dot(along) > 0 else -along) @ lower
    for n, w, parent in (("ArmUpper_L", upper, chest), ("ArmLower_L", lower, upper), ("Hand_L", hand, lower)):
        out[n] = out[n].slerp(rest[n].inverted() @ parent.inverted() @ w @ rest[n], share)
    return (goal - root).length - a - c - fist       # above zero he cannot reach it


def solve(rig, ps, scarf_phase=None):
    """Turn one pose into {bone: local quaternion}."""
    rest = {b.name: b.matrix_local.to_quaternion() for b in rig.data.bones}
    axis = {b.name: (b.tail_local - b.head_local).normalized() for b in rig.data.bones}
    world = {}                                       # model-space turn away from rest
    hips, chest = turn(ps["hips"]), turn(ps["chest"])
    plain = {"Hips": hips, "Chest": chest, "Head": turn(ps["head"]),
             "Abdomen1": turn(ps["abdomen"]), "Abdomen2": turn([a * .6 for a in ps["abdomen"]])}
    aim, sole = {}, {}
    for side, s in (("_L", 1), ("_R", -1)):
        for key, (up, low) in LIMBS.items():
            dirs = ps.get(key + side, ps[key])
            base = Quaternion() if key + side in ps["world"] else hips if key == "leg" else hips @ chest
            aim[up + side], aim[low + side] = (base @ point(d, s) for d in dirs)
        plain["Lid" + side] = Quaternion(V((1, 0, 0)), math.radians(ps["lid"]))
        plain["Foot" + side] = Quaternion(V((1, 0, 0)), math.radians(ps["foot"]))
        flat = ps.get("flat" + side, ps["flat"])
        if flat is not None:
            sole["Foot" + side] = turn((flat, 0, 0))
        for i in range(1, 5):
            d = V(ps["scarf"]).normalized()
            d = V((d.x + s * .10, d.y, d.z))         # authoring +Y trails behind him
            if scarf_phase is not None:
                k = scarf_phase - i * 1.1 + (s < 0) * .8
                d += V((.10 * math.sin(k) * i / 2, 0, .16 * math.sin(k + .6) * i / 2))
            aim[f"Scarf{i}{side}"] = off_back(d.normalized(), hips @ chest)
    out = {}
    for b in rig.data.bones:
        n, parent = b.name, world.get(b.parent.name, Quaternion()) if b.parent else Quaternion()
        if n in sole:
            w = sole[n]
        elif n in aim:
            w = (parent @ axis[n]).rotation_difference(aim[n]) @ parent
        else:
            w = parent @ plain.get(n, Quaternion())
        if n == "Hand_R" and "grip" in ps:
            w = gripped(rest["Socket_Hand_R"], w, point(ps["grip"], -1), ps.get("barrel"))
        world[n] = w
        out[n] = rest[n].inverted() @ parent.inverted() @ w @ rest[n]
    return out


def wing_turns(rig, ps, beat):
    """Flap and feather on top of a pose. beat is in cycles; None stroke folds the wings."""
    out = {}
    for side, s in (("_L", 1), ("_R", -1)):
        bone = rig.data.bones["Wing" + side]
        rest, d = bone.matrix_local.to_quaternion(), (bone.tail_local - bone.head_local).normalized()
        if ps["stroke"] is None:
            w = d.rotation_difference(V((s * .34, .62, -.70)).normalized())
        else:
            mid, amp = ps["stroke"]
            a = math.radians(mid + amp * math.cos(math.tau * beat))
            sweep = Quaternion(V((0, 0, 1)), s * math.radians(ps["sweep"]))
            t = math.radians(ps["plane"])           # lean the upstroke back, clear of the helmet
            w = sweep @ Quaternion(V((0, -math.cos(t), math.sin(t))), s * a) @ \
                Quaternion(d, -s * math.radians(22) * math.sin(math.tau * beat))
        out["Wing" + side] = rest.inverted() @ w @ rest
    return out


def apply(rig, turns, lift=0.0):
    for b in rig.pose.bones:
        b.rotation_quaternion = turns.get(b.name, Quaternion())
    hips = rig.pose.bones["Hips"]
    hips.location = (0, lift, 0)                     # Hips bone Y is up


def walk_speed(name, size):
    """Units per second at which the boots on the floor stand still, at normal playback speed."""
    stride, _, duty = P[name]["gait"]
    return stride * size / (duty * STEP)


def stepping(rig, ps, cycle):
    """Fill in the legs and arm swing of a walking pose. cycle counts pairs of steps."""
    if "gait" not in ps:
        return ps
    stride, high, duty = ps["gait"]
    size, out = rig["body_length"], dict(ps)
    bones, sway = rig.data.bones, math.cos(math.tau * cycle)
    out["hips"] = (ps["hips"][0], 6 * sway, 0)
    pelvis, lean = bones["Hips"].head_local, turn(out["hips"])
    for side, s, off in (("_L", 1, 0), ("_R", -1, .5)):
        u = (cycle + off) % 1
        if u < duty:                                 # on the floor, drifting back at walking speed
            k = u / duty
            ahead, up, tilt = .5 - k, 0, -14 * max(0, 1 - k / .15) + 34 * max(0, (k - .7) / .3) ** 2
        else:
            k = (u - duty) / (1 - duty)
            ahead, up = k * k * (3 - 2 * k) - .5, math.sin(math.pi * k)
            tilt = 34 * (1 - k) ** 2 - 14 * k * k
        hip, knee, ankle = (bones[n + side].head_local for n in ("LegUpper", "LegLower", "Foot"))
        sole = min(c[2] for c in rig["boot" + side])
        toe = ankle.y - min(c[1] for c in rig["boot" + side])
        heel = max(c[1] for c in rig["boot" + side]) - ankle.y
        rise = math.sin(math.radians(abs(tilt))) * (toe if tilt > 0 else heel)
        a, b = (knee - hip).length, (ankle - knee).length
        hip = pelvis + lean @ (hip - pelvis)         # where the leaning pelvis carries the joint
        ground = floor(rig) + ankle.z - sole
        # Bend the knees enough that a flat boot is always within reach. `sample` lowers the hips to match.
        ground += max(0, hip.z - ground - math.sqrt((.985 * (a + b)) ** 2 - (.35 * stride * size) ** 2))
        at = V((ankle.x * .75, ankle.y - ahead * stride * size, ground + up * high * size + rise))
        d = at - hip
        n = min(d.length, (a + b) * .995)
        d.normalize()
        bend = math.acos(max(-1, min(1, (a * a + n * n - b * b) / (2 * a * n))))
        front = (V((s * .12, -1, 0)) - d * d.dot(V((s * .12, -1, 0)))).normalized()
        thigh = d * math.cos(bend) + front * math.sin(bend)
        shin = (hip + d * n - hip - thigh * a).normalized()
        out["leg" + side] = tuple((v.x * s, -v.y, v.z) for v in (thigh, shin))
        out["flat" + side] = tilt
        w = -ps["swing"] * math.cos(math.tau * (cycle + off))      # arms swing against the legs
        (x, y, z), (x2, y2, z2) = ps["arm"]
        out["arm" + side] = ((x, y + w, z), (x2, y2 + w * .6, z2))
    out["world"] = (*ps["world"], "leg_L", "leg_R")
    out["chest"] = (ps["chest"][0], -10 * sway, 0)
    out["head"] = (ps["head"][0], 4 * sway, 0)
    return out


def sample(rig, clip, t):
    """Every bone for clip time t, and the hover bob as a fraction of body length."""
    loops, keys = CLIPS[clip]
    end = keys[-1][0]
    i = max(i for i, k in enumerate(keys) if k[0] <= t + 1e-6)
    a, b = keys[i], keys[min(i + 1, len(keys) - 1)]
    k = 0 if a is b else (t - a[0]) / (b[0] - a[0])
    k = 1 - (1 - k) ** 2 if b[1].endswith(("_hit", "brake", "hurt")) else k * k * (3 - 2 * k)
    wave = math.tau * 2 * t / (end if loops else 1)
    step = (t - end if clip in ENDS_ON_STEP else t) / STEP
    pa, pb = stepping(rig, P[a[1]], step), stepping(rig, P[b[1]], step)
    qa, qb = solve(rig, pa, wave), solve(rig, pb, wave)
    qa.update(wing_turns(rig, pa, t * WINGBEAT))
    qb.update(wing_turns(rig, pb, t * WINGBEAT))
    breathe = math.sin(math.tau * t / end) if loops else 0
    out = {n: qa[n].slerp(qb[n], k) for n in qa}
    both = [(ps["second"], w) for ps, w in ((pa, 1 - k), (pb, k)) if ps.get("second") is not None and w > 0]
    if both:                                         # two hands on one weapon
        share = sum(w for _, w in both)
        second_hand(rig, out, sum(at * w for at, w in both) / share, share)
    if clip in PLANTED:
        return out, 0
    firm = ramp(GROUNDED[clip], t) if clip in GROUNDED else 0
    lift = 0.018 * breathe * (1 - firm)
    if firm:
        lift += firm * (floor(rig) - lowest_boot(rig, out)) / rig["body_length"]
    return out, lift


def ramp(keys, t):
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, a), (t1, b) in zip(keys, keys[1:]):
        if t <= t1:
            return a + (b - a) * (t - t0) / (t1 - t0)
    return keys[-1][1]


def lowest_boot(rig, turns):
    """Height of the lowest sole with the hips at rest height."""
    low = 9
    for side in ("_L", "_R"):
        m = Matrix.Identity(4)
        for b in reversed([rig.data.bones["Foot" + side], *rig.data.bones["Foot" + side].parent_recursive]):
            rel = b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local
            m = m @ rel @ turns[b.name].to_matrix().to_4x4()
        m = m @ rig.data.bones["Foot" + side].matrix_local.inverted()
        low = min(low, *((m @ V(c)).z for c in rig["boot" + side]))
    return low


def floor(rig):
    """Floor height under PlayerRoot: where his soles are when he stands."""
    if "floor" not in rig:
        rig["floor"] = lowest_boot(rig, {**{b.name: Quaternion() for b in rig.data.bones}, **solve(rig, P["stand"])})
    return rig["floor"]


def bake(rig, clip, size):
    """Key every bone at FPS. size is the preset's body length."""
    import bpy
    end = CLIPS[clip][1][-1][0]
    rig.animation_data_create()
    act = bpy.data.actions.new(clip)
    act.use_fake_user = True
    rig.animation_data.action = act
    prev = {}
    for f in range(round(end * FPS) + 1):
        turns, lift = sample(rig, clip, f / FPS)
        for n, q in turns.items():
            if n in prev and prev[n].dot(q) < 0:
                q.negate()
            prev[n] = q
        apply(rig, turns, lift * size)
        for b in rig.pose.bones:
            b.keyframe_insert("rotation_quaternion", frame=f)
        rig.pose.bones["Hips"].keyframe_insert("location", frame=f)
    return act
