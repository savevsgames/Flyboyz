"""Automated checks on generated characters. Returns data; build.py decides pass or fail."""
import math

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import poses


def _trees(rig, obs, dg):
    """World-space surface per module, with the head, body core and limbs split out of Body."""
    out = {}
    for name in ("Wings", "Helmet", "Scarf", "Body"):
        if name not in obs:
            continue
        ob = obs[name]
        ev = ob.evaluated_get(dg)
        me = ev.to_mesh()
        groups = [g.name for g in ob.vertex_groups]
        vs = [ev.matrix_world @ v.co for v in me.vertices]
        parts = {}
        for f in me.polygons:
            b = groups[me.vertices[f.vertices[0]].groups[0].group]
            key = name
            if name == "Body":
                key = "Arms" if b.startswith(("Arm", "Hand", "Mid")) else "Legs" if b.startswith(("Leg", "Foot")) else b
            elif name == "Scarf":                    # the wrap and first link pass between the wing roots
                key = "ScarfWrap" if b in ("Chest", "Scarf1_L", "Scarf1_R") else "ScarfTails"
            parts.setdefault(key, []).append(tuple(f.vertices))
        for k, fs in parts.items():
            out[k] = BVHTree.FromPolygons(vs, fs)
        ev.to_mesh_clear()
    return out


def wing_contacts(rig, obs, size):
    """Share of sampled frames in which the wings pass through each part, per clip."""
    report = {}
    for clip, (_, keys) in poses.CLIPS.items():
        frames = range(0, round(keys[-1][0] * poses.FPS) + 1, 2)
        hits = {}
        for f in frames:
            turns, lift = poses.sample(rig, clip, f / poses.FPS)
            poses.apply(rig, turns, lift * size)
            bpy.context.view_layer.update()
            t = _trees(rig, obs, bpy.context.evaluated_depsgraph_get())
            for k in ("Helmet", "Head", "Arms", "Legs", "ScarfTails"):
                if k in t and t["Wings"].overlap(t[k]):
                    hits[k] = hits.get(k, 0) + 1
        report[clip] = {k: round(n / len(frames), 2) for k, n in hits.items()}
    return report



def contacts(rig, size):
    """Where each strike lands relative to the flight pivot, in Unity axes, and how true it aims."""
    out = {}
    for clip, m in poses.MOVES.items():
        turns, lift = poses.sample(rig, clip, m["contacts"][0])
        poses.apply(rig, turns, lift * size)
        bpy.context.view_layer.update()
        p = sole_point(rig) if m["tip"] == "Feet" else tip_point(rig, m["tip"])
        at, aim = (-p.x, p.z, -p.y), m["toward"]
        reach = sum(a * b for a, b in zip(at, aim))
        out[clip] = {"toward": aim, "contact": [round(a, 3) for a in at], "reach": round(reach, 3),
                     "aim_error_deg": round(math.degrees(math.acos(min(1, reach / p.length))), 1),
                     "contact_times": m["contacts"], "travel": m["travel"], "lift": m["lift"], "past": m["past"],
                     "length": poses.CLIPS[clip][1][-1][0]}
    return out


def tip_point(rig, tip):
    tips = ("Hand_L", "Hand_R") if tip == "Hands" else (tip,)
    return sum((rig.pose.bones[b].tail for b in tips), Vector()) / len(tips)


def sole_point(rig):
    """Middle of both soles, where they meet a surface."""
    pts = [rig.pose.bones["Foot" + s].matrix @ rig.data.bones["Foot" + s].matrix_local.inverted() @ Vector(c)
           for s in ("_L", "_R") for c in rig["sole" + s]]
    return sum(pts, Vector()) / len(pts)


def planted(rig, size):
    """Sole position from PlayerRoot, in Unity axes, every 0.02 s while his feet are on a surface."""
    out = {}
    for clip, (a, b) in poses.PLANTED.items():
        if clip.endswith("Hold"):
            continue
        keys = []
        for i in range(round((b - a) / .02) + 1):
            turns, lift = poses.sample(rig, clip, a + i * .02)
            poses.apply(rig, turns, lift * size)
            bpy.context.view_layer.update()
            p = sole_point(rig)
            keys.append([round(a + i * .02, 2), round(-p.x, 3), round(p.z, 3), round(-p.y, 3)])
        out[clip] = keys
    return out


