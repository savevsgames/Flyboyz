"""Evil Mantis's skeleton, poses and clips. mantis.py builds the meshes on them.

A pose gives most parts a direction as he faces -Y: where the coxa, femur, thigh and so on point, whatever his body
does. The fight drives these clips by its own clock, so each has the length of its beat in MantisDuel.cs.
"""
import math

from mathutils import Euler, Matrix, Quaternion, Vector

V = Vector
FPS = 60
SCALE = 0.75                 # of the design, which stands 2.6 high. The kid is 1 unit.
ORIGIN = V((0, -.05, 1.92))  # the fight's own point, in the design's units

# ------------------------------------------------------------------ skeleton, in the design's units
HIP, WAIST, CHEST, COLLAR, NECK = (V(q) for q in ((0, .06, 1.22), (0, .02, 1.46), (0, -.05, 1.84), (0, -.05, 2.12), (0, -.09, 2.30)))
COXA, FEMUR, TIBIA, THIGH, SHIN = .52, .70, .60, .72, .74
ELBOW = .045                                         # the femur starts this far past the coxa
ABDOMEN = [HIP + V(q) for q in ((0, .06, -.02), (0, .30, -.10), (0, .62, -.30), (0, .92, -.58), (0, 1.10, -.86))]
HEAD = NECK + V((0, -.03, .10))
SIDES = ((1, "_L"), (-1, "_R"))
PANELS = {"F_L": 22, "F_R": -22, "S_L": 80, "S_R": -80, "B_L": 142, "B_R": -142}     # degrees round from the front
PANEL = .80
TAILS = {"A": (-.10, 1.15), "B": (.02, .95)}
LINKS = 3
TAIL_DIR = V((-.25, .25, -.93)).normalized()
KNOT = HIP + V((-.13, -.155, .05))
BONES = {}


def bone(name, parent, at, d, ref, n):
    """ref is a second direction fixed to the part, so a pose can say which way a flat part faces."""
    d = V(d).normalized()
    ref = V(ref)
    BONES[name] = (parent, V(at), d, n, (ref - d * ref.dot(d)).normalized())


UP, FRONT = V((0, 0, 1)), V((0, -1, 0))
bone("Root", None, ORIGIN, (0, 1, 0), UP, .1)
bone("Hips", "Root", HIP, UP, FRONT, .2)
bone("Chest", "Hips", WAIST, UP, FRONT, .5)
bone("Neck", "Chest", COLLAR, UP, FRONT, .16)
bone("Head", "Neck", HEAD, UP, FRONT, .3)
for _i in range(3):
    _a, _b = ABDOMEN[_i + 1 if _i else 0], ABDOMEN[_i + 2]
    bone(f"Abdomen{_i + 1}", f"Abdomen{_i}" if _i else "Hips", _a, _b - _a, UP, (_b - _a).length)
for _s, _n in SIDES:
    _x = V((_s, 0, 0))
    _sh = CHEST.lerp(COLLAR, .42) + V((_s * .165, -.035, 0))
    bone("Coxa" + _n, "Chest", _sh, _x, -UP, COXA)
    bone("Femur" + _n, "Coxa" + _n, _sh + _x * COXA, _x, -UP, FEMUR)
    bone("Tibia" + _n, "Femur" + _n, _sh + _x * (COXA + ELBOW + FEMUR), _x, -UP, TIBIA)
    _hip = HIP + V((_s * .085, 0, -.03))
    bone("Thigh" + _n, "Hips", _hip, -UP, FRONT, THIGH)
    bone("Shin" + _n, "Thigh" + _n, _hip - UP * THIGH, -UP, FRONT, SHIN)
    bone("Foot" + _n, "Shin" + _n, _hip - UP * (THIGH + SHIN), FRONT, UP, .30)
    bone("Antenna" + _n, "Head", HEAD + V((_s * .055, -.14, .16)), (_s * .35, -.35, .85), FRONT, .45)
    _back = CHEST + V((_s * .035, .115, .03))
    bone("Cover" + _n, "Chest", _back, ABDOMEN[3] + V((_s * .05, .05, .10)) - _back, (0, .6, .8), 1.2)
    bone("Wing" + _n, "Chest", _back + V((0, -.01, -.05)), (_s * .93, .30, .20), UP, 1.2)
