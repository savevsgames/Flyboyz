"""The kid's found weapons: household scraps at fly scale. Drafts, not exported for Unity yet.

Every weapon is modelled along +Y from the middle of the grip, in world units, and hangs on Socket_Hand_R. A fist
closes around local Y, so Y runs out past the thumb. Same primitives and materials as the characters.
"""
import math

import bpy
from mathutils import Matrix, Vector, noise

import flygen
import poses
from flygen import ellipsoid, frame, lathe, limb, torus

V = Vector
Y = V((0, 1, 0))


def rope(mod, pts, r, mat="Floss"):
    for a, b in zip(pts, pts[1:]):
        mod.add(limb(a, b, r, r, 8, 0), mat, "Root")


def wrap(mod, at, axis, r, n, mat, wire=.006):
    """Turns of thread side by side along a shaft."""
    axis = V(axis).normalized()
    for i in range(n):
        mod.add(torus(V(at) + axis * (i - (n - 1) / 2) * wire * 1.7, axis + V((.10, 0, .06)), r, wire, 14, 6), mat, "Root")


def stick(mod, a, b, r, seed, points=(False, False)):
    """A split length of toothpick: slightly crooked, with fibres standing off a broken end or a whittled point."""
    a, b = V(a), V(b)
    n, axis = (b - a).length, (b - a).normalized()
    ends = [(0, -.10 * n * points[0]), (r * (.35 if points[0] else .9), 0)], [(r * (.35 if points[1] else .9), n), (0, n + .10 * n * points[1])]
    prof = ends[0] + [(r, n * t) for t in (.10, .28, .46, .64, .82, .90)] + ends[1]
    verts, faces = lathe(a, axis, prof, 10)
    bent = [v + V(noise.noise_vector(v * 7 + V((seed, 0, 0)))) * r * .34 for v in verts]
    mod.add((bent, faces), ["WoodPale" if noise.noise(bent[f[0]] * 30 + V((seed, 3, 0))) > .12 else "Wood" for f in faces], "Root", True)
    for end, out, sharp in ((a, -axis, points[0]), (b, axis, points[1])):
        rot = frame(axis)
        for i in range(0 if sharp else 5):           # torn fibres
            t = math.tau * i / 5 + seed
            root = end - out * r * .4 + rot @ V((math.cos(t), math.sin(t), 0)) * r * .55
            mod.add(lathe(root, out + rot @ V((math.cos(t), math.sin(t), 0)) * .18, [(0, 0), (r * .34, 0), (0, r * (1.5 + .7 * math.sin(i * 2.3)))], 5), "WoodPale", "Root", True)


def needle():
    """Half a sewing needle: thread-wrapped grip, a bent staple for a guard, and the eye as the pommel."""
    m = flygen.Module("Needle")
    m.add(lathe((0, -.12, 0), Y, [(0, 0), (.017, 0), (.018, .26), (.020, .30), (.017, .62), (.010, .84), (0, .96)], 12), "SteelBright", "Root")
    m.add(torus((0, -.165, 0), (1, 0, 0), .030, .0095, 18, 8, squash=(1, 1.7)), "SteelBright", "Root")
    wrap(m, (0, 0, 0), Y, .022, 15, "Scarf")
    bar = [V((-.085, .165, 0)), V((-.075, .125, 0)), V((.075, .125, 0)), V((.085, .165, 0))]
    rope(m, bar, .010, "Steel")
    wrap(m, (0, .125, 0), (1, 0, 0), .016, 4, "Floss", .005)
    return m


def nunchucks():
    """Two toothpick pieces on a floss cord. The free one is a part of its own, hung from the top of the held one."""
    m, free = flygen.Module("Nunchucks"), flygen.Module("NunchucksFree")
    stick(m, (0, -.13, 0), (0, .15, 0), .026, 1)
    rope(free, [V((0, 0, 0)), V((0, .045, .006)), V((0, .095, 0))], .0085)
    stick(free, (0, .095, 0), (0, .375, 0), .026, 5)
    for mod, y in ((m, .125), (m, -.06), (free, .135)):
        wrap(mod, (0, y, 0), Y, .029, 4, "Floss")
    return m, free, None