def throws(rig, size):
    """Release data, and the point between his hands from PlayerRoot, in Unity axes, every 0.02 s until he lets go."""
    out = {}
    for clip, m in poses.THROWS.items():
        keys = []
        for i in range(round(m["release"] / .02) + 1):
            turns, lift = poses.sample(rig, clip, i * .02)
            poses.apply(rig, turns, lift * size)
            bpy.context.view_layer.update()
            p = tip_point(rig, "Hands")
            keys.append([round(i * .02, 2), round(-p.x, 3), round(p.z, 3), round(-p.y, 3)])
        at = Vector(keys[-1][1:])
        out[clip] = {**m, "aim_error_deg": round(math.degrees(at.angle(Vector(m["away"]))), 1),
                     "length": poses.CLIPS[clip][1][-1][0], "hands_path": keys}
    return out


def floor_error(rig, obs, size):
    """Largest gap or dip between the lowest boot vertex and the floor while a clip is grounded."""
    worst, ob = 0, obs["Body"]
    feet = {ob.vertex_groups["Foot" + s].index for s in ("_L", "_R")}
    ids = [v.index for v in ob.data.vertices if v.groups[0].group in feet]
    for clip, keys in poses.GROUNDED.items():
        end = poses.CLIPS[clip][1][-1][0]
        for i in range(0, round(end * 20) + 1):
            t = min(end, i / 20)
            if poses.ramp(keys, t) < 1:
                continue
            turns, lift = poses.sample(rig, clip, t)
            poses.apply(rig, turns, lift * size)
            bpy.context.view_layer.update()
            ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            worst = max(worst, abs(min((ev.matrix_world @ me.vertices[j].co).z for j in ids) - poses.floor(rig)))
            ev.to_mesh_clear()
    return worst


def walk_slide(rig, size):
    """Furthest a boot slips along the floor in Walk while PlayerRoot moves at walking speed."""
    worst, speed, duty = 0, poses.walk_speed("walk", size), poses.P["walk"]["gait"][2]
    for side, off in (("_L", 0), ("_R", .5)):
        at = []
        for i in range(13):                          # flat part of the step, between heel strike and heel off
            t = (off + duty * (.16 + .53 * i / 12)) * poses.STEP
            turns, lift = poses.sample(rig, "Walk", t % poses.STEP)
            poses.apply(rig, turns, lift * size)
            bpy.context.view_layer.update()
            at.append(-rig.pose.bones["Foot" + side].head.y + speed * t)
        worst = max(worst, max(at) - min(at))
    return worst


def loop_error(rig):
    """Largest first-to-last bone difference in radians over looping clips."""
    worst = 0
    for clip, (loops, keys) in poses.CLIPS.items():
        if loops:
            a, b = poses.sample(rig, clip, 0)[0], poses.sample(rig, clip, keys[-1][0])[0]
            worst = max(worst, max(a[n].rotation_difference(b[n]).angle for n in a))
    return worst


def rigid(ob):
    return all(len(v.groups) == 1 for v in ob.data.vertices)


def extents(rig, obs, pose, skip=("Wings", "WingBlur", "Scarf")):
    """(width, depth, height) and lowest point of the body in one pose, wings and scarf excluded."""
    q = poses.solve(rig, poses.P[pose])
    q.update(poses.wing_turns(rig, poses.P[pose], 0))
    poses.apply(rig, q)
    bpy.context.view_layer.update()
    dg, pts = bpy.context.evaluated_depsgraph_get(), []
    for n, ob in obs.items():
        if n not in skip:
            ev = ob.evaluated_get(dg)
            pts += [ev.matrix_world @ v.co for v in ev.to_mesh().vertices]
            ev.to_mesh_clear()
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    return [round(h - l, 3) for l, h in zip(lo, hi)], round(lo[2], 3)