for _n, _a in PANELS.items():
    _r = V((math.sin(math.radians(_a)), -math.cos(math.radians(_a)), 0))
    _at = HIP + V((_r.x * .165, _r.y * .145, .02))
    bone("Robe" + _n, "Hips", _at, -UP, _r, PANEL * .5)
    bone("Hem" + _n, "Robe" + _n, _at - UP * PANEL * .5, -UP, _r, PANEL * .5)
for _n, (_x, _l) in TAILS.items():
    for _i in range(LINKS):
        bone(f"Sash{_n}{_i + 1}", f"Sash{_n}{_i}" if _i else "Hips", KNOT + V((_x * .3, 0, 0)) + TAIL_DIR * _l * _i / LINKS, TAIL_DIR, FRONT, _l / LINKS)


# ------------------------------------------------------------------ poses
def arm(coxa, femur, inner, angle):
    """angle is how far the tibia stands open: 0 folded on the femur, 180 straight. inner is the side with the spines."""
    return coxa, femur, inner, angle


def leg(thigh, shin, toe):
    return thigh, shin, toe


GUARD_L = arm((.45, -.80, -.30), (.14, -.62, .75), (-.1, -.9, -.5), 66)
GUARD_R = arm((-.62, -.45, -.62), (-.12, -.45, .88), (.2, -1, -.2), 42)
BACK_R = arm((-.72, .30, -.62), (-.22, -.30, .93), (.2, -1, -.1), 34)
BACK_L = arm((.72, .30, -.62), (.22, -.30, .93), (-.2, -1, -.1), 34)
TUCKED = leg((.22, -.86, -.30), (.02, .50, -.86), (0, -.30, -.95))
TRAIL = leg((-.20, .22, -.95), (-.08, .74, -.66), (0, .35, -.94))
BASE = dict(at=(0, 0, 0), hips=(10, 0, 8), chest=(2, 0, 6), head=(6, 0, 0), arm_L=GUARD_L, arm_R=GUARD_R, leg_L=TUCKED, leg_R=TRAIL,
            abdomen=(0, 0, 0), open=1, wind=(0, .55, -.60), flare=14)


def pose(base=BASE, **kw):
    unknown = set(kw) - set(BASE) - {"feet"}
    if unknown:
        raise ValueError(f"unknown pose keys {sorted(unknown)}")
    return {**base, **kw}


P = {"hover": pose()}
P["wind"] = pose(hips=(-4, 0, 22), chest=(-6, 0, 30), head=(4, 0, -4), at=(0, .12, .04),
                 arm_L=arm((.66, .42, .62), (.20, .22, .96), (-.1, -1, .2), 52), arm_R=arm((-.45, -.80, -.38), (-.05, -.66, .74), (.1, -.9, -.5), 50),
                 leg_L=leg((.18, -.95, -.05), (.02, .40, -.92), (0, -.45, -.89)))
LUNGE = dict(leg_L=leg((.22, -.90, -.20), (.05, .05, -1), (0, -.75, -.66)), leg_R=leg((-.14, .70, -.70), (-.06, .86, -.50), (0, .70, -.72)),
             wind=(0, .95, -.15), flare=24)
P["swing"] = pose(hips=(30, 0, -14), chest=(8, 0, -26), head=(-4, 0, 6), at=(0, -.14, -.06),
                  arm_L=arm((-.02, -.98, .12), (-.16, -.98, .02), (-.1, 0, -1), 152), arm_R=BACK_R, **LUNGE)
P["swing_past"] = pose(P["swing"], hips=(34, 0, -24), chest=(12, 0, -38), at=(0, -.10, -.10),
                       arm_L=arm((-.30, -.86, -.34), (-.62, -.62, -.48), (-.3, .3, -.9), 140))
