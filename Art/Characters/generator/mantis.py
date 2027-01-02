"""Evil Mantis for the game: a light, rigged version of the design Greg approved on January 2, 2027.

    python generator/mantis.py            # FBX and manifest
    python generator/mantis.py --check    # checks only

He has his own skeleton and clips, because his forelegs fold in three parts and he has wing covers, a robe and a
sash. Meshes, materials and the FBX export are shared with the flies. He faces -Y, up is +Z and his left is +X.
The origin is his chest, which is the point the fight moves and aims at.
"""
import hashlib
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy  # noqa: E402
from mathutils import Euler, Matrix, Vector  # noqa: E402

import build  # noqa: E402
import flygen  # noqa: E402
from flygen import Module, ellipsoid, frame, stitch, torus  # noqa: E402
from mantis_poses import (ABDOMEN, BONES, CHEST, CLIPS, COLLAR, COXA, ELBOW, FEMUR, FPS, FRONT, HEAD, HIP, KNOT, LINKS,  # noqa: E402
                          NECK, ORIGIN, PANEL, PANELS, SCALE, SHIN, SIDES, TAIL_DIR, TAILS, TIBIA, UP, WAIST, bake, pose_rig)

V = Vector
NAME = "EvilMantis"

flygen.MATERIALS.update({
    "MantisGreen": ((.060, .170, .020), .45, 1),
    "MantisDeep": ((.022, .075, .010), .5, 1),
    "MantisEdge": ((.34, .38, .050), .45, 1),
    "MantisBelly": ((.36, .40, .10), .55, 1),
    "MantisThorn": ((.30, .19, .050), .4, 1),
    "MantisClaw": ((.060, .030, .012), .3, 1),
    "MantisEye": ((.95, .38, .012), .12, 1),
    "MantisPupil": ((.008, .005, .004), .15, 1),
    "MantisRobe": ((.022, .020, .027), .8, 1),
    "MantisGold": ((.78, .48, .11), .3, 1),
    "MantisSash": ((.42, .012, .020), .75, 1),
    "MantisCover": ((.19, .31, .045), .45, 1),
    "MantisVein": ((.42, .48, .11), .5, 1),
    "MantisWing": ((.62, .70, .30), .2, .42),
})

# ------------------------------------------------------------------ meshes
def curve(points, t):
    """Catmull-Rom through the points."""
    k = min(int(t * (len(points) - 1)), len(points) - 2)
    u = t * (len(points) - 1) - k
    a, b, c, d = (points[max(0, min(len(points) - 1, k + i))] for i in (-1, 0, 1, 2))
    return .5 * ((2 * b) + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)


def sweep(points, radii, up=UP, n=8, seg=10, shape=None, cap=True):
    """A tube with an oval section. radii are single numbers or (across, along up)."""
    points = [V(p) for p in points]
    radii = [V((r, r, 0)) if isinstance(r, (int, float)) else V((*r, 0)) for r in radii]
    c = [curve(points, i / n) for i in range(n + 1)]
    verts, rows = [], []
    for i in range(n + 1):
        t = (c[min(i + 1, n)] - c[max(i - 1, 0)]).normalized()
        s = t.cross(V(up))
        s = s.normalized() if s.length > 1e-4 else V((1, 0, 0))
        u, r = s.cross(t), curve(radii, i / n)
        rows.append(list(range(len(verts), len(verts) + seg)))
        for j in range(seg):
            a = j * math.tau / seg
            k = shape(a, i / n) if shape else 1
            verts.append(c[i] + (s * math.cos(a) * max(r.x, .0005) + u * math.sin(a) * max(r.y, .0005)) * k)
    if cap:
        rows = [[len(verts)]] + rows + [[len(verts) + 1]]
        verts += [c[0], c[n]]
    return verts, stitch(rows)


def thorn(mod, at, d, length, r, name, mat="MantisThorn"):
    d = V(d).normalized()
    rot = frame(d)
    verts = [V(at) + rot @ V((r * math.cos(a), r * math.sin(a), 0)) for a in (math.tau * i / 4 for i in range(4))] + [V(at) + d * length]
    mod.add((verts, [[i, (i + 1) % 4, 4] for i in range(4)] + [[3, 2, 1, 0]]), mat, name)