def staff():
    """A long splinter off a toothpick, whittled at one end, with two floss grips. The right fist has the lower one."""
    m = flygen.Module("Staff")
    stick(m, (0, -.45, 0), (0, .79, 0), .024, 9, (False, True))
    for y in (0, .25):
        wrap(m, (0, y, 0), Y, .027, 9, "Floss")
    wrap(m, (0, .69, 0), Y, .025, 4, "Scarf")
    return m, None, None


def pebble():
    """A grain of gravel tied to floss, with spare loops in the fist."""
    m, free, line = flygen.Module("PebbleGrip"), flygen.Module("PebbleFree"), flygen.Module("PebbleLine")
    c = V((0, .065, 0))
    verts, faces = ellipsoid(c, (.082, .070, .066), seg=12, rings=8)
    free.add(([c + (v - c) * (1 + .26 * noise.noise(v * 13)) for v in verts], faces), "Pebble", "Root", True)
    for axis in ((1, 0, 0), (0, 0, 1)):
        free.add(torus(c, axis, .076, .009, 20, 6), "Floss", "Root")
    for i in range(4):
        m.add(torus((.006 * i, -.065 + .008 * i, 0), (1, .12 * i, 0), .052, .0075, 20, 6), "Floss", "Root")
    wrap(m, (0, 0, 0), Y, .018, 6, "Floss", .0075)
    line.add(limb((0, 0, 0), (0, 1, 0), .0085, .0085, 8, 0), "Floss", "Root")
    return m, free, line


def ribbon(mod, path, across, half, mat="FlyPaper", thick=.004):
    """A strip of fly paper along path. across gives its width direction at each point."""
    rows, verts = [], []
    for i, (q, w) in enumerate(zip(path, across)):
        q, w = V(q), V(w).normalized()
        along = (V(path[min(i + 1, len(path) - 1)]) - V(path[max(i - 1, 0)])).normalized()
        n = along.cross(w).normalized() * thick
        rows.append(list(range(len(verts), len(verts) + 4)))
        verts += [q + w * half + n, q - w * half + n, q - w * half - n, q + w * half - n]
    mod.add((verts, flygen.stitch(rows) + [rows[0], rows[-1]]), mat, "Root", True)


