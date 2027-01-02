"""Original procedural housefly character generator for Flyboyz.

Every vertex comes from the primitives below and a preset in ../presets. No
external mesh, texture, rig or motion is read. Output is deterministic.

Authoring space is Blender's: character faces -Y, up is +Z, his left is +X.
The origin is the flight pivot in the middle of the body, not the feet.
"""
import json
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

V = Vector
PRESETS = Path(__file__).resolve().parent.parent / "presets"

# name: (linear-ish base colour, roughness, alpha)
MATERIALS = {
    "Chitin": ((0.060, 0.068, 0.085), 0.45, 1),
    "Brow": ((0.018, 0.019, 0.026), 0.8, 1),
    "Forearm": ((0.20, 0.105, 0.065), 0.9, 1),
    "Glove": ((0.030, 0.030, 0.034), 0.7, 1),
    "Boot": ((0.050, 0.038, 0.032), 0.8, 1),
    "Camo1": ((0.160, 0.165, 0.065), 0.85, 1),
    "Camo2": ((0.045, 0.055, 0.025), 0.85, 1),
    "Camo3": ((0.170, 0.095, 0.040), 0.85, 1),
    "FlagRed": ((0.52, 0.020, 0.025), 0.6, 1),
    "FlagBlue": ((0.025, 0.055, 0.24), 0.6, 1),
    "ChitinLight": ((0.20, 0.215, 0.235), 0.55, 1),
    "Muzzle": ((0.36, 0.29, 0.21), 0.7, 1),
    "Eye": ((0.52, 0.022, 0.030), 0.20, 1),
    "EyeSeam": ((0.085, 0.012, 0.014), 0.5, 1),
    "EyeGlint": ((0.95, 0.80, 0.72), 0.3, 1),
    "EyePupil": ((0.012, 0.006, 0.010), 0.15, 1),
    "Olive": ((0.125, 0.145, 0.055), 0.8, 1),
    "OliveDark": ((0.055, 0.066, 0.028), 0.85, 1),
    "Leather": ((0.12, 0.060, 0.030), 0.7, 1),
    "Brass": ((0.55, 0.36, 0.10), 0.35, 1),
    "Insignia": ((0.80, 0.78, 0.68), 0.6, 1),
    "Beret": ((0.050, 0.095, 0.040), 0.95, 1),
    "Whisker": ((0.46, 0.43, 0.38), 0.9, 1),
    "Steel": ((0.20, 0.21, 0.22), 0.45, 1),
    "Copper": ((0.48, 0.17, 0.06), 0.4, 1),
    "Lens": ((0.62, 0.34, 0.04), 0.15, 1),
    "Canvas": ((0.40, 0.33, 0.22), 0.95, 1),
    "CanvasDark": ((0.20, 0.16, 0.11), 0.95, 1),
    "Drill": ((0.075, 0.085, 0.105), 0.9, 1),
    "Pad": ((0.50, 0.25, 0.035), 0.75, 1),
    "EyeDull": ((0.20, 0.050, 0.030), 0.3, 1),
    "Night": ((0.050, 0.075, 0.065), 0.9, 1),
    "NightDark": ((0.026, 0.038, 0.036), 0.9, 1),
    "Moss": ((0.075, 0.150, 0.085), 0.9, 1),
    "Linen": ((0.55, 0.50, 0.40), 0.95, 1),
    "SteelBright": ((0.46, 0.49, 0.53), 0.25, 1),
    "Wood": ((0.52, 0.32, 0.14), 0.85, 1),
    "WoodPale": ((0.70, 0.50, 0.27), 0.9, 1),
    "Floss": ((0.78, 0.84, 0.82), 0.6, 1),
    "Pebble": ((0.20, 0.19, 0.18), 0.9, 1),
    "FlyPaper": ((0.93, 0.50, 0.035), 0.25, 1),
    "FlyPaperDark": ((0.62, 0.25, 0.015), 0.3, 1),
    "Denim": ((0.060, 0.115, 0.215), 0.9, 1),
    "DenimDark": ((0.035, 0.065, 0.125), 0.9, 1),
    "Butter": ((0.78, 0.62, 0.34), 0.9, 1),
    "Tan": ((0.30, 0.17, 0.085), 0.8, 1),
    "Scarf": ((0.62, 0.018, 0.018), 0.8, 1),
    "WingMembrane": ((0.66, 0.80, 0.88), 0.15, 0.46),
    "WingLilac": ((0.80, 0.66, 0.88), 0.15, 0.46),
    "WingGold": ((0.90, 0.82, 0.70), 0.15, 0.46),
    "WingVein": ((0.10, 0.09, 0.08), 0.6, 1),
    "WingBlur": ((0.70, 0.82, 0.90), 0.3, 0.16),
}

DEFAULTS = json.loads((PRESETS / "defaults.json").read_text())


def load_preset(name):
    own = json.loads((PRESETS / f"{name}.json").read_text())
    unknown = set(own) - set(DEFAULTS)
    if unknown:
        raise ValueError(f"{name}: unknown parameters {sorted(unknown)}")
    return {**DEFAULTS, **own}


# ---------------------------------------------------------------- primitives
def frame(z, hint=V((0, 1, 0))):
    """Rotation whose local +Z is `z` and whose local +Y leans toward `hint`."""
    z = V(z).normalized()
    hint = V(hint)
    if abs(z.dot(hint.normalized())) > 0.98:
        hint = V((1, 0, 0))
    x = hint.cross(z).normalized()
    return Matrix((x, z.cross(x), z)).transposed()


def spow(v, e):
    return math.copysign(abs(v) ** e, v)


def ellipsoid(c, r, rot=None, seg=16, rings=10, box=1.0, span=(0, 180)):
    """Superellipsoid. box<1 squares it off. span trims it by polar angle."""
    c, rot = V(c), rot or Matrix.Identity(3)
    r = (r, r, r) if isinstance(r, (int, float)) else r
    verts, rows = [], []
    for i in range(rings + 1):
        t = math.radians(span[0] + (span[1] - span[0]) * i / rings)
        pole = math.sin(t) < 1e-6
        row = []
        for j in range(1 if pole else seg):
            a = math.tau * j / seg
            p = V((r[0] * spow(math.sin(t), box) * spow(math.cos(a), box),
                   r[1] * spow(math.sin(t), box) * spow(math.sin(a), box),
                   r[2] * spow(math.cos(t), box)))
            row.append(len(verts))
            verts.append(c + rot @ p)
        rows.append(row)
    return verts, stitch(rows)


def stitch(rows):
    """Join rings of vertex indices. A one-vertex ring is a pole."""
    faces = []
    for a, b in zip(rows, rows[1:]):
        n = max(len(a), len(b))
        for j in range(n):
            q = [a[j % len(a)], a[(j + 1) % len(a)], b[(j + 1) % len(b)], b[j % len(b)]]
            q = list(dict.fromkeys(q))
            if len(q) > 2:
                faces.append(q)
    return faces


def lathe(p, axis, profile, seg=16, squash=(1, 1), hint=V((0, 1, 0))):
    """Revolve (radius, height) pairs around `axis` from point `p`."""
    rot, verts, rows = frame(axis, hint), [], []
    for r, h in profile:
        row = []
        for j in range(1 if r < 1e-6 else seg):
            a = math.tau * j / seg
            row.append(len(verts))
            verts.append(V(p) + rot @ V((r * math.cos(a) * squash[0], r * math.sin(a) * squash[1], h)))
        rows.append(row)
    return verts, stitch(rows)


def limb(a, b, ra, rb, seg=12, bulge=0.12):
    """Rounded tapered link between two pivots."""
    a, b = V(a), V(b)
    n = (b - a).length
    prof = [(0, -ra)] + [(ra * math.sin(t), -ra * math.cos(t)) for t in (0.5, 1.0)]
    prof += [(ra, 0), ((ra + rb) / 2 * (1 + bulge), n * 0.45), (rb, n)]
    prof += [(rb * math.cos(t), n + rb * math.sin(t)) for t in (0.55, 1.05)] + [(0, n + rb)]
    return lathe(a, b - a, prof, seg)