def skin(mod, part, name):
    mod.add(part, "MantisGreen", name)


def body(mod):
    torso = lambda v: {"Hips": 1.0} if v.z < 1.34 else {"Chest": 1.0} if v.z > 1.58 else \
        {"Hips": 1 - (v.z - 1.34) / .24, "Chest": (v.z - 1.34) / .24}
    fold = lambda a, t: 1 + .018 * math.sin(a * 5 + t * 9) * (t < .5)
    mod.add(sweep([HIP - UP * .02, WAIST, CHEST, CHEST.lerp(COLLAR, .55), COLLAR, COLLAR.lerp(NECK, .30)],
                  [(.178, .158), (.128, .116), (.212, .160), (.190, .142), (.100, .096), (.104, .102)], FRONT, 18, 20, fold), "MantisRobe", torso)
    for at, r, tube in ((COLLAR.lerp(NECK, .30), .104, .011), (COLLAR + UP * .01, .102, .007)):
        mod.add(torus(at, NECK - COLLAR, r, tube, 18, 5), "MantisGold", "Chest")
    skin(mod, sweep([COLLAR - UP * .05, COLLAR.lerp(NECK, .5), HEAD], [.070, .054, .062], FRONT, 5, 10), "Neck")
    # Placket, four knotted fasteners and the gold insect badge
    front = lambda t: curve([HIP, WAIST, CHEST, COLLAR], t) - UP * 0 + FRONT * (curve([V((x, 0, 0)) for x in (.158, .116, .160, .096)], t).x + .008)
    mod.add(sweep([front(t) for t in (.34, .5, .66, .82, 1)], [.0065] * 5, (1, 0, 0), 10, 5), "MantisGold", torso)
    for t in (.48, .62, .76, .90):
        mod.add(ellipsoid(front(t) + FRONT * .006, .016, seg=6, rings=4), "MantisGold", torso)
        for g in (1, -1):
            mod.add(torus(front(t) + V((g * .037, .003, 0)), FRONT, .017, .0055, 10, 4), "MantisGold", torso)
    pin = front(.70) + V((.098, .020, 0))
    mod.add(ellipsoid(pin, (.010, .008, .036), seg=6, rings=5), "MantisGold", "Chest")
    for g in (1, -1):
        mod.add(ellipsoid(pin + V((g * .028, 0, -.006)), (.028, .006, .012), Matrix.Rotation(g * .65, 3, "Y"), 8, 4), "MantisGold", "Chest")
    # Ringed abdomen
    def along(v):
        d = [(v - ABDOMEN[i]).length for i in range(len(ABDOMEN))]
        k = min(range(len(d)), key=d.__getitem__)
        return {"Abdomen1": 1.0} if k < 2 else {"Abdomen1": .5, "Abdomen2": .5} if k == 2 else {"Abdomen2": .5, "Abdomen3": .5} if k == 3 else {"Abdomen3": 1.0}
    mod.add(sweep(ABDOMEN, [.10, (.150, .135), (.150, .130), (.100, .085), (.022, .020)], UP, 24, 12, lambda a, t: 1.03 - .07 * ((t * 8) % 1)), "MantisBelly", along)
    # Sash round the waist, with its knot
    for k in range(3):
        mod.add(torus(HIP + UP * (.085 - .045 * k), (0, .04 * (k - 1), 1), .172, .030, 20, 6, (1.05, .96)), "MantisSash", "Hips")
    mod.add(ellipsoid(KNOT, (.055, .042, .050), seg=10, rings=6), "MantisSash", "Hips")


