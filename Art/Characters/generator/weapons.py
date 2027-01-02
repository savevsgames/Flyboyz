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


def nunchucks(swing=70):
    """Two toothpick pieces on a floss cord. swing opens the free one away from the held one."""
    m = flygen.Module("Nunchucks")
    stick(m, (0, -.13, 0), (0, .15, 0), .026, 1)
    d = Matrix.Rotation(math.radians(swing), 3, "X") @ Y
    start, far = V((0, .165, 0)), V((0, .165, 0)) + (Y + d).normalized() * .17
    rope(m, [start, start.lerp(far, .5) + V((0, 0, .012)), far], .0085)
    stick(m, far + d * .015, far + d * .295, .026, 5)
    for at, axis in ((V((0, .125, 0)), Y), (V((0, -.06, 0)), Y), (far + d * .04, d)):
        wrap(m, at, axis, .029, 4, "Floss")
    return m


def staff():
    """A long splinter off a toothpick, whittled at one end, with two floss grips."""
    m = flygen.Module("Staff")
    stick(m, (0, -.62, 0), (0, .62, 0), .024, 9, (False, True))
    for y in (-.17, .17):
        wrap(m, (0, y, 0), Y, .027, 9, "Floss")
    wrap(m, (0, .52, 0), Y, .025, 4, "Scarf")
    return m


def pebble(path=None):
    """A grain of gravel tied to floss. path is the line from his fist to the stone."""
    m = flygen.Module("PebbleLine")
    path = [V(q) for q in path or [(0, .04, 0), (0, .20, -.03), (0, .38, -.03), (0, .55, 0)]]
    rope(m, path, .0085)
    c = path[-1] + (path[-1] - path[-2]).normalized() * .065
    verts, faces = ellipsoid(c, (.082, .070, .066), seg=12, rings=8)
    m.add(([c + (v - c) * (1 + .26 * noise.noise(v * 13)) for v in verts], faces), "Pebble", "Root", True)
    for axis in ((1, 0, 0), (0, 1, .2)):
        m.add(torus(c, axis, .076, .009, 20, 6), "Floss", "Root")
    for i in range(4):                               # spare loops in the fist
        m.add(torus((.006 * i, -.065 + .008 * i, 0), (1, .12 * i, 0), .052, .0075, 20, 6), "Floss", "Root")
    wrap(m, (0, 0, 0), Y, .018, 6, "Floss", .0075)
    return m


def launcher():
    """Jackpot's grapple launcher: a floss spool, a pen spring and a hook of three bent staples. Modelled firing along
    +Z and turned at the end, because an arm held out ahead points along the socket's -Z."""
    m = flygen.Module("GrappleLauncher")
    f = V((0, 0, 1))                                 # the shot leaves along +Z of this model, above the fist
    top = V((0, .105, 0))
    m.add(limb((0, -.07, -.012), (0, .07, .004), .024, .024, 12, 0), "Leather", "Root")
    m.add(lathe(top - f * .15, f, [(0, 0), (.040, 0), (.042, .02), (.042, .20), (.034, .215), (.030, .36), (.036, .365), (.036, .385), (.020, .385), (0, .36)], 16), "Steel", "Root")
    coil = [top + f * (.075 + .0022 * i) + V((math.cos(i * .7), math.sin(i * .7), 0)) * .043 for i in range(62)]
    rope(m, coil, .0055, "Copper")
    spool = top + V((0, .085, 0)) - f * .07
    m.add(lathe(spool - V((.045, 0, 0)), (1, 0, 0), [(0, 0), (.068, 0), (.068, .012), (.030, .012), (.030, .078), (.068, .078), (.068, .090), (0, .090)], 20), "Brass", "Root")
    for i in range(7):
        m.add(torus(spool + V((-.027 + .009 * i, 0, 0)), (1, 0, 0), .048, .0075, 22, 6), "Floss", "Root")
    rope(m, [spool + V((0, .050, .02)), top + V((0, .052, .13)), top + f * .22 + V((0, .036, 0))], .006)
    rope(m, [spool + V((.045, 0, 0)), spool + V((.075, 0, 0)), spool + V((.075, .045, 0))], .008, "SteelBright")
    m.add(ellipsoid(spool + V((.078, .05, 0)), .014, seg=8, rings=6), "FlagRed", "Root")
    m.add(limb(top + f * .20, top + f * .33, .012, .010, 8, 0), "SteelBright", "Root")
    for i in range(3):
        o = Matrix.Rotation(math.tau * i / 3 + .5, 3, "Z") @ V((1, 0, 0))
        tip = top + f * .33
        rope(m, [tip, tip + o * .055 + f * .010, tip + o * .085 - f * .035, tip + o * .078 - f * .075], .0085, "SteelBright")
    wrap(m, top + f * .30, f, .014, 4, "Floss", .005)
    rope(m, [V((0, .045, .035)), V((0, .012, .050)), V((0, -.020, .030))], .006, "SteelBright")     # trigger
    m.verts = [V((-v.x, v.y, -v.z)) for v in m.verts]
    return m