P["long_wind"] = pose(hips=(-8, 0, 34), chest=(-8, 0, 44), head=(6, 0, -6), at=(0, .18, .02),
                      arm_L=arm((.72, .66, .18), (.62, .76, .14), (-.7, .6, 0), 118), arm_R=arm((-.30, -.90, -.25), (.10, -.72, .68), (.1, -.9, -.5), 58))
P["long"] = pose(P["swing"], hips=(38, 0, -20), chest=(8, 0, -30), at=(0, -.22, -.08), arm_L=arm((.02, -1, .05), (-.05, -1, .0), (-1, 0, -.15), 166))
P["second_wind"] = pose(hips=(-2, 0, -26), chest=(-4, 0, -40), head=(4, 0, 6), at=(0, .10, .04),
                        arm_L=arm((.34, -.60, -.72), (-.20, -.70, .66), (-.1, -.9, -.5), 60), arm_R=arm((-.72, .56, .42), (-.44, .50, .74), (.2, -1, .2), 70))
P["second"] = pose(P["long"], hips=(36, 0, 18), chest=(8, 0, 30), head=(-4, 0, -6), arm_L=BACK_L, arm_R=arm((.02, -1, .10), (.12, -.98, .02), (.1, 0, -1), 158))
P["exposed"] = pose(hips=(-4, 0, -6), chest=(-10, 0, -10), head=(16, 8, 10), at=(0, .06, -.06),
                    arm_L=arm((.74, -.44, -.50), (.62, -.42, -.66), (-.4, -.5, -.8), 156), arm_R=arm((-.86, .10, -.50), (-.66, -.20, -.72), (.4, -.6, -.7), 150),
                    leg_L=leg((.26, -.50, -.83), (.06, .46, -.88), (0, -.1, -1)))
P["thrown_open"] = pose(hips=(-18, 0, 6), chest=(-20, 4, 0), head=(-14, 14, 12), at=(0, .20, .02),
                        arm_L=arm((.76, .36, .54), (.60, .46, .66), (.3, -.9, -.3), 150), arm_R=arm((-.80, .30, .52), (-.82, .34, .46), (-.2, -.9, -.4), 160),
                        leg_L=leg((.30, -.72, -.62), (.10, -.30, -.95), (0, -.7, -.7)), leg_R=leg((-.30, -.40, -.86), (-.10, .10, -.99), (0, -.5, -.86)), wind=(0, -.5, -.8))
P["reel"] = pose(P["thrown_open"], hips=(-10, 0, -8), chest=(-14, -4, -8), head=(6, -14, -10), at=(0, .14, -.06),
                 arm_L=arm((.82, .10, .10), (.72, .10, .30), (0, -.9, -.4), 140), arm_R=arm((-.84, .12, -.10), (-.76, .05, .20), (0, -.9, -.4), 146))
P["kick"] = pose(hips=(-34, 0, 10), chest=(8, 0, 12), head=(14, 0, 0), at=(0, .06, .04),
                 leg_R=leg((-.06, -.98, .16), (-.02, -.99, .10), (0, -.35, .94)), leg_L=leg((.20, -.10, -.97), (.05, .80, -.60), (0, -.1, -1)),
                 arm_L=arm((.80, -.34, -.10), (.50, -.45, .74), (-.3, -.9, 0), 70), arm_R=arm((-.84, .30, .10), (-.70, .20, .66), (.4, -.9, 0), 78), wind=(0, .7, -.5))
P["chamber"] = pose(P["kick"], hips=(-16, 0, 6), leg_R=leg((-.10, -.94, .30), (-.02, .55, -.83), (0, -.35, -.94)))
P["fall_back"] = pose(hips=(-14, 0, 8), chest=(4, 0, 6), head=(10, 0, 0), leg_L=leg((.22, -.80, -.55), (.04, -.10, -.99), (0, -.75, -.66)),
                      leg_R=leg((-.20, -.45, -.87), (-.04, -.05, -1), (0, -.60, -.80)), wind=(0, -.9, -.35), flare=20)