def head(mod, eyes):
    k = 1.62
    at = lambda x, y, z: HEAD + V((x, -z, y)) * k     # x to his left, y up, z forward
    turn = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))
    rows, verts, seg, rings = [], [], 28, 24
    prof = [V(q) for q in ((.150, .060, .015), (.138, .140, .050), (.095, .172, .080), (.03, .150, .100), (-.045, .112, .112), (-.115, .078, .108),
                           (-.165, .054, .094), (-.205, .032, .076), (-.232, .010, .052))]
    back = [V((q, 0, 0)) for q in (.05, .085, .100, .095, .075, .050, .030, .014, 0)]
    for i in range(rings + 1):
        (y, w, f), b = curve(prof, i / rings), curve(back, i / rings).x
        rows.append(list(range(len(verts), len(verts) + seg)))
        for j in range(seg):
            a = math.tau * j / seg
            c, s = math.cos(a), math.sin(a)
            z = max(f, .004) * s * (1 - .2 * c * c) if s > 0 else max(b, .004) * s
            x = w * flygen.spow(c, .85)
            if s > 0:                                # a ridge down the face, a hollow on each side, and the mouth plates
                z += .018 * math.exp(-(x / .030) ** 2) * (y < .08) - .024 * math.exp(-((abs(x) - .052) / .022) ** 2 - ((y + .03) / .09) ** 2)
                z -= .010 * math.exp(-((y + .118 - .35 * abs(x)) / .010) ** 2)
            verts.append(at(x, y, z))
    rows = [[len(verts)]] + rows + [[len(verts) + 1]]
    verts += [at(0, .152, 0), at(0, -.234, .02)]
    skin(mod, (verts, stitch(rows)), "Head")
    for s, side in SIDES:
        c = at(s * .124, .046, .034)
        rot = turn @ Euler((-.12, s * .58, -s * .72)).to_matrix()
        r = V((.064, .118, .064)) * k
        eyes[side].add(ellipsoid(c, r, rot, 20, 14), "MantisEye", "Head")
        mod.add(ellipsoid(c + rot @ V((s * .002, -r.y * .16, r.z * .985)), (.011, .021, .006), rot, 8, 6), "MantisPupil", "Head")
        mod.add(*lid(c, r, rot, s), "Head")
        brow = [at(s * .016, -.030, .118), at(s * .050, .028, .118), at(s * .098, .098, .098), at(s * .158, .160, .062), at(s * .192, .188, .020)]
        mod.add(sweep(brow, [.012, .026, .028, .023, .005], FRONT, 10, 8), "MantisEdge", "Head")
        root = BONES["Antenna" + side][1]
        mod.add(ellipsoid(root, .022, seg=8, rings=5), "MantisEdge", "Head")
        mod.add(sweep([root, root + V((s * .12, -.10, .30)), root + V((s * .36, -.04, .50)), root + V((s * .72, .12, .50)), root + V((s * 1.0, .30, .28))],
                      [.013, .011, .009, .007, .002], FRONT, 20, 5), "MantisThorn", "Antenna" + side)
        mod.add(sweep([at(s * .040, -.168, .070), at(s * .046, -.212, .078), at(s * .010, -.258, .066)], [.021, .017, .002], FRONT, 6, 7), "MantisThorn", "Head")
        mod.add(sweep([at(s * .062, -.125, .050), at(s * .070, -.160, .070), at(s * .058, -.188, .080)], [.009, .008, .003], FRONT, 4, 5), "MantisEdge", "Head")
    for x, y in ((0, .118), (-.018, .096), (.018, .096)):
        mod.add(ellipsoid(at(x, y, .090), .012, seg=6, rings=4), "MantisEye", "Head")


def lid(c, r, rot, s):
    """Heavy lids: a shell round the eye with a slanted slit. Each row runs from one edge of the slit round the back to the other."""
    verts, rows, cols, n = [], [], 20, 14
    for i in range(n + 1):
        y = -math.cos(math.pi * (i + .15) / (n + .3))
        rho, k = math.sqrt(1 - y * y), max(0, 1 - 1.25 * y * y)
        inner, outer = (math.asin(max(-1, min(1, q * k / rho))) for q in (-.46, .66))
        row = []
        for size, order in ((1.15, range(cols + 1)), (.97, range(cols, -1, -1))):
            for j in order:
                a = outer + (math.tau - outer + inner) * j / cols
                row.append(len(verts))
                verts.append(c + rot @ V((s * rho * math.sin(a) * r.x * size, y * r.y * size, rho * math.cos(a) * r.z * size)))
        rows.append(row)
    faces = stitch(rows) + [rows[0], rows[-1][::-1]]
    edge = {cols, 2 * cols + 1}                      # the strips between the two shells are the rims
    mats = ["MantisEdge" if f < n * (2 * cols + 2) and f % (2 * cols + 2) in edge else "MantisGreen" for f in range(len(faces))]
    return (verts, faces), mats