def reel():
    """Jackpot's fly paper reel. A bobbin of sticky paper, a pen barrel with its spring and a match to carry the end out.
    The crank runs both ways. The hook on the tail clips to something solid, so the line can be left there and a new
    bobbin put in. Modelled firing along +Z and turned at the end, because the barrel points along the socket's -Z."""
    m, free, line = flygen.Module("FlyPaperReel"), flygen.Module("FlyPaperHead"), flygen.Module("FlyPaperLine")
    f = V((0, 0, 1))
    top = V((0, .105, 0))
    m.add(limb((0, -.075, -.012), (0, .07, .004), .024, .024, 12, 0), "Leather", "Root")
    m.add(lathe(top - f * .10, f, [(0, 0), (.036, 0), (.038, .02), (.038, .20), (.032, .215), (.030, .34), (.040, .355), (.040, .385), (.024, .385), (0, .36)], 16), "Steel", "Root")
    rope(m, [top + f * (.125 + .0022 * i) + V((math.cos(i * .7), math.sin(i * .7), 0)) * .040 for i in range(48)], .0055, "Copper")
    spool = top + V((0, .100, 0)) - f * .035         # the roll is the biggest thing on it, so it reads from behind
    for x in (-.046, .034):
        m.add(lathe(spool + V((x, 0, 0)), (1, 0, 0), [(0, 0), (.100, 0), (.100, .012), (0, .012)], 24), "SteelBright", "Root")
        for i in range(5):                           # bobbin holes
            a = math.tau * i / 5
            m.add(lathe(spool + V((x - .002, math.cos(a) * .070, math.sin(a) * .070)), (1, 0, 0), [(0, 0), (.014, 0), (.014, .016), (0, .016)], 10), "Brow", "Root")
    for r, mat in ((.088, "FlyPaper"), (.060, "FlyPaperDark")):
        m.add(lathe(spool + V((-.034, 0, 0)), (1, 0, 0), [(0, 0), (r, 0), (r, .068), (0, .068)], 24), mat, "Root")
    lead = [spool + V((0, .070, .055)), spool + V((0, .035, .110)), top + f * .145 + V((0, .046, 0)), top + f * .20 + V((0, .036, 0))]
    ribbon(m, lead, [(1, 0, 0)] * 4, .026)
    rope(m, [spool + V((.046, 0, 0)), spool + V((.080, 0, 0)), spool + V((.080, .060, 0))], .009, "Brass")
    m.add(ellipsoid(spool + V((.088, .066, 0)), .020, seg=10, rings=8), "FlagRed", "Root")
    rope(m, [V((0, .045, .035)), V((0, .012, .050)), V((0, -.020, .030))], .006, "SteelBright")     # trigger
    tail = top - f * .10                             # the hook: half a safety pin on its own short strip
    ribbon(m, [tail, tail + V((0, -.030, -.045)), tail + V((0, -.085, -.060))], [(1, 0, 0)] * 3, .020)
    hook = tail + V((0, -.085, -.060))
    rope(m, [hook + V((0, y, z)) for y, z in ((.010, 0), (-.050, 0), (-.085, -.020), (-.095, -.055), (-.075, -.085), (-.040, -.080))], .0095, "SteelBright")
    m.verts = [V((-v.x, v.y, -v.z)) for v in m.verts]

    stick(free, (0, -.10, 0), (0, .05, 0), .012, 3)
    free.add(ellipsoid((0, .065, 0), (.026, .034, .026), seg=10, rings=8), "FlagRed", "Root")
    for i in range(5):                               # loose curls round the match head, sticky on both sides
        a = math.tau * i / 5
        o, side = V((math.cos(a), 0, math.sin(a))), V((-math.sin(a), 0, math.cos(a)))
        ribbon(free, [Y * .03 + o * .016, Y * .065 + o * .060, Y * .055 + o * .110, Y * .005 + o * .125, Y * -.030 + o * .100], [side] * 5, .026, "FlyPaper" if i % 2 else "FlyPaperDark")
    n = 72                                           # one unit of twisted strip, stretched to length
    ribbon(line, [(0, i / n, 0) for i in range(n + 1)], [(math.cos(i / n * math.tau * 1.5), 0, math.sin(i / n * math.tau * 1.5)) for i in range(n + 1)], .030)
    return m, free, line


def snare(turns=5.5):
    """Fly paper wound round a captive, along +Z about the hips, in units of a body one unit long."""
    m = flygen.Module("Snare")
    path, wide = [], []
    for i in range(int(turns * 18) + 1):
        k = i / (turns * 18)
        a, z = math.tau * turns * k, .17 - .55 * k
        r = (.285 if z > -.02 else .285 + (z + .02) * .36) + .012 * math.sin(a * 2.3)
        path.append((math.cos(a) * r, math.sin(a) * r * .92, z + .030 * math.sin(a + k * 9)))
        wide.append((.25 * math.sin(a * 1.7), 0, 1))
    ribbon(m, path, wide, .046, thick=.005)
    return m


WEAPONS = {"needle": lambda: (needle(), None, None), "nunchucks": nunchucks, "staff": staff, "pebble": pebble, "reel": reel}


def make(module):
    """Build without a rig: the mesh keeps world units."""
    holder = bpy.data.objects.new(module.name + "Root", None)
    bpy.context.scene.collection.objects.link(holder)
    ob = module.build(holder, 1, {})
    ob.modifiers.clear()
    return holder, ob