P["eye_hit"] = pose(hips=(14, 0, -20), chest=(20, 0, -18), head=(28, -16, -26), at=(0, .16, -.06),
                    arm_L=arm((.62, -.30, -.72), (.30, -.55, .78), (-.3, -.9, -.2), 50), arm_R=arm((-.42, -.78, .46), (.34, -.16, .93), (.3, .9, 0), 34),
                    leg_L=leg((.20, -.90, -.38), (.02, .70, -.70), (0, .1, -1)), leg_R=leg((-.20, -.60, -.77), (-.04, .70, -.70), (0, .1, -1)))
P["flee"] = pose(hips=(58, 0, 0), chest=(8, 0, 0), head=(4, 0, 0), leg_L=leg((.10, .84, -.52), (.04, .95, -.30), (0, .90, -.42)),
                 leg_R=leg((-.10, .70, -.70), (-.04, .95, -.32), (0, .90, -.42)), arm_L=arm((.40, -.60, -.70), (.16, -.66, .73), (-.1, -.9, -.5), 30),
                 arm_R=arm((-.40, -.60, -.70), (-.16, -.66, .73), (.1, -.9, -.5), 30), wind=(0, 1, .05), flare=30)
P["stand"] = pose(at=(0, 0, 0), hips=(2, 0, 20), chest=(0, 0, 4), head=(5, 0, 0), open=0, wind=(-.20, .30, -.93), flare=12,
                  arm_L=arm((.44, -.50, -.80), (-.06, -.52, .85), (-.15, -1, -.1), 32), arm_R=arm((-.44, -.50, -.80), (.06, -.52, .85), (.15, -1, -.1), 32),
                  feet=(((.30, -.30, .05), (.45, -.9, 0)), ((-.32, .18, .05), (-.75, -.66, 0))))

# clip: (loops, [(seconds, pose)]). Lengths are the beats of MantisDuel.cs.
CLIPS = {
    "Hover": (True, [(0, "hover"), (1.6, "hover")]),
    "Stand": (True, [(0, "stand"), (2.4, "stand")]),
    "Swing": (False, [(0, "hover"), (.45, "wind"), (.90, "wind"), (1.05, "swing")]),
    "Exposed": (False, [(0, "swing"), (.12, "swing_past"), (.40, "exposed"), (.95, "exposed"), (1.15, "hover")]),
    "LongSwing": (False, [(0, "hover"), (.50, "long_wind"), (.88, "long_wind"), (1.05, "long")]),
    "SecondSwing": (False, [(0, "long"), (.16, "swing_past"), (.65, "second_wind"), (1.22, "second_wind"), (1.4, "second")]),
    "Redirected": (False, [(0, "swing"), (.14, "thrown_open"), (.70, "thrown_open"), (1.15, "reel"), (1.80, "reel"), (2.2, "hover")]),
    "Counter": (False, [(0, "chamber"), (.12, "kick"), (.30, "kick"), (.50, "chamber"), (.85, "hover")]),
    "Recover": (False, [(0, "swing"), (.14, "swing_past"), (.7, "hover")]),
    "FallBack": (True, [(0, "fall_back"), (.8, "fall_back")]),
    "Flee": (False, [(0, "hover"), (.10, "eye_hit"), (.42, "eye_hit"), (.62, "flee"), (1.25, "flee")]),
}
FAST = {"swing", "long", "second", "kick", "thrown_open", "eye_hit"}     # these arrive at full speed
WINGBEAT = 10                                        # per second, so loops of whole tenths close


def turned(name, d, ref):
    """Rotation from rest that points a part along d with its second direction toward ref."""
    _, _, d0, _, r0 = BONES[name]

    def axes(d, r):
        d = V(d).normalized()
        r = V(r) - d * V(r).dot(d)
        r = r.normalized() if r.length > 1e-3 else d.orthogonal().normalized()
        return Matrix((d, r, d.cross(r))).transposed()
    return axes(d, ref) @ axes(d0, r0).transposed()


def euler(e):
    return Euler([math.radians(a) for a in e]).to_matrix()


def two_links(hip, foot, a, b, bend):
    """Directions of two links that reach from hip to foot."""
    d = foot - hip
    n, r = d.normalized(), min(d.length, (a + b) * .999)
    x = (a * a - b * b + r * r) / (2 * r)
    bend = (V(bend) - n * V(bend).dot(n)).normalized()
    knee = n * x + bend * math.sqrt(max(0, a * a - x * x))
    return knee, n * r - knee