DEPTH = [V((x, 0, 0)) for x in (.056, .122, .146, .104, .048)]


def arm(mod, s, side):
    """The raptorial foreleg: coxa, a blade of a femur with two rows of spines, and a tibia that ends in a hook."""
    at, d, inn, c = BONES["Coxa" + side][1], V((s, 0, 0)), V((0, 0, -1)), V((0, -1, 0))
    coxa, femur, tibia = ("%s%s" % (b, side) for b in ("Coxa", "Femur", "Tibia"))
    el, wr = at + d * COXA, BONES["Tibia" + side][1]
    tr = el + d * ELBOW
    mod.add(ellipsoid(at, (.092, .105, .105), seg=14, rings=8), "MantisRobe", coxa)
    mod.add(sweep([at, at + d * .04, at + d * .10], [(.090, .100), (.088, .096), (.084, .090)], inn, 3, 14), "MantisRobe", coxa)
    mod.add(torus(at + d * .10, d, .086, .011, 18, 5), "MantisGold", coxa)
    skin(mod, sweep([at + d * .04, at + d * .18, at + d * .36, el], [(.064, .068), (.052, .062), (.040, .048), (.048, .052)], inn, 8, 10), coxa)
    skin(mod, ellipsoid(el, .056, seg=10, rings=7), coxa)
    spots = [tr - d * .03, tr + d * .10 - inn * .02, tr + d * .27 - inn * .03, tr + d * .46 - inn * .018, wr]
    blade = sweep(spots, [(.042, .056), (.060, .122), (.062, .146), (.050, .104), (.036, .048)], inn, 16, 14)
    mod.add(*edged(blade, inn, femur))
    skin(mod, ellipsoid(wr, .046, seg=10, rings=7), femur)
    bow = lambda t: wr + d * TIBIA * t - inn * .060 * math.sin(math.pi * t)
    mod.add(*edged(sweep([bow(0), bow(.33), bow(.7), bow(1)], [(.034, .044), (.034, .078), (.028, .064), (.020, .034)], inn, 12, 10), inn, tibia))
    mod.add(sweep([bow(.93), bow(1) + d * .055 + inn * .012, bow(1) + d * .105 + inn * .062, bow(1) + d * .110 + inn * .135],
                  [(.020, .036), (.017, .026), .014, .0015], c, 8, 7), "MantisThorn", tibia)
    for g in (1, -1):
        for k in range(7):
            t = .17 + .11 * k
            big = k % 2 == 0
            thorn(mod, tr + d * FEMUR * t - inn * .02 + inn * curve(DEPTH, t).x * .80 + c * g * .030, inn + c * g * .28 + d * .22, .105 if big else .060, .017 if big else .012, femur)
    for k in range(7):
        t = .15 + .11 * k
        thorn(mod, bow(t) + inn * (.036 + .022 * math.sin(math.pi * t)), inn + d * .45, .055 + .008 * k, .013, tibia)
    for k in range(9):
        t = .10 + .09 * k
        thorn(mod, tr + d * FEMUR * t - inn * (.022 * math.sin(math.pi * t) + curve(DEPTH, t).x * .95), -inn + d * .7, .045, .007, femur)
    q, td = bow(.90) - inn * .018, (d * .75 - inn * .65).normalized()
    for k, n in enumerate((.08, .05, .05)):
        mod.add(sweep([q, q + td * n * .8, q + td * n], [.012 - .002 * k, .010 - .002 * k, .014 - .002 * k], c, 3, 5), "MantisEdge", tibia)
        q += td * n