# ------------------------------------------------------------------- holding
def spin(turns, elevation, length=None, side=0.0, level=False):
    """Steady whirl for a loop: beside him front to back, or level overhead."""
    def at(t):
        a = math.tau * turns * t
        d = (math.sin(a), math.cos(a), elevation) if level else (side, math.sin(a), math.cos(a))
        return d, length
    return at


def whirl(start, end, turns, side):
    """Keys that carry a blow landing straight ahead on round, and end upright where the guard's spin takes over."""
    out = []
    for i in range(1, round(turns * 8) + 1):
        k = i / (turns * 8)
        a = math.tau * (.25 + i / 8)
        out.append((round(start + (end - start) * k, 3), (.12 + (side - .12) * math.sin(math.pi * k), math.sin(a), math.cos(a))))
    return out


AHEAD, UP = (0, 1, .30), (.12, 0, 1)
# What the loose part does: (seconds, direction as out to his right, forward and up, length of line).
# The nunchucks' free stick turns about the top of the held one. The other two are points at the end of a line.
FREE = {
    "NunchuckGuard": spin(2, 0, side=.12),
    "NunchuckWhip": [(0, UP), (.08, (.35, -.90, .15)), (.16, (-.06, .99, .05)), *whirl(.16, .55, .75, .30)],
    "NunchuckFlurry": [(0, UP), (.08, (.35, -.90, .15)), (.16, (-.06, .99, .05)), (.23, (-.92, -.05, .35)), (.30, (.06, .99, .0)), (.37, (.55, -.80, .20)), (.44, (-.06, .99, .05)),
                       *whirl(.44, .85, .75, .30)],
    "NunchuckCharge": spin(3, 0, side=.20),
    "NunchuckSmash": [(0, UP), (.08, (.10, -.75, .66)), (.14, (.04, .05, 1)), (.20, (0, .99, .05)), *whirl(.20, .85, 1.75, .35)],
    "NunchuckMiss": [(0, UP), (.08, (.10, -.60, .75)), (.16, (.15, .55, .80)), (.24, (.20, .95, -.20)), (.34, (.25, .10, -1)), (.42, (.25, -.95, -.30)), (.55, UP)],
    "PebbleGuard": spin(2, .30, .62, level=True),
    "PebbleThrow": [(0, AHEAD, .62), (.06, (.95, .10, .30), .62), (.12, (.25, -.92, .35), .62), (.17, (.30, -.10, .95), .66), (.22, (0, .98, .20), .75), (.32, (0, 1, -.02), 3), (.36, (0, 1, -.03), 3),
                    (.58, (.10, .95, -.28), .75), (.80, AHEAD, .62)],
    "PebbleCharge": spin(3, .34, .80, level=True),
    "PebbleSlam": [(0, AHEAD, .80), (.08, (.92, .05, .35), .90), (.16, (.15, -.90, .42), 1.1), (.24, (.05, -.05, 1), 1.4), (.32, (0, .98, -.16), 1.8), (.50, (0, .95, -.32), 1.8), (.76, (.15, .94, -.30), .80), (1, AHEAD, .62)],
    "PebbleMiss": [(0, AHEAD, .80), (.10, (.60, -.75, .25), .75), (.20, (.45, .60, -.65), .70), (.34, (.20, .55, -.80), .62), (.60, AHEAD, .62)],
    "ReelFire": [(.14, (0, 1, .05), .10), (.22, (0, 1, .0), 3), (.60, (0, 1, .0), 3)],
    "ReelPull": [(0, (0, 1, .0), 2.6), (.5, (0, 1, .0), 2.6)],
    "ReelTow": [(0, (0, 1, .16), 2.4), (1, (0, 1, .16), 2.4)],
    "ReelPayOut": [(0, (.30, -.95, -.03), 4), (1, (.30, -.95, -.03), 4)],
}
# Where each attack lands: units up from his fist along the weapon, or "free" for the loose part, and when.
HITS = {"NeedleSlash": (.60, [.18]), "NeedleThrust": (.80, [.20]), "NeedleCleave": (.60, [.20]),
        "NunchuckWhip": ("free", [.16]), "NunchuckFlurry": ("free", [.16, .30, .44]), "NunchuckSmash": ("free", [.20]),
        "StaffSweep": (.72, [.24]), "StaffJab": (.78, [.24]), "StaffSlam": (.70, [.24]),
        "PebbleThrow": ("free", [.32]), "PebbleSlam": ("free", [.32]), "ReelFire": ("free", [.22])}