WEAPONS = {"needle": needle, "nunchucks": nunchucks, "staff": staff, "pebble": pebble, "launcher": launcher}


def make(module):
    """Build without a rig: the mesh keeps world units."""
    holder = bpy.data.objects.new(module.name + "Root", None)
    bpy.context.scene.collection.objects.link(holder)
    ob = module.build(holder, 1, {})
    ob.modifiers.clear()
    return holder, ob


# ------------------------------------------------------------------- holding
G = poses.P["guard"]
HOLD = {
    "needle": poses.pose(G, arm_R=((.55, .55, -.55), (-.10, .95, .15)), arm_L=((.80, -.35, .10), (.35, -.20, .90))),
    "nunchucks": poses.pose(G, hips=(12, -18, 0), arm_R=((.85, .25, .30), (.10, .55, .80)), arm_L=((.45, .70, -.50), (-.30, .85, .40))),
    "staff": poses.pose(G, hips=(10, -30, 0), head=(-8, 30, 0), arm_R=((.75, .10, -.60), (.10, .85, .10)), arm_L=((.55, .80, -.10), (-.30, .90, .25))),
    "pebble": poses.pose(G, hips=(8, -14, 0), arm_R=((.62, .10, .78), (-.05, .15, .98)), arm_L=((.50, .78, -.35), (-.10, .95, .25))),
    "launcher": poses.pose(G, hips=(8, -20, 0), head=(-6, 20, 0), world=("arm_R",), arm_R=((.42, .86, -.28), (.10, .99, .02)),
                           arm_L=((.45, .70, -.55), (-.60, .78, .15))),
}


def equip(rig, name):
    """Pose the character and put the weapon in his right fist. Static, for pictures."""
    turns = poses.solve(rig, HOLD[name], 1.0)
    turns.update(poses.wing_turns(rig, HOLD[name], .1))
    poses.apply(rig, turns)
    bpy.context.view_layer.update()
    world = lambda b: rig.matrix_world @ rig.pose.bones[b].matrix
    grip = world("Socket_Hand_R")
    if name == "staff":                              # lies across both fists
        a, b = grip.translation, world("Socket_Hand_L").translation
        grip = Matrix.Translation(a.lerp(b, .5)) @ frame((b - a).cross(V((0, 0, 1))), b - a).to_4x4()
    if name == "launcher":                           # level, aimed dead ahead
        grip = Matrix.Translation(grip.translation) @ Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0))).to_4x4()
    if name == "pebble":                             # whirling level beside his helmet
        back, hand = grip.inverted(), grip.translation
        ring = [hand + V((-math.cos(t), -math.sin(t), .16)) * .62 * k for k, t in ((i / 12, -.5 + i * .09) for i in range(13))]
        holder, ob = make(pebble([back @ q for q in ring]))
    else:
        holder, ob = make(WEAPONS[name]())
    holder.matrix_world = grip
    return ob
