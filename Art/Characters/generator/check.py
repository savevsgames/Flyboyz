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
        tips = ("Hand_L", "Hand_R") if m["tip"] == "Hands" else (m["tip"],)
        p = sum((rig.pose.bones[b].tail for b in tips), Vector()) / len(tips)
        at, aim = (-p.x, p.z, -p.y), m["toward"]
        reach = sum(a * b for a, b in zip(at, aim))
        out[clip] = {"toward": aim, "contact": [round(a, 3) for a in at], "reach": round(reach, 3),
                     "aim_error_deg": round(math.degrees(math.acos(min(1, reach / p.length))), 1),
                     "contact_times": m["contacts"], "travel": m["travel"], "lift": m["lift"], "past": m["past"],
                     "length": poses.CLIPS[clip][1][-1][0]}
    return out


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