ANCHOR = {"nunchucks": (0, .150, 0), "pebble": (0, .045, 0), "reel": (0, .105, -.28)}     # where the loose part or line starts
STEMS = {"Needle": "needle", "Nunchuck": "nunchucks", "Staff": "staff", "Pebble": "pebble", "Reel": "reel"}


def weapon_of(clip):
    return next((w for stem, w in STEMS.items() if clip.startswith(stem)), None)


def loose(clip, t):
    """Direction and line length of the loose part, or None while it is not out."""
    track = FREE.get(clip)
    if track is None or not callable(track) and t < track[0][0] - 1e-6:
        return None
    if callable(track):
        d, n = track(t)
        return poses.point(d, -1), n
    i = max(i for i, k in enumerate(track) if k[0] <= t + 1e-6)
    a, b = track[i], track[min(i + 1, len(track) - 1)]
    k = 0 if a is b else (t - a[0]) / (b[0] - a[0])
    return poses.point(a[1], -1).slerp(poses.point(b[1], -1), k), a[2] + (b[2] - a[2]) * k if len(a) > 2 else None


def run(a, b):
    """Frame at a whose +Y runs to b, stretched to reach it."""
    return Matrix.Translation(a) @ frame((b - a).cross(V((.13, .31, 1))), b - a).to_4x4() @ Matrix.Diagonal((1, (b - a).length, 1, 1))


def state(rig, clip, t, turns=None, lift=None):
    """Matrices of the held part, the loose part and the line, in the character's own space."""
    if turns is None:
        turns, lift = poses.sample(rig, clip, t)
    grip = poses.chain(rig, turns, "Socket_Hand_R", lift * rig["body_length"])
    weapon, out = weapon_of(clip), loose(clip, t)
    if out is None:
        rest = None
        if weapon == "reel":                         # loaded: the match sits in the barrel
            a = grip @ V(ANCHOR["reel"])
            rest = run(a, a + grip.to_3x3() @ V((0, 0, -1)))
        return grip, rest, None
    a, (d, n) = grip @ V(ANCHOR[weapon]), out
    if n is None:
        return grip, run(a, a + d), None
    return grip, run(a + d * n, a + d * (n + 1)), run(a, a + d * n)


def equip(rig, clip, t=0.0):
    """Pose the character at one moment of a weapon clip with the weapon in place. Still, for pictures."""
    turns, lift = poses.sample(rig, clip, t)
    poses.apply(rig, turns, lift * rig["body_length"])
    bpy.context.view_layer.update()
    obs = []
    for module, at in zip(WEAPONS[weapon_of(clip)](), state(rig, clip, t, turns, lift)):
        if module and at:
            holder, ob = make(module)
            holder.matrix_world = rig.matrix_world @ at
            obs.append(ob)
    return obs


def bind(rig):
    """Wind fly paper round a captive."""
    holder, ob = make(snare())
    holder.matrix_world = rig.matrix_world @ poses_matrix(rig, "Hips") @ Matrix.Scale(rig["body_length"], 4)
    return ob


def poses_matrix(rig, bone):
    """What a bone does to a point that was modelled at rest beside it."""
    return rig.pose.bones[bone].matrix @ rig.data.bones[bone].matrix_local.inverted()