def edged(part, inn, name):
    """Skin whose inner edge, where the spines are, is yellow green and whose outer ridge is dark, as on the design."""
    verts, faces = part
    mid = [V((sum(verts[k].x for k in f), sum(verts[k].y for k in f), sum(verts[k].z for k in f))) / len(f) for f in faces]
    mats = []
    for m in mid:
        row = [q.dot(inn) for q in mid if abs(q.x - m.x) < .03]
        k = (m.dot(inn) - min(row)) / max(1e-6, max(row) - min(row))
        mats.append("MantisEdge" if k > .80 else "MantisDeep" if k < .14 else "MantisGreen")
    return part, mats, name


def leg(mod, s, side):
    hip, knee, ankle = (BONES[b + side][1] for b in ("Thigh", "Shin", "Foot"))
    u, w, c = V((0, 0, -1)), FRONT, V((1, 0, 0))
    thigh, shin, foot = (b + side for b in ("Thigh", "Shin", "Foot"))
    skin(mod, ellipsoid(hip, (.074, .074, .074), seg=12, rings=8), thigh)
    skin(mod, sweep([hip, hip + u * .16 + w * .012, hip + u * .40, hip + u * .62, knee], [(.074, .082), (.102, .124), (.078, .092), (.046, .052), (.052, .058)], w, 12, 12), thigh)
    skin(mod, ellipsoid(knee, (.064, .062, .064), seg=10, rings=7), thigh)
    skin(mod, sweep([knee, knee + u * .11, knee + u * .44, ankle - u * .03, ankle], [(.052, .056), (.042, .048), (.034, .038), (.036, .038), (.046, .046)], w, 10, 9), shin)
    for i in range(6):
        thorn(mod, knee + u * SHIN * (.30 + .11 * i) - w * .025, -w + u * .55, .05, .009, shin)
    q = ankle
    for i, n in enumerate((.115, .060, .060, .065)):
        mod.add(sweep([q, q + w * n * .75, q + w * n], [.031 - .003 * i, .027 - .003 * i, .037 - .004 * i], UP, 3, 8), "MantisEdge" if i else "MantisGreen", foot)
        q = q + w * n
    for g in (1, -1):
        mod.add(sweep([q - w * .01, q + w * .045 + c * g * .030 + UP * .010, q + w * .085 + c * g * .040 - UP * .022], [.016, .012, .001], UP, 4, 5), "MantisClaw", foot)


def plate(grid, thick):
    """A thin closed sheet from rows of points."""
    m, n = len(grid), len(grid[0])
    normal = lambda i, j: (grid[min(i + 1, m - 1)][j] - grid[max(i - 1, 0)][j]).cross(grid[i][min(j + 1, n - 1)] - grid[i][max(j - 1, 0)])
    verts = []
    for g in (.5, -.5):
        for i in range(m):
            for j in range(n):
                v = normal(i, j)
                verts.append(grid[i][j] + (v.normalized() if v.length > 1e-9 else V((0, 0, 0))) * thick * g)
    o, at = m * n, lambda i, j: i * n + j
    faces = [[at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)] for i in range(m - 1) for j in range(n - 1)]
    faces += [[k + o for k in reversed(f)] for f in faces]
    rim = [at(0, j) for j in range(n)] + [at(i, n - 1) for i in range(1, m)] + [at(m - 1, j) for j in range(n - 2, -1, -1)] + [at(i, 0) for i in range(m - 2, 0, -1)]
    faces += [[a, b, b + o, a + o] for a, b in zip(rim, rim[1:] + rim[:1])]
    return verts, faces


