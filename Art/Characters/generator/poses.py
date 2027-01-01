"""Original poses and clips, written as directions so one set fits every preset.

Limb directions are (out, forward, up): arms relative to the chest, legs to the
hips, wings to the chest. Limbs listed in `world` aim in the heading frame instead,
so a strike lands dead ahead whatever the torso does. `_L`/`_R` keys override the symmetric one. Turns are
(pitch forward, yaw left, bank right) in degrees. Root never moves: gameplay
owns translation, heading and the real flight path.
"""
import math

from mathutils import Matrix, Quaternion, Vector

V = Vector
FPS = 60
WINGBEAT = 12            # visible flaps per second. Divides FPS, so loops close.
LIMBS = {"arm": ("ArmUpper", "ArmLower"), "mid": ("MidArmUpper", "MidArmLower"), "leg": ("LegUpper", "LegLower")}

BASE = dict(hips=(0, 0, 0), chest=(0, 0, 0), head=(0, 0, 0), abdomen=(0, 0, 0), lid=0, foot=35,
            arm=((.62, .20, -.76), (.05, .92, .10)), mid=((.75, .45, -.45), (-.35, .9, .1)),
            leg=((.28, .50, -.82), (.08, -.62, -.78)), stroke=(0, 48), plane=35, sweep=0, world=(), scarf=(0, .50, -.60))


def pose(base=BASE, **kw):
    return {**base, **kw}


P = {}
P["hover"] = pose(hips=(6, 0, 0), head=(-4, 0, 0))
P["stand"] = pose(arm=((.45, .05, -.9), (.15, .45, -.85)), leg=((.16, .05, -.98), (.05, -.05, -1)), foot=0,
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
P["land"] = pose(hips=(34, 0, 0), chest=(8, 0, 0), head=(-26, 0, 0), lid=12, foot=5,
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
                        arm=((.22, .97, -.05), (-.05, 1, .06)), mid=((.30, .92, .1), (.0, .96, .28)),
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

# clip: (loops, [(seconds, pose)]). Hit frames are the keys named *_hit.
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
    "Hurt": (False, [(0, "hover"), (.08, "hurt"), (.30, "hurt"), (.70, "hover")]),
}


def turn(t):
    """(pitch forward, yaw left, bank right) as a rotation in authoring space."""
    x, y, z = (math.radians(a) for a in t)
    return (Matrix.Rotation(y, 3, "Z") @ Matrix.Rotation(-z, 3, "Y") @ Matrix.Rotation(x, 3, "X")).to_quaternion()


def point(d, s):
    return V((d[0] * s, -d[1], d[2])).normalized()


def solve(rig, ps, scarf_phase=None):
    """Turn one pose into {bone: local quaternion}."""
    rest = {b.name: b.matrix_local.to_quaternion() for b in rig.data.bones}
    axis = {b.name: (b.tail_local - b.head_local).normalized() for b in rig.data.bones}
    world = {}                                       # model-space turn away from rest
    hips, chest = turn(ps["hips"]), turn(ps["chest"])
    plain = {"Hips": hips, "Chest": chest, "Head": turn(ps["head"]),
             "Abdomen1": turn(ps["abdomen"]), "Abdomen2": turn([a * .6 for a in ps["abdomen"]])}
    aim = {}
    for side, s in (("_L", 1), ("_R", -1)):
        for key, (up, low) in LIMBS.items():
            dirs = ps.get(key + side, ps[key])
            base = Quaternion() if key + side in ps["world"] else hips if key == "leg" else hips @ chest
            aim[up + side], aim[low + side] = (base @ point(d, s) for d in dirs)
        plain["Lid" + side] = Quaternion(V((1, 0, 0)), math.radians(ps["lid"]))
        plain["Foot" + side] = Quaternion(V((1, 0, 0)), math.radians(ps["foot"]))
        for i in range(1, 5):
            d = V(ps["scarf"]).normalized()
            d = V((d.x + s * .10, d.y, d.z))         # authoring +Y trails behind him
            if scarf_phase is not None:
                k = scarf_phase - i * 1.1 + (s < 0) * .8
                d += V((.10 * math.sin(k) * i / 2, 0, .16 * math.sin(k + .6) * i / 2))
            aim[f"Scarf{i}{side}"] = d.normalized()
    out = {}
    for b in rig.data.bones:
        n, parent = b.name, world.get(b.parent.name, Quaternion()) if b.parent else Quaternion()
        if n in aim:
            w = (parent @ axis[n]).rotation_difference(aim[n]) @ parent
        else:
            w = parent @ plain.get(n, Quaternion())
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


def sample(rig, clip, t):
    """Every bone for clip time t, and the hover bob as a fraction of body length."""
    loops, keys = CLIPS[clip]
    end = keys[-1][0]
    i = max(i for i, k in enumerate(keys) if k[0] <= t + 1e-6)
    a, b = keys[i], keys[min(i + 1, len(keys) - 1)]
    k = 0 if a is b else (t - a[0]) / (b[0] - a[0])
    k = 1 - (1 - k) ** 2 if b[1].endswith(("_hit", "brake", "hurt")) else k * k * (3 - 2 * k)
    wave = math.tau * 2 * t / (end if loops else 1)
    pa, pb = P[a[1]], P[b[1]]
    qa, qb = solve(rig, pa, wave), solve(rig, pb, wave)
    qa.update(wing_turns(rig, pa, t * WINGBEAT))
    qb.update(wing_turns(rig, pb, t * WINGBEAT))
    breathe = math.sin(math.tau * t / end) if loops else 0
    return {n: qa[n].slerp(qb[n], k) for n in qa}, 0.018 * breathe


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