def props(rig, name):
    """The parts a character carries into Unity as plain meshes on a bone, hidden until needed. Names start with Prop_."""
    out = []

    def hang(module, bone, at, size=1):
        module.verts = [V(v) * size for v in module.verts]
        holder, ob = make(module)
        bpy.data.objects.remove(holder)
        ob.name = ob.data.name = "Prop_" + module.name
        ob.parent, ob.parent_type, ob.parent_bone = rig, "BONE", bone
        bpy.context.view_layer.update()
        ob.matrix_world = rig.matrix_world @ at
        out.append(ob)

    poses.apply(rig, {})
    bpy.context.view_layer.update()
    if name == "kid":
        grip = rig.data.bones["Socket_Hand_R"].matrix_local
        for weapon, parts in WEAPONS.items():
            anchor = Matrix.Translation(ANCHOR.get(weapon, (0, 0, 0)))
            if weapon == "reel":                     # loaded: pointing out of the barrel
                anchor = anchor @ Matrix.Rotation(math.radians(-90), 4, "X")
            for i, module in enumerate(parts()):
                if module:
                    hang(module, "Socket_Hand_R", grip @ anchor if i else grip)
    if name == "sparring_partner":
        hang(snare(), "Hips", Matrix.Identity(4), rig["body_length"])
    return out


STRETCH = {"PebbleThrow": .75, "PebbleSlam": 1.4, "ReelFire": .10}     # past this length, the line reaches for the real target


def unity_tracks():
    """LooseTracks.cs: the same tracks for the game, where x is right, y up and z forward."""
    num = lambda v: f"{v:.4g}f"
    rows = []
    for clip, track in FREE.items():
        if callable(track):
            a = track.__closure__
            c = dict(zip(track.__code__.co_freevars, (q.cell_contents for q in a)))
            body = f"Spin({num(c['turns'])}, {num(c['elevation'])}, {num(c['side'])}, {num(c['length'] or 0)}, {str(c['level']).lower()})"
        else:
            keys = []
            for k in track:
                d = V((k[1][0], k[1][2], k[1][1])).normalized()
                keys.append(f"                new Key({num(k[0])}, {num(d.x)}, {num(d.y)}, {num(d.z)}, {num(k[2] if len(k) > 2 else 0)})")
            body = f"Keys({num(STRETCH.get(clip, 99))},\n" + ",\n".join(keys) + ")"
        rows.append(f'            {{ "{clip}", {body} }}')
    return """// Written by Art/Characters/generator/build.py from weapons.FREE. Change it there and export the kid again.
using System.Collections.Generic;

namespace Flyboyz.Presentation.Combat
{
    public sealed partial class LooseTrack
    {
        private static readonly Dictionary<string, LooseTrack> Tracks = new Dictionary<string, LooseTrack>
        {
""" + ",\n".join(rows) + """
        };
    }
}
"""


def moves(rig, clips):
    """Weapon attacks in the same form as check.contacts, for the strikes table."""
    out, found = {}, hits(rig)
    for clip, (_, times) in HITS.items():
        at, off = found[clip, times[0]]
        out[clip] = {"weapon": weapon_of(clip), "toward": (0, 0, 1), "contact": at, "reach": at[2], "aim_error_deg": off,
                     "contact_times": times, "length": clips[clip][1][-1][0]}
    return out


def slack(rig):
    """Furthest his left fist falls short of a weapon it should hold, over every key pose."""
    return max(poses.second_hand(rig, poses.solve(rig, ps), ps["second"], 1) for ps in poses.P.values() if ps.get("second") is not None)


def hits(rig):
    """Where every weapon attack lands from the flight pivot, in Unity axes, and how true it aims."""
    out = {}
    for clip, (at, times) in HITS.items():
        for t in times:
            grip, free, _ = state(rig, clip, t)
            p = free @ V((0, .24 if weapon_of(clip) == "nunchucks" else 0, 0)) if at == "free" else grip @ V((0, at, 0))
            out[clip, t] = [round(v, 3) for v in (-p.x, p.z, -p.y)], round(math.degrees(math.acos(-p.y / p.length)), 1)
    return out