def robe(mod):
    for name, a0 in PANELS.items():
        top, half = BONES["Robe" + name][1], 39
        grid = []
        for i in range(9):
            t = i / 8
            row = []
            for j in range(11):
                u = j / 10 * 2 - 1
                a = math.radians(a0 + half * u)
                r = V((math.sin(a), -math.cos(a), 0))
                flare = 1 + .85 * t + (.07 * math.sin(u * 7.5 + a0) * t)
                lay = .010 if name[0] == "S" else .024 if name == "F_L" else 0      # the side panels lie under the others
                row.append(HIP + V((r.x * (.172 - lay + .012) * flare, r.y * (.152 - lay + .012) * flare, .07 - (PANEL + .04) * t * (1 - .05 * u * u))))
            grid.append(row)
        split = top.z - PANEL * .5

        def soft(v, name=name, split=split):
            k = max(0.0, min(1.0, .5 - (v.z - split) / .22))
            return {b: w for b, w in (("Robe" + name, 1 - k), ("Hem" + name, k)) if w > 1e-4}
        mod.add(plate(grid, .014), "MantisRobe", soft)
        edge = [r[0] for r in grid] + grid[-1][1:-1] + [r[-1] for r in reversed(grid)]
        mod.add(sweep(edge, [.011] * len(edge), (.3, .2, 1), len(edge) - 1, 5), "MantisGold", soft)
    for name, (x, length) in TAILS.items():
        start, across = BONES[f"Sash{name}1"][1], TAIL_DIR.cross(FRONT).normalized()
        face = across.cross(TAIL_DIR)
        grid = [[start + TAIL_DIR * length * i / 12 + across * (.034 + .046 * i / 12) * u + face * .012 * math.cos(u * 4 + i) for u in (-1, -.33, .33, 1)] for i in range(13)]

        def link(v, name=name, start=start, step=length / LINKS):
            t = max(0.0, min((v - start).dot(TAIL_DIR) / step - .5, LINKS - 1.0))
            i = min(int(t), LINKS - 2)
            return {b: w for b, w in ((f"Sash{name}{i + 1}", 1 - t + i), (f"Sash{name}{i + 2}", t - i)) if w > 1e-4}
        mod.add(plate(grid, .012), "MantisSash", link)


def wings(mod):
    for s, side in SIDES:
        _, at, d, _, up = BONES["Cover" + side]
        out = d.cross(up)
        out = out if out.x * s > 0 else -out
        width = lambda t: (.045 + .15 * math.sin(math.pi * min(1, t * .9 + .07)) ** .7) * (1 if t < .9 else max(.12, math.sqrt(max(0, (1 - t) / .1))))
        point = lambda t, u: at + d * 1.50 * t + out * s * 0 + out * width(t) * u + up * (.10 * math.sin(math.pi * t) + .03 - .085 * max(0, u) ** 2)
        mod.add(plate([[point(i / 14, j / 6 * 1.25 - .25) for j in range(7)] for i in range(15)], .010), "MantisCover", "Cover" + side)
        for u in (-.15, .3, .65, .98):
            mod.add(sweep([point(t, u) + up * .006 for t in (.02, .2, .4, .6, .8, .97)], [.008 if u < .9 else .011] * 6, out, 10, 4), "MantisVein", "Cover" + side)
        _, at, d, _, up = BONES["Wing" + side]
        back = up.cross(d)
        back = back if back.y > 0 else -back
        rim = [(1.50 - .012 * a * .5, a) for a in range(0, 81, 8)]
        tip = [at + (d * math.cos(math.radians(a)) + back * math.sin(math.radians(a))) * n * (1 + .04 * (k % 2)) for k, (n, a) in enumerate(rim)]
        mod.add(plate([[at.lerp(q, t) + up * .03 * math.sin(t * math.pi) for q in tip] for t in (.04, .35, .7, 1)], .005), "MantisWing", "Wing" + side, True)
        for k in range(0, len(tip), 2):
            mod.add(sweep([at.lerp(tip[k], t) + up * .03 * math.sin(t * math.pi) for t in (.03, .35, .7, .99)], [.011 if k == 0 else .006] * 4, up, 5, 4), "MantisVein", "Wing" + side)


def generate():
    """The rig and its meshes. Each eye is a mesh of its own, because the fight colours them."""
    mods = {n: Module(n) for n in ("Body", "Costume", "Wings", "Eye_L", "Eye_R")}
    body(mods["Body"])
    head(mods["Body"], {"_L": mods["Eye_L"], "_R": mods["Eye_R"]})
    for s, side in SIDES:
        arm(mods["Body"], s, side)
        leg(mods["Body"], s, side)
    robe(mods["Costume"])
    wings(mods["Wings"])
    for m in mods.values():
        m.verts = [v - ORIGIN for v in m.verts]
    rig = flygen.build_rig({"name": NAME}, {n: (b[0], b[1] - ORIGIN, b[2], b[3]) for n, b in BONES.items()}, SCALE)
    return rig, {n: m.build(rig, SCALE, {}) for n, m in mods.items()}