def solve(ps):
    """Each bone's rotation from rest in his own space, and how far the hips moved."""
    r = {"Root": Matrix.Identity(3)}
    r["Hips"] = euler(ps["hips"])
    r["Chest"] = r["Hips"] @ euler(ps["chest"])
    r["Head"] = euler(ps["head"])
    r["Neck"] = r["Chest"].to_quaternion().slerp(r["Head"].to_quaternion(), .5).to_matrix()
    at = V(ps["at"])
    thighs = []
    for i, (s, side) in enumerate(SIDES):
        coxa, femur, inner, angle = ps["arm" + side]
        r["Coxa" + side] = turned("Coxa" + side, coxa, inner)
        r["Femur" + side] = turned("Femur" + side, femur, inner)
        # The tibia swings about the hinge, from straight on to folded against the spines.
        f = V(femur).normalized()
        inn = (V(inner) - f * V(inner).dot(f)).normalized()
        a = math.radians(angle)
        r["Tibia" + side] = turned("Tibia" + side, -f * math.cos(a) + inn * math.sin(a), -inn * math.cos(a) - f * math.sin(a))
        if "feet" in ps:
            foot, toe = ps["feet"][i]
            hip = HIP + at + r["Hips"] @ (BONES["Thigh" + side][1] - HIP)
            thigh, shin = two_links(hip, V(foot), THIGH, SHIN, V(toe) + V((0, 0, .5)))
        else:
            thigh, shin, toe = (V(q).normalized() for q in ps["leg" + side])
        bend = V(thigh).normalized() - V(shin).normalized()
        bend = bend if bend.length > .12 else FRONT
        r["Thigh" + side] = turned("Thigh" + side, thigh, bend)
        r["Shin" + side] = turned("Shin" + side, shin, bend)
        r["Foot" + side] = turned("Foot" + side, toe, UP if abs(V(toe).normalized().z) < .9 else -V(shin) + FRONT)
        r["Antenna" + side] = r["Head"]
        thighs.append((s, V(thigh).normalized()))
        k = ps["open"]
        folded = r["Chest"] @ BONES["Cover" + side][2]
        spread = r["Chest"] @ V((s * .80, .46, .40)).normalized()
        normal = (r["Chest"] @ V((-s * .30, .30, .90))) * k + (r["Chest"] @ BONES["Cover" + side][4]) * (1 - k)
        r["Cover" + side] = turned("Cover" + side, folded.lerp(spread, k), normal)
        r["Wing" + side] = r["Chest"]
    for i, a in enumerate(ps["abdomen"]):
        # It hangs by itself and follows his hips only in part, so it never stands straight up behind him.
        r[f"Abdomen{i + 1}"] = Quaternion().slerp(r["Hips"].to_quaternion(), .75 - .15 * i).to_matrix() @ euler((a, 0, 0))
    wind = V(ps["wind"])
    for name in PANELS:
        out = r["Hips"] @ BONES["Robe" + name][4]
        prone = max(0.0, min(1.0, (ps["hips"][0] - 40) / 15))      # flying flat out, the robe streams along his body
        down = (-UP).lerp(r["Hips"] @ -UP, prone).normalized()
        out = (out - down * out.dot(down)).normalized()
        lift = math.radians(ps["flare"]) * .5 + max(0, wind.dot(out)) * .7 * (1 - prone)
        for s, thigh in thighs:
            if prone < .5 and BONES["Robe" + name][1].x * s > 0:    # the cloth rides on the leg under it
                lift = max(lift, math.atan2(max(0, thigh.dot(out)), max(.05, -thigh.z)) + .20)
        lift = min(lift, 1.45)
        hang = lambda a: out * math.sin(a) + down * math.cos(a)
        r["Robe" + name] = turned("Robe" + name, hang(lift), out * math.cos(lift) - down * math.sin(lift))
        low = lift * .55
        r["Hem" + name] = turned("Hem" + name, hang(low), out * math.cos(low) - down * math.sin(low))
    return r, at