def torus(c, axis, R, r, seg=24, tube=8, squash=(1, 1)):
    rot, verts, faces = frame(axis), [], []
    for i in range(seg):
        a = math.tau * i / seg
        for j in range(tube):
            b = math.tau * j / tube
            d = R + r * math.cos(b)
            verts.append(V(c) + rot @ V((d * math.cos(a) * squash[0], d * math.sin(a) * squash[1], r * math.sin(b))))
            faces.append([i * tube + j, ((i + 1) % seg) * tube + j,
                          ((i + 1) % seg) * tube + (j + 1) % tube, i * tube + (j + 1) % tube])
    return verts, faces


def slab(points, n, thick):
    """Close a convex-or-fan polygon into a thin plate. points[0] is the fan centre."""
    n = V(n).normalized() * thick / 2
    k = len(points)
    verts = [V(p) + n for p in points] + [V(p) - n for p in points]
    faces = []
    for i in range(1, k):
        j = i % (k - 1) + 1
        faces += [[0, i, j], [k, k + j, k + i], [i, k + i, k + j, j]]
    return verts, faces


def mirror(part):
    return [V((-v.x, v.y, v.z)) for v in part[0]], [list(reversed(f)) for f in part[1]]


class Module:
    """One swappable renderer: body, a piece of equipment, or the wings."""

    def __init__(self, name):
        self.name, self.verts, self.faces, self.mats, self.flat, self.weights = name, [], [], [], [], []
        self.wound = []                              # faces already wound outward

    def add(self, part, mat, bone, flat=False, wound=False):
        verts, faces = part
        o = len(self.verts)
        self.verts += verts
        self.weights += [bone(v) if callable(bone) else {bone: 1.0} for v in verts]
        for i, f in enumerate(faces):
            self.faces.append([o + k for k in f])
            self.mats.append(mat[i] if isinstance(mat, list) else mat)
            self.flat.append(flat)
            self.wound.append(wound)

    def pair(self, part, mat, bone, flat=False):
        """Add the left part and its mirror. bone is a stem such as 'Hand'."""
        self.add(part, mat, bone + "_L", flat)
        self.add(mirror(part), mat, bone + "_R", flat)

    def build(self, rig, scale, palette):
        self.mats = [palette.get(m, m) for m in self.mats]
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([v * scale for v in self.verts], [], self.faces)
        used = list(dict.fromkeys(self.mats))
        for m in used:
            me.materials.append(material(m))
        for poly, m, flat in zip(me.polygons, self.mats, self.flat):
            poly.material_index, poly.use_smooth = used.index(m), not flat
        bm = bmesh.new()
        bm.from_mesh(me)
        # Open pieces such as eye facets have no inside to measure, so a recalculation would turn some inside out.
        bmesh.ops.recalc_face_normals(bm, faces=[f for f, keep in zip(bm.faces, self.wound) if not keep])
        for e in bm.edges:                           # crisp rims, so flat walls do not borrow shading from their caps
            e.smooth = len(e.link_faces) != 2 or e.calc_face_angle(0) < math.radians(50)
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        for i, w in enumerate(self.weights):
            for b, x in w.items():
                (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([i], x, "REPLACE")
        ob.parent = rig
        ob.modifiers.new("Rig", "ARMATURE").object = rig
        return ob


def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    (rgb, rough, alpha), m = MATERIALS[name], bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Alpha"].default_value = alpha
    m.diffuse_color = (*rgb, alpha)
    return m


# ------------------------------------------------------------------ skeleton
SCARF_LINKS = 4


def skeleton(p):
    """Ordered {bone: (parent, head, direction, length)}. Names never vary by preset."""
    w, h, limb_len = p["torso_width"], p["head_size"], p["limb_length"]
    neck = V((0, -0.01, 0.29))
    head = neck + V((0, -0.015, 0.02))
    hc = head + V((0, -0.01, 0.125 * h))            # head centre
    er = 0.105 * h * p["eye_size"]
    b = {
        "Root": (None, V((0, 0, 0)), V((0, 1, 0)), 0.1),
        "Hips": ("Root", V((0, 0, 0)), V((0, 0, 1)), 0.06),
        "Chest": ("Hips", V((0, 0, 0.02)), V((0, 0, 1)), 0.24),
        "Neck": ("Chest", neck, V((0, 0, 1)), 0.03),
        "Head": ("Neck", head, V((0, 0, 1)), 0.2 * h),
        "Socket_Helmet": ("Head", hc, V((0, 0, 1)), 0.08),
        "Socket_Back": ("Chest", V((0, 0.14, 0.12)), V((0, 1, 0)), 0.06),
        "Abdomen1": ("Hips", V((0, 0.045, -0.05)), V((0, 0.62, -0.78)), 0.13 * p["abdomen_size"]),
    }
    d = V((0, 0.50, -0.87)).normalized()
    b["Abdomen2"] = ("Abdomen1", b["Abdomen1"][1] + b["Abdomen1"][2].normalized() * b["Abdomen1"][3], d, 0.15 * p["abdomen_size"])
    for s, side in ((1, "_L"), (-1, "_R")):
        m = lambda x, y, z: V((s * x, y, z))
        chain = [
            ("Arm", "Chest", m(0.165 * w, -0.01, 0.205), m(0.80, 0, -0.60), 0.165, 0.155, "Hand", 0.07, None),
            ("MidArm", "Chest", m(0.140 * w, -0.045, 0.055), m(0.80, -0.35, -0.50), 0.105, 0.105, "MidHand", 0.04, None),
            ("Leg", "Hips", m(0.075 * w, -0.005, -0.085), m(0.16, -0.06, -0.98), 0.20 * p["leg_length"], 0.19 * p["leg_length"], "Foot", 0.10, m(0.10, -0.97, -0.2)),
        ]
        for stem, parent, at, d, up, low, end, end_len, end_dir in chain:
            d = d.normalized()
            up, low = up * limb_len, low * limb_len
            b[stem + "Upper" + side] = (parent, at, d, up)
            b[stem + "Lower" + side] = (stem + "Upper" + side, at + d * up, d, low)
            b[end + side] = (stem + "Lower" + side, at + d * (up + low), end_dir or d, end_len)
        b["Socket_Hand" + side] = ("Hand" + side, b["Hand" + side][1] + b["Hand" + side][2] * 0.05, m(0, -1, 0), 0.04)
        b["Wing" + side] = ("Chest", m(0.055 * w, 0.130, 0.190 - p["wing_drop"]), m(0.93, 0.33, 0.16), 0.6 * p["wing_length"])
        eye = hc + m(0.084 * h * p["eye_spread"], -0.056 * h, -0.016 * h)
        b["Eye" + side] = ("Head", eye, m(0.30, -0.95, 0.02), er)
        b["Lid" + side] = ("Head", eye, m(0.25, -0.97, 0), er * 1.1)
        b["Antenna" + side] = ("Head", hc + m(0.034 * h, -0.060 * h, 0.125 * h * max(1, p["helmet_size"])), m(0.16, -0.10, 0.98), 0.10 * h)
        at, d = V((s * 0.028, 0.085, 0.285)), m(0.14, 0.72, -0.68).normalized()
        for i in range(SCARF_LINKS):
            n = p["scarf_length"] / SCARF_LINKS * (1 if s > 0 else 0.8)
            b[f"Scarf{i + 1}{side}"] = ("Chest" if i == 0 else f"Scarf{i}{side}", at, d, n)
            at = at + d * n
    return b


def build_rig(p, bones, scale):
    arm = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new(p["name"], arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (parent, at, d, n) in bones.items():
        e = arm.edit_bones.new(name)
        e.head, e.tail = at * scale, (at + d.normalized() * n) * scale
        # Same rule everywhere: bone Z faces backwards, or up for bones already pointing that way.
        e.align_roll(V((0, 1, 0)) if abs(d.normalized().y) < 0.8 else V((0, 0, 1)))
        if parent:
            e.parent = arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    for b in rig.pose.bones:
        b.rotation_mode = "QUATERNION"
    return rig


# --------------------------------------------------------------------- parts
def compound_eye(c, r, gaze, pupil_deg, density):
    """Dual of an icosphere: real hex facets, with a dark pseudopupil for gaze."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=density, radius=1)
    verts, faces, mats = [], [], []
    gaze = V(gaze).normalized()
    glint = max((v.co.normalized() for v in bm.verts), key=lambda q: q.dot((gaze + V((0.20, 0, 0.30))).normalized()))
    outward = V((1 if c.x > 0 else -1, -1.1, 0.1)).normalized()
    for v in bm.verts:
        n = v.co.normalized()
        if n.dot(outward) < -0.35:                   # buried in the head
            continue
        rot = frame(n)
        ring = [f.calc_center_median().normalized() for f in v.link_faces]
        ring.sort(key=lambda q: math.atan2((q - n).dot(rot.col[1]), (q - n).dot(rot.col[0])))
        k, o = len(ring), len(verts)
        verts += [c + q * r * 0.955 for q in ring]
        verts += [c + n.lerp(q, 0.80).normalized() * r for q in ring]
        faces += [[o + i, o + (i + 1) % k, o + k + (i + 1) % k, o + k + i] for i in range(k)]
        mats += ["EyeSeam"] * k
        faces.append([o + k + i for i in range(k)])
        mats.append("EyeGlint" if pupil_deg and n.angle(glint) < math.radians(7.5) else
                    "EyePupil" if n.angle(gaze) < math.radians(pupil_deg) else "Eye")
    bm.free()
    return (verts, faces), mats


def decal(fn, outline, centre, thick, rings=3):
    """Raise a flat 2D outline off a curved surface. fn(u, v, lift) -> point."""
    verts, rows = [fn(*centre, thick)], [[0]]
    for i in range(1, rings + 1):
        t = i / rings
        rows.append(range(len(verts), len(verts) + len(outline)))
        verts += [fn(centre[0] + (u - centre[0]) * t, centre[1] + (v - centre[1]) * t, thick) for u, v in outline]
    rows.append(range(len(verts), len(verts) + len(outline)))
    verts += [fn(u, v, -thick) for u, v in outline]
    return verts, stitch([list(r) for r in rows])


def camo(part, seed):
    """Blotch a part with three trouser colours from Blender's fixed noise function."""
    verts, faces = part
    mats = []
    for f in faces:
        c = sum((verts[k] for k in f), V((0, 0, 0))) / len(f)
        a = noise.noise(c * 11 + V((seed, 0, 0)))
        mats.append("Camo2" if a > 0.16 else "Camo3" if a < -0.22 else "Camo1")
    return part, mats


def plane(origin, right, up):
    """Flat surface for decal()."""
    n = V(right).cross(V(up)).normalized()
    return lambda u, v, lift: V(origin) + V(right) * u + V(up) * v + n * lift


def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], ((x0 + x1) / 2, (y0 + y1) / 2)


STAR = [(r * math.cos(a), r * math.sin(a)) for r, a in
        ((0.42 if i % 2 else 1.0, math.pi / 2 + math.pi * i / 5) for i in range(10))]


def badge(mod, fn, bone):
    """Squad badge from Greg's concepts: five-point star between two three-feather wings."""
    mod.add(decal(fn, STAR, (0, 0), 0.006), "Insignia", bone, True)
    for s in (1, -1):
        for length, y in ((1.45, 0.42), (1.10, 0.08), (0.75, -0.26)):
            q = [(s * 1.02, y - 0.13), (s * (1.02 + length * 0.5), y - 0.10), (s * (1.02 + length), y + 0.20),
                 (s * (1.02 + length * 0.5), y + 0.16), (s * 1.02, y + 0.13)]
            mod.add(decal(fn, q, (s * (1.02 + length * 0.42), y + 0.03), 0.005), "Insignia", bone, True)


def winged_star(mod, c, radii, facing, tilt, size, bone):
    """The badge wrapped onto a helmet shell."""
    f = (Matrix.Rotation(math.radians(tilt), 3, "X") @ V((0, -1, 0))) if facing == "front" else \
        (Matrix.Rotation(math.radians(-tilt), 3, "X") @ V((0, 1, 0)))
    f.normalize()
    right = f.cross(V((0, 0, 1))).normalized()
    up = right.cross(f)

    def on_shell(u, v, lift):
        d = (f + right * u * size + up * v * size).normalized()
        k = 1 / math.sqrt(sum((d[i] / radii[i]) ** 2 for i in range(3)))
        return c + d * (k + lift)

    badge(mod, on_shell, bone)


WING = [(0, .018), (.10, .050), (.30, .085), (.55, .100), (.78, .088), (.93, .045), (1, -.02),
        (.95, -.10), (.80, -.17), (.58, -.205), (.36, -.185), (.18, -.120), (.06, -.045)]


def wing(mod, p, bones):
    """A long forewing and a shorter hindwing per side, both on the Wing bone."""
    _, at, d, _ = bones["Wing_L"]
    d = d.normalized()
    _blade(mod, p, at, d, 1.0)
    if p["hindwing"]:
        back = Matrix.Rotation(math.radians(30), 3, V((0, 0.35, 1)).normalized()) @ d
        _blade(mod, p, at + V((0, 0, -0.018)), (back + V((0, 0, -0.10))).normalized(), p["hindwing"])
    mod.pair(ellipsoid(at, 0.032, seg=10, rings=6), "Chitin", "Wing")


def _blade(mod, p, at, d, size):
    L, C = 0.72 * p["wing_length"] * size, 0.72 * p["wing_width"] * size
    lead = V((0, 0, 1)).cross(d)
    lead = lead if lead.y < 0 else -lead             # leading edge runs forward for a left wing
    tilt = math.radians(p["wing_incidence"])         # shows area to a chase camera
    lead = max((Matrix.Rotation(a, 3, d) @ lead for a in (tilt, -tilt)), key=lambda v: v.z)
    n = d.cross(lead).normalized()
    pt = lambda u, v: at + d * u * L + lead * v * C
    tint = ("WingMembrane", "WingLilac", "WingMembrane", "WingGold")
    mod.pair(slab([pt(.5, -.05)] + [pt(u, v) for u, v in WING], n, 0.004),
             [tint[i // 2 % 4] for i in range(len(WING)) for _ in range(3)], "Wing", True)
    veins = [[(0, .01), (.10, .046), (.30, .080), (.55, .095), (.78, .083), (.95, .035)],
             [(0, .0), (.3, .035), (.62, .045), (.93, .01)], [(.05, -.01), (.35, -.03), (.65, -.06), (.93, -.09)],
             [(.05, -.02), (.30, -.085), (.60, -.19)], [(.36, .034), (.38, -.035)], [(.62, .045), (.64, -.06)]]
    for i, line in enumerate(veins):
        r = 0.0085 if i == 0 else 0.0045
        for a, b in zip(line, line[1:]):
            mod.pair(limb(pt(*a), pt(*b), r, r * 0.85, 6, 0), "WingVein", "Wing")


def blur_fan(mod, p, bones, stroke):
    """Optional translucent disc for high wingbeat. Fixed to the chest, so it needs no flap."""
    _, at, d, _ = bones["Wing_L"]
    d, L = d.normalized(), 0.70 * p["wing_length"]
    flat = V((d.x, d.y, 0)).normalized()
    axis = V((0, 0, 1)).cross(flat)
    dirs = [Matrix.Rotation(math.radians(a), 3, axis) @ flat for a in range(-stroke, stroke + 1, 10)]
    rim = [at + q * L for q in dirs] + [at + q * 0.10 for q in reversed(dirs)]
    k, n = len(dirs), axis * 0.002
    verts = [v + n for v in rim] + [v - n for v in rim]
    faces = []
    for i in range(k - 1):
        a, b, c, e = i, i + 1, 2 * k - 2 - i, 2 * k - 1 - i
        faces += [[a, b, c, e], [2 * k + e, 2 * k + c, 2 * k + b, 2 * k + a]]
    part = (verts, faces)
    mod.add(part, "WingBlur", "Chest", True)
    mod.add(mirror(part), "WingBlur", "Chest", True)


def scarf(mod, p, bones):
    fat = p["scarf_bulk"]
    mod.add(torus((0, 0.005, 0.285), (0, 0.10, 1), 0.088 * fat, 0.036 * fat, squash=(1.1, 1)), "Scarf", "Chest")
    mod.add(torus((0, 0.005, 0.315), (0, -0.16, 1), 0.080 * fat, 0.028 * fat, squash=(1.1, 1)), "Scarf", "Chest")
    mod.add(ellipsoid((0, 0.10 * fat, 0.288), (0.036 * fat, 0.030 * fat, 0.034 * fat), seg=10, rings=6), "Scarf", "Chest")
    for side, s in (("_L", 1), ("_R", -1)):
        links = [bones[f"Scarf{i + 1}{side}"] for i in range(SCARF_LINKS)]
        d, total = links[0][2], sum(x[3] for x in links)
        start, step = links[0][1], links[0][3]
        across = d.cross(V((0, 0, 1))).normalized()
        n, rows, verts, cuts = across.cross(d).normalized(), [], [], 12

        def soft(v, d=d, start=start, step=step, side=side):
            t = max(0.0, min((v - start).dot(d) / step - 0.5, SCARF_LINKS - 1.0))
            i = min(int(t), SCARF_LINKS - 2)
            k = t - i
            return {b: w for b, w in ((f"Scarf{i + 1}{side}", 1 - k), (f"Scarf{i + 2}{side}", k)) if w > 1e-4}

        for i in range(cuts + 1):
            t = i / cuts
            half = 0.030 * fat + 0.034 * fat * t
            c = start + d * total * t
            rows.append(range(len(verts), len(verts) + 4))
            verts += [c + across * half + n * 0.006, c - across * half + n * 0.006,
                      c - across * half - n * 0.006, c + across * half - n * 0.006]
        faces = stitch([list(r) for r in rows]) + [list(rows[0]), list(rows[-1])]
        mod.add((verts, faces), "Scarf", soft, True)


def headwear(m, p, hc, h, bones):
    """Hats, goggles and whiskers that tell the squad apart. Same module name as the helmet, so gear swaps alike."""
    at = lambda x, y, z: hc + V((x, y, z)) * h
    size = lambda x, y, z: V((x, y, z)) * h
    top, style = "Socket_Helmet", p["headwear"]
    if style == "beret":
        m.add(torus(at(0, .006, .068), (0, -.10, 1), .118 * h, .013 * h, 28, 8, squash=(1.04, 1)), "OliveDark", top)
        m.add(ellipsoid(at(-.022, .016, .100), size(.158, .150, .046), Matrix.Rotation(math.radians(-13), 3, "Y"), 24, 12), "Beret", top)
        badge(m, plane(at(.040, -.136, .098), (.017 * h, .004 * h, 0), (0, .006 * h, .017 * h)), top)
    elif style == "bandana":
        m.add(ellipsoid(at(0, .006, .006), size(.136, .131, .141), Matrix.Rotation(math.radians(-8), 3, "X"), 24, 8, span=(0, 66)), "Olive", top)
        m.add(torus(at(0, .006, .062), (0, .14, 1), .121 * h, .014 * h, 28, 8, squash=(1.05, 1)), "Camo1", top)
        m.add(ellipsoid(at(0, .142, .052), size(.026, .022, .024), seg=10, rings=6), "Camo1", top)
        for x, z in ((.062, .030), (-.056, .012)):   # short, and high enough to miss the wings
            q = [at(0, .142, .058), at(x * .5, .168, .046), at(x - .010, .186, .024 + z), at(x + .016, .182, .062 + z), at(x * .6, .164, .082)]
            m.add(slab(q, V((0, 1, .3)), .010 * h), "Camo1", top, True)
    elif style == "aviator":
        m.add(ellipsoid(at(0, .010, .002), size(.137, .131, .142), Matrix.Rotation(math.radians(-14), 3, "X"), 24, 10, span=(0, 84)), "Leather", top)
        for s in (1, -1):
            m.add(ellipsoid(at(s * .128, .040, -.050), size(.018, .044, .062), box=.7, seg=14, rings=8), "Leather", top)
    elif style == "headscarf":                       # a strip of red cloth knotted on top, with a curl of fur at the front
        m.add(ellipsoid(at(0, .012, .002), size(.139, .134, .143), Matrix.Rotation(math.radians(-16), 3, "X"), 24, 10, span=(0, 82)), "Scarf", top)
        m.add(torus(at(0, .008, .050), (0, .26, 1), .129 * h, .014 * h, 28, 8, squash=(1.05, 1)), "Scarf", top)
        knot = at(0, -.078, .142)
        m.add(ellipsoid(knot, size(.026, .022, .022), seg=10, rings=6), "Scarf", top)
        for s in (1, -1):
            q = [knot + size(s * x, y, z) for x, y, z in ((.010, 0, .004), (.040, -.010, .040), (.082, -.004, .052), (.078, .004, .018), (.040, .006, -.006))]
            m.add(slab(q, V((0, 1, .25)), .012 * h), "Scarf", top, True)
        for a, z in [(math.tau * (i + .5 * (row % 2)) / 14, z) for row, z in enumerate((.35, .62, .85)) for i in range(14)]:      # dots
            n = V((math.sqrt(1 - z * z) * math.sin(a), -math.sqrt(1 - z * z) * math.cos(a), z))
            if n.y > -.62:
                m.add(ellipsoid(at(0, .012, .002) + V((n.x * .139, n.y * .134, n.z * .143)) * h, .0085 * h, seg=6, rings=4), "Insignia", top)
        for i in range(3):
            m.add(torus(at(-.024 + .024 * i, -.126, .084 + .006 * (i == 1)), (1, .2 * (i - 1), 0), .011 * h, .0075 * h, 14, 6), "Chitin", top)
    elif style == "welder":                          # mask flipped up off the face
        tilt = Matrix.Rotation(math.radians(-78), 3, "X")
        mid = at(0, -.030, .134)
        for s in (1, -1):                            # hinge arms, so it reads as flipped up and not floating
            m.add(limb(at(s * .126, .004, .060), at(s * .118, -.020, .128), .013 * h, .012 * h, 8, 0), "Steel", top)
            m.add(ellipsoid(at(s * .130, .004, .060), size(.012, .022, .022), seg=10, rings=6), "Brass", top)
        for r, mat in ((1, "Steel"), (.93, "Brow")):        # a shell open towards his face, and its dark lining
            rows, verts = [], []
            for u, k in ((.0, 1), (.45, .97), (.75, .84), (.93, .55), (1, 0)):
                rows.append([len(verts) + j for j in range(1 if k == 0 else 28)])
                for j in range(1 if k == 0 else 28):
                    a = math.tau * j / 28
                    verts.append(mid + tilt @ size(.140 * r * k * spow(math.cos(a), .6), -.085 * r * u, .150 * r * k * spow(math.sin(a), .6)))
            m.add((verts, stitch(rows)), mat, top)
        m.add(ellipsoid(mid + tilt @ size(0, -.083, -.015), size(.070, .010, .030), tilt, 12, 6, box=.4), "Lens", top)
        m.add(torus(at(0, .004, .060), (0, .10, 1), .124 * h, .012 * h, 28, 8, squash=(1.06, 1)), "Leather", top)
    elif style == "headguard":                       # boxing style: brow, cheeks and nape, open on top
        m.add(torus(at(0, .004, .066), (0, .04, 1), .124 * h, .026 * h, 28, 10, squash=(1.08, 1.02)), "Pad", top)
        for s in (1, -1):
            m.add(ellipsoid(at(s * .134, .040, -.022), size(.024, .060, .078), box=.7, seg=14, rings=8), "Pad", top)
        m.add(ellipsoid(at(0, .122, -.006), size(.090, .024, .070), box=.7, seg=14, rings=8), "Pad", top)
        for x in (.045, -.045):
            pts = [at(x, math.cos(a) * -.118, .010 + math.sin(a) * .134) for a in (math.radians(20 + 20 * i) for i in range(8))]
            for q0, q1 in zip(pts, pts[1:]):
                m.add(limb(q0, q1, .016 * h, .016 * h, 8, 0), "Pad", top)
    if p["goggles"]:
        up = p["goggles"] == "up"
        for side, s in (("_L", 1), ("_R", -1)):
            _, c, d, r = bones["Eye" + side]
            spot, out, R = (at(s * .050, -.112, .088), V((s * .25, -.80, .58)), .040 * h) if up else (c + d.normalized() * r * .30, d, r * .98)
            m.add(torus(spot, out, R, R * .20, 20, 8), "Leather" if up else "Lens", top)
            if up:
                m.add(ellipsoid(spot, (R * .92, R * .92, R * .16), frame(out), 16, 6), "Lens", top)
        if up:
            m.add(torus(at(0, .006, .066), (0, .12, 1), .136 * h, .009 * h, 28, 6, squash=(1.03, 1)), "Brow", top)
    if p["moustache"]:
        # Two full wings that sweep down, out and up to waxed tips.
        k = float(p["moustache"])
        for s in (1, -1):
            pts = [at(s * x * k, y, z * k - .066 * (1 - k) * .4) for x, y, z in
                   ((.004, -.142, -.062), (.030, -.146, -.072), (.058, -.136, -.082), (.084, -.122, -.078), (.100, -.114, -.058), (.098, -.112, -.040))]
            for q0, q1, r0, r1 in zip(pts, pts[1:], (.019, .023, .019, .012, .006), (.023, .019, .012, .006, .002)):
                m.add(limb(q0, q1, r0 * h * k, r1 * h * k, 8, 0), "Whisker", "Head")


def character(p):
    """Modules for one preset, in unscaled units, plus the skeleton they bind to."""
    b = skeleton(p)
    w, h, girth = p["torso_width"], p["head_size"], p["limb_girth"]
    hc = b["Socket_Helmet"][1]
    body, eyes, gear = Module("Body"), Module("Eyes"), Module("Gear")

    # Torso and abdomen
    woman = p["womans_build"]                        # an adult figure: modest bust under a plate vest, narrow waist, wider hips
    wide = 1.22 if woman else 1
    if woman:
        body.add(lathe((0, .010, -.030), (0, 0, 1), [(0, 0), (.108, 0), (.098, .050), (.100, .090), (.122, .150), (.138, .210), (.130, .265), (.090, .305), (0, .330)], 20, squash=(w, .90)), "Olive", "Chest")
    else:
        body.add(ellipsoid((0, 0.01, 0.14), (0.150 * w, 0.130, 0.165), seg=20, rings=12), "Olive", "Chest")
    body.add(ellipsoid((0, 0.005, -0.045), (0.105 * w * wide, 0.095, 0.095)), "Camo1", "Hips")
    body.add(limb(b["Neck"][1] - V((0, 0, .03)), b["Head"][1] + V((0, 0, .03)), .05, .05), "ChitinLight", "Neck")
    a = p["abdomen_size"]
    for bone, n, r0 in (("Abdomen1", 2, 0.105), ("Abdomen2", 3, 0.100)) if p["abdomen"] else ():
        _, at, d, length = b[bone]
        d = d.normalized()
        for i in range(n):
            t = (i + 0.5) / n
            r = r0 * a * (1.0 if bone == "Abdomen1" else (1.0, 0.80, 0.52)[i])
            body.add(ellipsoid(at + d * length * t, (r, r * 0.92, 0.062 * a), frame(d)),
                     "ChitinLight" if i % 2 else "Chitin", bone)

    # Head, muzzle, antennae, eyes
    body.add(ellipsoid(hc, (0.125 * h, 0.120 * h, 0.130 * h), seg=20, rings=12), "Chitin", "Head")
    body.add(ellipsoid(hc + V((0, -0.092, -0.078)) * h, V((0.060, 0.046, 0.046)) * h * p["muzzle"], box=0.85), "Chitin", "Head")
    smile = p["soft_face"]
    for x0, x1, z0, z1 in ((-.026, 0, -.084, -.092), (0, .026, -.092, -.084)) if smile else ((-.034, 0, -.100, -.086), (0, .034, -.086, -.100)):    # set jaw
        front = -0.092 - .042 * p["muzzle"]
        body.add(limb(hc + V((x0, front, z0)) * h, hc + V((x1, front, z1)) * h, .007 * h, .007 * h, 6, 0), "Brow", "Head")
    for i in range(p["cheek_tufts"]):                # fur along the jaw and nape
        a = math.radians(-128 + 256 * (i + .5) / p["cheek_tufts"])
        for row, z, reach in ((0, -.062, .050), (1, -.096, .042)):
            out = V((math.sin(a + row * .11), -math.cos(a + row * .11), 0))
            root = hc + (out * (.098 - row * .022) + V((0, 0, z))) * h
            body.add(lathe(root, out + V((0, 0, -1.1)), [(0, 0), (.022 * h, 0), (0, reach * h)], 5), "Chitin", "Head", True)
    for i in range(p["crown_fur"]):                  # swept-back fur over a bare head, clear of the face
        z = 1 - 1.05 * (i + .5) / p["crown_fur"]
        a = i * math.pi * (3 - math.sqrt(5))
        n = V((math.sqrt(1 - z * z) * math.sin(a), -math.sqrt(1 - z * z) * math.cos(a), z))
        if n.y < -.30 and z < .80:
            continue
        reach = .052 + .030 * max(0, z) + .012 * math.sin(i * 2.4)
        root = hc + V((n.x * .118, n.y * .112, n.z * .122)) * h
        grey = abs(n.x) > .72 and z < .45            # temples
        body.add(lathe(root, n + V((0, .75, .10)), [(0, 0), (.021 * h, 0), (0, reach * h)], 5), "ChitinLight" if grey else "Chitin", "Head", True)
    for i in range(p["bob"]):                        # longer fur cut level with the jaw, open at the face
        a = math.radians(54 + 252 * (i + .5) / p["bob"])
        for row, z in ((0, .020), (1, -.030)):
            out = V((math.sin(a + row * .06), -math.cos(a + row * .06), 0))
            root = hc + (out * (.122 - row * .010) + V((0, 0, z))) * h
            body.add(lathe(root, out * (.34 - .1 * row) + V((0, 0, -1)), [(0, -.012 * h), (.021 * h, .012 * h), (.018 * h, .060 * h), (0, (.104 - .018 * row + .055 * max(0, math.cos(a))) * h)], 6), "Chitin", "Head", True)
    _, at, d, n = b["Antenna_L"]
    d, n = d.normalized(), n * p["antenna_length"]
    pts = [at - d * n * .25, at + d * n * .35, at + d * n * .8 + V((.012, -.014, 0)) * h,
           at + d * n * 1.1 + V((.035, -.045, 0)) * h, at + d * n * 1.15 + V((.055, -.090, 0)) * h]
    for i, (p0, p1) in enumerate(zip(pts, pts[1:])):
        body.pair(limb(p0, p1, (.0105 - .001 * i) * h, (.0095 - .001 * i) * h, 8), "Brow", "Antenna")
    for side, s in (("_L", 1), ("_R", -1)):
        _, c, d, r = b["Eye" + side]
        gaze = V((s * p["gaze_out"], -1, 0.02))
        part, mats = compound_eye(c, r, gaze, p["pupil_angle"], p["eye_density"])
        eyes.add(part, mats, "Eye" + side, True, wound=True)
        eyes.add(ellipsoid(c, r * .93, seg=20, rings=12), "EyeSeam", "Eye" + side)      # the facets leave the back open
        axis = V((-s * 0.10, 0.80, 0.60))
        outer = ellipsoid(c, r * 1.10, frame(axis), 20, 6, span=(0, 62))
        inner = ellipsoid(c, r * 1.03, frame(axis), 20, 6, span=(0, 62))
        o = len(outer[0])
        rim = [[o - 20 + j, o - 20 + (j + 1) % 20, 2 * o - 20 + (j + 1) % 20, 2 * o - 20 + j] for j in range(20)]
        shell = (outer[0] + inner[0], outer[1] + [[o + k for k in reversed(f)] for f in inner[1]] + rim)
        eyes.add(shell, "Chitin", "Lid" + side)
        brow = [c + V((s * x, y, z)) * r for x, y, z in (((-.58, -.84, .66), (.05, -.84, .76), (.74, -.66, .62)) if p["soft_face"] else
                                                         ((-.70, -.90, .26), (.05, -.99, .46), (.74, -.78, .44)))]
        for k in range(3) if p["soft_face"] else ():     # lashes at the outer corner
            root = c + V((s * (.70 + .11 * k), -.72 + .20 * k, .50 - .16 * k)) * r
            eyes.add(lathe(root, V((s * (.80 + .15 * k), -.45, .62 - .20 * k)), [(0, 0), (.11 * r, 0), (.07 * r, .26 * r), (0, (.66 - .08 * k) * r)], 6), "Brow", "Lid" + side)
        thin = .55 if p["soft_face"] else 1
        for q0, q1, g0, g1 in ((brow[0], brow[1], .15, .13), (brow[1], brow[2], .13, .07)):
            eyes.add(limb(q0, q1, g0 * r * thin, g1 * r * thin, 8), "Chitin", "Lid" + side)

    # Limbs
    def joint(stem, r0, r1, r2, sleeve, skin):
        (_, a0, _, _), (_, a1, d1, n1) = b[stem + "Upper_L"], b[stem + "Lower_L"]
        a2 = a1 + d1.normalized() * n1
        r0, r1, r2 = r0 * girth, r1 * girth, r2 * girth
        body.pair(limb(a0, a1, r0, r1), sleeve, stem + "Upper")
        body.pair(limb(a1, a2, r1 * 0.95, r2), skin, stem + "Lower")
        return a2, d1.normalized()

    wrist, d = joint("Arm", 0.046, 0.036, 0.030, "Forearm" if p["sleeveless"] else "Olive", "Olive" if p["long_sleeves"] else "Forearm")
    elbow = b["ArmLower_L"][1]
    if not p["sleeveless"]:
        body.pair(lathe(elbow - d * .012, d, [(0, 0), (.043 * girth, 0), (.045 * girth, .028), (0, .028)], 12), "OliveDark", "ArmLower")
    q = p["hand_size"]
    rot = frame(d, (0, 1, 0))
    body.pair(ellipsoid(wrist + d * .040 * q, (.034 * q, .044 * q, .042 * q), rot, box=0.6), "Glove", "Hand")
    for i in range(4):
        body.pair(ellipsoid(wrist + d * .066 * q + rot @ V((-.006, -.030 + .020 * i, 0)) * q,
                            (.018 * q, .0115 * q, .018 * q), rot, 8, 6), "Glove", "Hand")
    body.pair(ellipsoid(wrist + d * .036 * q + rot @ V((-.026, -.036, 0)) * q, .017 * q, seg=8, rings=6), "Glove", "Hand")
    body.pair(lathe(wrist - d * .035, d, [(.0, 0), (.036 * girth, 0), (.038 * q, .035), (0, .035)], 12), "Glove", "Hand")
    if p["mid_arms"]:
        wrist, d = joint("MidArm", 0.026, 0.021, 0.017, "Chitin", "Chitin")
        body.pair(ellipsoid(wrist + d * .020 * q, .026 * q, seg=10, rings=6), "ChitinLight", "MidHand")

    (_, hip, d0, n0), (_, knee, d, n1) = b["LegUpper_L"], b["LegLower_L"]
    d, k = d.normalized(), p["boot_size"]
    ankle, shaft = knee + d * n1, n1 * .50
    thigh = [(0, -.050), (.045, -.030)] + [((.058 - .002 * i) * girth, n0 * i / 7) for i in range(8)] + [(0, n0 + .036)]
    shin = [(0, -.034), (.034, -.022)] + [((.045 + .006 * math.sin(t * 3)) * girth, n1 * t) for t in (0, .12, .25, .38, .5)] + [(0, n1 * .52)]
    for bone, at, along, prof in (("LegUpper", hip, d0, thigh), ("LegLower", knee, d, shin)):
        part = lathe(at, along, prof, 14)
        body.add(*camo(part, 0), bone + "_L")
        body.add(*camo(mirror(part), 5), bone + "_R")
    body.pair(ellipsoid(knee + V((.004, -.040 * girth, -.004)), (.036 * girth, .020, .044), box=0.6, seg=14, rings=8), "Boot", "LegLower")
    body.pair(lathe(knee + d * (n1 - shaft), d, [(0, 0), (.043 * k, 0), (.045 * k, .012), (.040 * k, .016), (.037 * k, shaft), (0, shaft + .01)], 14), "Boot", "LegLower")
    for i in range(4):                               # laces
        c = knee + d * (n1 - shaft * (.18 + .2 * i)) + V((0, -.038 * k, 0))
        body.pair(limb(c + V((-.016 * k, 0, 0)), c + V((.016 * k, 0, 0)), .0045, .0045, 6, 0), "Leather", "LegLower")
    toe = b["Foot_L"][2]
    flat = V((toe.x, toe.y, 0)).normalized()
    body.pair(ellipsoid(ankle + flat * .032 * k + V((0, 0, -.010)), (.042 * k, .036 * k, .080 * k), frame(flat, (0, 0, 1)), box=0.75), "Boot", "Foot")
    body.pair(ellipsoid(ankle + flat * .032 * k + V((0, 0, -.040 * k)), (.045 * k, .012 * k, .084 * k), frame(flat, (0, 0, 1)), box=0.5), "Brow", "Foot")

    # Field gear: plate vest, webbing, belt and patches
    if woman:
        gear.add(lathe((0, .010, .030), (0, 0, 1), [(0, 0), (.112, .002), (.116, .050), (.134, .095), (.149, .150), (.140, .205), (.100, .235), (0, .245)], 20, squash=(w, .90)), "OliveDark", "Chest")
        gear.add(ellipsoid((0, -.088, .156), (.118 * w, .058, .056), seg=24, rings=12, box=.8), "OliveDark", "Chest")    # one covered panel
    else:
        gear.add(ellipsoid((0, 0.010, 0.120), (0.163 * w, 0.143, 0.135), seg=20, rings=10, box=0.85), "OliveDark", "Chest")
    for z, R in ((.050, .106), (.078, .110)) if woman else ((0.060, 0.140), (0.095, 0.147)):
        gear.add(torus((0, 0.010, z), (0, 0, 1), R, 0.0085, squash=(w * 1.12, 1.0)), "Camo3", "Chest")
    for x in (1, -1):
        pts = [V((x * .085 * w, -.118, .205 if woman else .185)), V((x * .088 * w, -.070, .262)), V((x * .085 * w, .050, .268)), V((x * .080 * w, .135, .190))]
        for p0, p1 in zip(pts, pts[1:]):
            gear.add(limb(p0, p1, .019, .019, 8, 0), "OliveDark", "Chest")
        if not woman:                                # chest pouches
            gear.add(ellipsoid((x * 0.082 * w, -0.136, 0.070), (0.036, 0.026, 0.036), box=0.45, seg=12, rings=8), "Leather", "Chest")
            gear.add(ellipsoid((x * 0.082 * w, -0.141, 0.090), (0.038, 0.026, 0.014), box=0.45, seg=12, rings=6), "Camo3", "Chest")
        for px, py, size in ((.112, -.040, 1.0), (.085, .078, .9)):
            gear.add(ellipsoid((x * px * w * wide, py, -0.045), V((0.030, 0.032, 0.040)) * size, box=0.45, seg=12, rings=8), "Leather", "Hips")
            gear.add(ellipsoid((x * px * w * wide, py, -0.018), V((0.032, 0.034, 0.014)) * size, box=0.45, seg=12, rings=6), "Camo3", "Hips")
    gear.add(torus((0, 0.003, -0.015), (0, 0, 1), 0.103, 0.018, squash=(w * wide, 0.93)), "Leather", "Hips")
    gear.add(ellipsoid((0, -0.108, -0.015), (0.026, 0.012, 0.022), box=0.5, seg=12, rings=6), "Brass", "Hips")
    up = .066 if woman else 0                        # the winged star sits on the collarbone
    gear.add(ellipsoid((0, -0.126 + up * .45, 0.160 + up), (0.062, 0.014, 0.030), box=0.35, seg=12, rings=6), "Olive", "Chest")
    badge(gear, plane((0, -0.141 + up * .45, 0.157 + up), (.0195, 0, 0), (0, 0, .0195)), "Chest")
    _, a0, ad, an = b["ArmUpper_L"]
    out = (V((1, 0, 0)) - ad * ad.x).normalized()
    for side, sx in () if p["shoulder_plates"] else (("_L", 1), ("_R", -1)):         # shoulder flags, union to the front on both arms
        flip = lambda v, sx=sx: V((sx * v.x, v.y, v.z))
        fn = plane(flip(a0 + ad * an * .42 + out * .044 * girth), (0, .030 * sx, 0), flip(-ad) * .020)
        for i in range(5):
            gear.add(decal(fn, *rect(-1, -1 + .4 * i, 1, -.6 + .4 * i), .003, 1), "Insignia" if i % 2 else "FlagRed", "ArmUpper" + side, True)
        gear.add(decal(fn, *(rect(-1, .1, -.1, 1) if sx > 0 else rect(.1, .1, 1, 1)), .005, 1), "FlagBlue", "ArmUpper" + side, True)
    if not p["field_gear"]:                          # plain: no pouches, badges, flags or brass
        gear = Module("Gear")
        gear.add(torus((0, 0.003, -0.015), (0, 0, 1), 0.103, 0.016, squash=(w, 0.93)), "OliveDark", "Hips")
    if p["dungarees"]:                               # bib, straps and turned-up cuffs, with a thread spool and safety pin to hand
        gear.add(ellipsoid((0, -.014, .096), (.138 * w, .112, .086), seg=24, rings=12, box=.7), "Camo1", "Chest")
        gear.add(ellipsoid((0, -.122, .100), (.046 * w, .012, .036), seg=14, rings=8, box=.4), "Camo3", "Chest")
        gear.add(lathe((0, .004, -.040), (0, 0, 1), [(0, 0), (.118, 0), (.114, .030), (.108, .075), (.112, .110), (0, .110)], 24, squash=(w * 1.10, .98)), "Camo1", "Hips")
        for s in (1, -1):
            pts = [V((s * .078 * w, -.112, .150)), V((s * .088 * w, -.096, .205)), V((s * .086 * w, -.040, .268)), V((s * .080 * w, .060, .262)), V((s * .060 * w, .125, .170))]
            for p0, p1 in zip(pts, pts[1:]):
                gear.add(limb(p0, p1, .016, .016, 8, 0), "Camo1", "Chest")
            gear.add(ellipsoid(pts[0] + V((0, -.016, 0)), (.015, .008, .015), seg=12, rings=6), "Brass", "Chest")
        _, at, along, n = b["LegLower_L"]
        along = along.normalized()
        gear.pair(lathe(at + along * n * .44, along, [(0, 0), (.052 * girth, 0), (.056 * girth, .010), (.054 * girth, n * .16), (0, n * .16)], 16), "Insignia", "LegLower")
        c = V((.108 * w * wide, -.052, -.050))
        gear.add(lathe(c, (0, 0, 1), [(0, 0), (.024, 0), (.024, .008), (.014, .010), (.014, .048), (.024, .050), (.024, .058), (0, .058)], 14), "Wood", "Hips")
        gear.add(lathe(c + V((0, 0, .010)), (0, 0, 1), [(0, 0), (.021, 0), (.021, .038), (0, .038)], 14), "FlagRed", "Hips")
        pin = V((-.112 * w * wide, -.056, -.040))
        for p0, p1 in ((V((0, 0, .030)), V((-.006, 0, -.050))), (V((.014, 0, .030)), V((.012, 0, -.045)))):
            gear.add(limb(pin + p0, pin + p1, .0045, .0045, 6, 0), "SteelBright", "Hips")
        gear.add(ellipsoid(pin + V((.007, 0, .032)), (.014, .007, .010), seg=10, rings=6), "SteelBright", "Hips")
        gear.add(torus(pin + V((.003, 0, -.050)), (0, 1, 0), .009, .0045, 12, 6), "SteelBright", "Hips")
    if p["chest_pad"]:
        gear.add(ellipsoid((0, -.010, .120), (.178 * w, .158, .140), seg=20, rings=10, box=.7), "Pad", "Chest")
        for stem, r, t in (("ArmLower", .046, .30), ("LegLower", .066, .16)):
            _, at, along, n = b[stem + "_L"]
            along = along.normalized()
            r *= girth
            gear.pair(lathe(at + along * n * t, along, [(0, 0), (r, .004), (r * 1.06, n * .25), (r, n * .5), (0, n * .5 + .004)], 14), "Pad", stem)
    if p["collar"]:                                  # open at the throat
        for x in (1, -1):
            pts = [V((x * .020, -.088, .268)), V((x * .062, -.050, .306)), V((x * .060, .042, .318)), V((0, .078, .318))]
            for p0, p1 in zip(pts, pts[1:]):
                gear.add(limb(p0, p1, .020, .020, 8, 0), "Olive", "Chest")
    for side, sx in (("_L", 1), ("_R", -1)) if p["rank_bars"] else ():
        fn = plane((sx * .128 * w, .010, .262), (.036, 0, -.020 * sx), (0, .030, 0))      # shoulder boards
        gear.add(decal(fn, *rect(-1, -1, 1, 1), .012, 1), "OliveDark", "Chest", True)
        for i in range(p["rank_bars"]):
            x = (i - (p["rank_bars"] - 1) / 2) * .62
            gear.add(decal(fn, *rect(x - .17, -.66, x + .17, .66), .017, 1), "Brass", "Chest", True)
    if p["dog_tags"]:
        for x in (.012, -.014):
            gear.add(limb((x * 4, -.112, .262), (x, -.158, .205), .0035, .0035, 6, 0), "Steel", "Chest")
            gear.add(ellipsoid((x, -.160, .190), (.013, .004, .022), box=.6, seg=12, rings=6), "Steel", "Chest")
    if p["backpack"]:                                # power pack low on the back, coil on top, clear of the wing roots
        gear.add(ellipsoid((0, .185, .020), (.095 * w, .060, .085), box=.35, seg=16, rings=10), "OliveDark", "Chest")
        gear.add(ellipsoid((0, .190, -.060), (.080 * w, .052, .036), box=.4, seg=16, rings=8), "Leather", "Chest")
        for x in (.115, -.115):
            gear.add(lathe((x * w, .175, -.055), (0, 0, 1), [(0, 0), (.030, 0), (.030, .120), (.016, .135), (0, .135)], 12), "Steel", "Chest")
        for i in range(5):
            gear.add(torus((0, .235, -.005 + i * .016), (0, 0, 1), .034, .009, 16, 6), "Copper", "Chest")
    if p["shoulder_plates"]:                         # rivet heads strapped on as armour
        _, at, along, n = b["ArmUpper_L"]
        up = (V((1, 0, 0)) - along.normalized() * along.normalized().x).normalized()
        spot = at + up * .020 * girth
        gear.pair(lathe(spot, up + V((0, 0, .55)), [(0, 0), (.066 * girth, 0), (.064 * girth, .012), (.050 * girth, .032), (.026 * girth, .044), (0, .047)], 20), "Steel", "ArmUpper")
        gear.pair(torus(spot + (up + V((0, 0, .55))).normalized() * .006, up + V((0, 0, .55)), .060 * girth, .008, 20, 6), "Leather", "ArmUpper")
    if p["hand_wraps"]:                              # floss wound from knuckles to elbow
        _, at, along, n = b["ArmLower_L"]
        along = along.normalized()
        for i in range(7):
            gear.pair(torus(at + along * n * (.34 + .11 * i), along + V((0, .22 * (-1) ** i, 0)), (.037 - .0012 * i) * girth, .0085 * girth, 16, 6), "Linen", "ArmLower")
        _, hand, _, _ = b["Hand_L"]
        rot = frame(along, (0, 1, 0))
        gear.pair(ellipsoid(hand + along * .052 * q, (.038 * q, .047 * q, .016 * q), rot, 14, 8, box=.6), "Linen", "Hand")
        for i in range(4):                           # steel studs over the knuckles
            gear.pair(ellipsoid(hand + along * .080 * q + rot @ V((-.006, -.030 + .020 * i, 0)) * q, .0105 * q, seg=8, rings=6), "SteelBright", "Hand")
    if p["bandolier"]:                               # a wide strap with spare straps and pouches, left shoulder to right hip
        pts = [V((x * w, y, z)) for x, y, z in ((.105, .030, .262), (.088, -.100, .215), (.030, -.150, .140), (-.045, -.150, .060), (-.100, -.090, .000))]
        for p0, p1 in zip(pts, pts[1:]):
            gear.add(limb(p0, p1, .021, .021, 8, 0), "Leather", "Chest")
        for t in (.15, .5, .85):
            c = pts[2].lerp(pts[3], t) + V((0, -.020, 0))
            gear.add(ellipsoid(c, (.016, .014, .026), frame(V((.5, 0, .85))), 10, 6), "Steel", "Chest")
    if p["gauntlet"]:                                # Jackpot's home-made gadget arm, on the left only
        _, at, along, n = b["ArmLower_L"]
        along = along.normalized()
        side = along.cross(V((0, 1, 0))).normalized()
        gear.add(lathe(at + along * n * .22, along, [(0, 0), (.046 * girth, 0), (.050 * girth, .012), (.045 * girth, n * .62), (0, n * .62)], 16), "Steel", "ArmLower_L")
        for i in range(4):
            gear.add(torus(at + along * n * (.34 + .09 * i), along, .049 * girth, .0075, 18, 6), "Copper", "ArmLower_L")
        out = V((.75, -.55, .35)).normalized()
        face = at + along * n * .52 + out * .052 * girth
        gear.add(lathe(face, out, [(0, 0), (.030, 0), (.032, .014), (.026, .018), (0, .018)], 16), "Brass", "ArmLower_L")
        gear.add(ellipsoid(face + out * .018, (.022, .022, .007), frame(out), 14, 6), "Lens", "ArmLower_L")
        gear.add(limb(at + along * n * .28 + out * .050 * girth, at + along * n * .10 + out * .105 * girth, .006, .004, 6, 0), "SteelBright", "ArmLower_L")
        gear.add(ellipsoid(at + along * n * .10 + out * .105 * girth, .011, seg=10, rings=6), "FlagRed", "ArmLower_L")
    if p["tools"]:                                   # spanner and driver on the belt, in front of the wings
        for x, y in ((.128, -.052), (-.128, -.052)):
            c = V((x * w, y, -.030))
            gear.add(limb(c, c + V((x * .12, -.004, -.110)), .0095, .0085, 8, 0), "SteelBright" if x > 0 else "FlagRed", "Hips")
            if x > 0:
                gear.add(torus(c + V((x * .13, -.004, -.128)), (0, 1, 0), .018, .0075, 14, 6), "SteelBright", "Hips")
            else:
                gear.add(limb(c + V((x * .12, -.004, -.110)), c + V((x * .18, -.004, -.165)), .0045, .0035, 6, 0), "SteelBright", "Hips")
    if p["lucky_seven"]:                             # brass coin with a seven, on the strap over his heart
        fn = plane((.070 * w, -.158, .176), (.030, .004, 0), (0, .006, .030))
        gear.add(decal(fn, [(math.cos(math.tau * i / 20), math.sin(math.tau * i / 20)) for i in range(20)], (0, 0), .009, 1), "Brass", "Chest", True)
        gear.add(decal(fn, [(-.48, .62), (.50, .62), (.50, .34), (.02, -.66), (-.32, -.66), (.12, .30), (-.48, .30)], (.25, .42), .014, 1), "FlagRed", "Chest", True)
    if p["shoulder_cord"]:                           # braided cord from the right shoulder to the buttons
        for drop in (0, .030):
            pts = [V((-.120 * w, -.060, .245)), V((-.128 * w, -.120, .190 - drop)), V((-.085 * w, -.158, .150 - drop)), V((-.030 * w, -.152, .205))]
            for p0, p1 in zip(pts, pts[1:]):
                gear.add(limb(p0, p1, .0075, .0075, 8, 0), "Brass", "Chest")
    if p["back_roll"]:                               # groundsheet on the belt, clear of the wing roots
        at = V((0, .150, .005))
        gear.add(limb(at + V((-.085 * w, 0, 0)), at + V((.085 * w, 0, 0)), .040, .040, 14, 0), "Camo1", "Hips")
        for x in (.055, -.055):
            gear.add(torus(at + V((x * w, 0, 0)), (1, 0, 0), .040, .007, 16, 6), "Leather", "Hips")
    mods = [body, eyes, gear]

    if p["headwear"] or p["goggles"] or p["moustache"]:
        m = Module("Helmet")
        headwear(m, p, hc, h, b)
        mods.append(m)
    if p["helmet"]:
        m, z = Module("Helmet"), p["helmet_size"]
        R = V((0.158, 0.168, 0.150)) * h * z
        tip = math.radians(p["helmet_tilt"])
        c = hc + V((0, 0.012, p["helmet_lift"])) * h
        prof = [(0, 1)] + [(math.sin(t), math.cos(t)) for t in (.18, .4, .65, .9, 1.15, 1.4)]
        prof += [(1.0, -0.02), (1.0 + p["helmet_rim"], -0.10), (1.015 + p["helmet_rim"], -0.14), (1.0 + p["helmet_rim"] * .5, -0.13), (.94, -0.02), (.90, .2), (.66, .62), (0, .88)]
        verts, faces = lathe((0, 0, 0), (0, 0, 1), prof, 32)
        out = []
        for v in verts:                              # small front peak and lower nape
            low = max(0.0, 0.35 - v.z)
            f = max(0.0, -v.y)
            out.append(V((v.x * R.x, (v.y - f * low * 0.45) * R.y, (v.z - low * p["helmet_nape"] * max(0, v.y) + low * 0.30 * f) * R.z)))
        mat3 = Matrix.Rotation(tip, 3, "X")
        m.add(([c + mat3 @ v for v in out], faces), "Olive", "Socket_Helmet")
        if p["helmet_style"] == "striped":
            on_shell = lambda q, lift: c + mat3 @ (V((q.x * R.x, q.y * R.y, q.z * R.z)) * (1 + lift / R.z))
            for x, mat in ((.27, "FlagBlue"), (.09, "Insignia"), (-.09, "FlagRed")):
                rows, verts = [], []
                for deg in range(20, 173, 8):        # front to back over the crown
                    a = math.radians(deg)
                    rows.append(list(range(len(verts), len(verts) + 4)))
                    for u, lift in ((x, -.004), (x, .004), (x - .18, .004), (x - .18, -.004)):
                        k = math.sqrt(1 - u * u)
                        verts.append(on_shell(V((u, -math.cos(a) * k, math.sin(a) * k)), lift))
                m.add((verts, stitch(rows) + [rows[0], rows[-1]]), mat, "Socket_Helmet", True)
            for sx in (1, -1):
                f = V((sx, -.62, .62)).normalized()
                right = V((0, 0, 1)).cross(f).normalized()
                up, size = f.cross(right), .27 * p["badge_size"]
                side_star = lambda u, v, lift, f=f, right=right, up=up: on_shell((f + right * u * size + up * v * size).normalized(), lift)
                m.add(decal(side_star, STAR, (0, 0), .006), "Insignia", "Socket_Helmet", True)
        else:
            winged_star(m, c, R, "front", -37 + p["helmet_tilt"], 0.31 * p["badge_size"], "Socket_Helmet")
            winged_star(m, c, R, "back", -24 - p["helmet_tilt"], 0.36 * p["badge_size"], "Socket_Helmet")
        if p["headset"]:
            for sx in (1, -1):
                m.add(ellipsoid(hc + V((sx * .150, .030, -.040)) * h, V((.020, .040, .046)) * h, box=.7, seg=14, rings=8), "OliveDark", "Head")
            boom = [hc + V(q) * h for q in ((.158, .010, -.066), (.140, -.105, -.110), (.062, -.158, -.104))]
            for q0, q1 in zip(boom, boom[1:]):
                m.add(limb(q0, q1, .005 * h, .005 * h, 6, 0), "Brow", "Head")
            m.add(ellipsoid(boom[-1], .014 * h, seg=8, rings=6), "Brow", "Head")
        mods.append(m)
    if p["scarf"]:
        m = Module("Scarf")
        scarf(m, p, b)
        mods.append(m)
    m = Module("Wings")
    wing(m, p, b)
    mods.append(m)
    m = Module("WingBlur")
    blur_fan(m, p, b, 50)
    mods.append(m)
    return b, mods


def body_length(p, bones):
    """Crown to abdomen tip, from the skeleton, so dressing never changes a character's scale."""
    _, at, d, n = bones["Abdomen2"]
    return bones["Socket_Helmet"][1].z + 0.130 * p["head_size"] - (at + d.normalized() * n).z


def generate(name):
    p = load_preset(name)
    bones, mods = character(p)
    scale = p["body_length"] / body_length(p, bones)
    rig = build_rig(p, bones, scale)
    obs = {m.name: m.build(rig, scale, p["palette"]) for m in mods}
    rig["body_length"] = p["body_length"]
    for side in ("_L", "_R"):                        # sole corners, for keeping boots on the floor
        g = obs["Body"].vertex_groups["Foot" + side].index
        pts = [v.co for v in obs["Body"].data.vertices if v.groups[0].group == g]
        lo, hi = ([f(q[i] for q in pts) for i in range(3)] for f in (min, max))
        rig["boot" + side] = [tuple(q) for q in pts if q.z < (lo[2] + hi[2]) / 2]
        rig["sole" + side] = [(x, y, lo[2]) for x in (lo[0], hi[0]) for y in (lo[1], hi[1])]
    return p, rig, obs, scale