# ------------------------------------------------------------------ checks and export
def reach(rig, side, part="Tibia", length=TIBIA + .110):
    """Where a hook or a boot ends, from the origin in game units: to his right, up and ahead."""
    _, at, d, _, inn = BONES[part + side]
    p = (at + d * length + inn * (.135 if part == "Tibia" else 0) - ORIGIN) * SCALE
    b = rig.pose.bones[part + side]
    q = b.matrix @ b.bone.matrix_local.inverted() @ p
    return [round(x, 3) for x in (-q.x, q.z, -q.y)]


def main(args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    rig, obs = generate()
    tris = {n: sum(len(f.vertices) - 2 for f in o.data.polygons) for n, o in obs.items()}
    loops = 0
    for clip, (loop, keys) in CLIPS.items():
        if loop:
            pose_rig(rig, clip, 0)
            a = [b.matrix.copy() for b in rig.pose.bones]
            pose_rig(rig, clip, keys[-1][0])
            loops = max([loops] + [abs(x - y) for m, b in zip(a, rig.pose.bones) for p, q in zip(m, b.matrix) for x, y in zip(p, q)])
    strikes = {}
    for clip, side, t in (("Swing", "_L", 1.05), ("LongSwing", "_L", 1.05), ("SecondSwing", "_R", 1.4)):
        pose_rig(rig, clip, t)
        strikes[clip] = reach(rig, side)
    pose_rig(rig, "Counter", .12)
    strikes["Counter"] = reach(rig, "_R", "Foot", .36)
    tests = {"loops_close": loops < 1e-3, "strikes_reach_ahead": all(r[2] > .9 and abs(r[0]) < .45 for r in strikes.values()),
             "light_enough": sum(tris.values()) < 24000,
             "all_weights_have_bones": all(g.name in rig.data.bones for o in obs.values() for g in o.vertex_groups)}
    info = {"preset": NAME, "blender": bpy.app.version_string, "geometry": build.fingerprint(obs), "triangles": tris, "triangles_total": sum(tris.values()),
            "bones": [b.name for b in rig.data.bones], "clips": {c: k[-1][0] for c, (_, k) in CLIPS.items()}, "loops": [c for c, (q, _) in CLIPS.items() if q],
            "strikes": strikes,
            "materials": [{"name": m.name, "rgba": [*flygen.MATERIALS[m.name][0], flygen.MATERIALS[m.name][2]], "roughness": flygen.MATERIALS[m.name][1]}
                          for m in sorted({m for o in obs.values() for m in o.data.materials}, key=lambda m: m.name)], "checks": tests}
    if "--check" not in args:
        pose_rig(rig, None, 0)
        before = {"bones": set(info["bones"]), "size": {n: o.dimensions.copy() for n, o in obs.items()}, "props": {}, "verts": {}}
        for clip in CLIPS:
            bake(rig, clip)
        build.poses.CLIPS = CLIPS                    # the shared checks read clip lengths from here
        before["motion"] = build.motion(rig, bpy.data.actions, CLIPS)
        folder = build.MODELS / NAME
        folder.mkdir(parents=True, exist_ok=True)
        path = folder / f"{NAME}.fbx"
        build.drop_still_curves()
        rig.animation_data.action = bpy.data.actions["Hover"]
        bpy.context.scene.frame_set(0)
        build.write_fbx(path, .2)            # twice the size of a fly, so the same error shows twice as much
        info["checks"].update(build.reimport(path, before, CLIPS))
        (build.OUT / f"{NAME}.json").write_text(json.dumps(info, indent=1) + "\n")
    print(NAME, info["geometry"], tris, sum(tris.values()), "tris", strikes, tests)
    print("PASS" if all(info["checks"].values()) else "FAIL")
    return 0 if all(info["checks"].values()) else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