def flowing(r, ps_wind, t):
    """Sash, antennae and wings keep moving by themselves."""
    for k, name in enumerate(TAILS):
        for i in range(LINKS):
            w = math.tau * 1.25 * t - i * 1.1 + k * 1.9
            d = (V(ps_wind) + V((-.75 + .25 * k, -.10, .10 - .30 * k))).normalized() + V((.16 * math.sin(w), .05 * math.cos(w), .14 * math.sin(w + .8))) * (.5 + .4 * i)
            r[f"Sash{name}{i + 1}"] = turned(f"Sash{name}{i + 1}", d, V((.2 * math.sin(w + 1), -1, .3)))


def at_time(clip, t):
    """Rotations relative to the parent at rest, the hips' offset and how far the wings are open."""
    if clip is None:
        return {n: Quaternion() for n in BONES}, V((0, 0, 0)), 1.0
    loop, keys = CLIPS[clip]
    i = max([k for k, key in enumerate(keys[:-1]) if key[0] <= t + 1e-6], default=0)
    (t0, a), (t1, b) = keys[i], keys[i + 1]
    k = max(0.0, min(1.0, (t - t0) / (t1 - t0)))
    k = k ** 2.2 if b in FAST else k * k * (3 - 2 * k)
    (ra, pa), (rb, pb) = solve(P[a]), solve(P[b])
    wind = V(P[a]["wind"]).lerp(V(P[b]["wind"]), k)
    flowing(ra, wind, t)
    flowing(rb, wind, t)
    out = {}
    for n, (parent, *_) in BONES.items():
        local = lambda r: (r[parent].transposed() @ r[n] if parent else r[n]).to_quaternion()
        out[n] = local(ra).slerp(local(rb), k)
    opened = P[a]["open"] * (1 - k) + P[b]["open"] * k
    beat = math.sin(math.tau * WINGBEAT * t) * opened
    for s, side in SIDES:
        wave = math.sin(math.tau * 1.25 * t + s)
        out["Antenna" + side] = out["Antenna" + side] @ Euler((.10 * wave, .06 * wave * s, 0)).to_quaternion()
        out["Wing" + side] = out["Wing" + side] @ Euler((0, -s * (.18 + .62 * beat) * opened, s * 1.1 * (opened - 1))).to_quaternion()
        out["Cover" + side] = out["Cover" + side] @ Euler((0, -s * .07 * beat, 0)).to_quaternion()
    bob = V((0, 0, .045 * math.sin(math.tau * 1.25 * t))) * opened
    return out, pa.lerp(pb, k) + bob, opened


def pose_rig(rig, clip, t):
    import bpy
    turns, at, opened = at_time(clip, t)
    for b in rig.pose.bones:
        rest = b.bone.matrix_local.to_quaternion()   # both are turns in his own space, so the bone's axes come in here
        b.rotation_mode = "QUATERNION"
        b.rotation_quaternion = rest.inverted() @ turns[b.name] @ rest
        b.location = rest.inverted() @ (at * SCALE) if b.name == "Hips" else (0, 0, 0)
        small = max(.02, opened)                     # folded wings lie hidden under their covers
        b.scale = (small,) * 3 if b.name.startswith("Wing") else (1, 1, 1)
    bpy.context.view_layer.update()


def bake(rig, clip):
    import bpy
    rig.animation_data_create()
    act = bpy.data.actions.new(clip)
    act.use_fake_user = True
    rig.animation_data.action = act
    before = {}
    for f in range(round(CLIPS[clip][1][-1][0] * FPS) + 1):
        pose_rig(rig, clip, f / FPS)
        for b in rig.pose.bones:
            q = b.rotation_quaternion.copy()
            if b.name in before and before[b.name].dot(q) < 0:
                q.negate()
            b.rotation_quaternion = before[b.name] = q
            b.keyframe_insert("rotation_quaternion", frame=f)
            if b.name.startswith("Wing"):
                b.keyframe_insert("scale", frame=f)
        rig.pose.bones["Hips"].keyframe_insert("location", frame=f)
    return act
