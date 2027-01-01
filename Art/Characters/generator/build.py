"""Generate, check and export characters.

    python -m venv .venv && .venv/bin/pip install bpy==5.3.1 pillow   # Python 3.13
    python generator/build.py kid commander veteran_heavy             # FBX and manifest
    python generator/build.py kid --check                             # checks only
    python generator/review.py                                        # review sheets

Runs under the bpy module or `blender -b -P generator/build.py -- kid`.
"""
import hashlib
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402

import check  # noqa: E402
import flygen  # noqa: E402
import poses  # noqa: E402

OUT = HERE.parent / "export"
MAX_AIM_ERROR = 25           # degrees between a strike and the direction it travels
MAX_WING_CONTACT = 0.25      # of a clip's frames, against helmet, head, arms or legs


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = poses.FPS


def fingerprint(obs):
    """Geometry and weights only. FBX files embed a timestamp, so their bytes differ per run."""
    h = hashlib.sha256()
    for n, ob in sorted(obs.items()):
        h.update(n.encode())
        for v in ob.data.vertices:
            h.update(("%.5f %.5f %.5f" % tuple(v.co)).encode())
            h.update(str([(g.group, round(g.weight, 4)) for g in v.groups]).encode())
    return h.hexdigest()[:16]


def inspect(name):
    p, rig, obs, scale = flygen.generate(name)
    contacts = check.wing_contacts(rig, obs, p["body_length"])
    worst = max((v for c in contacts.values() for k, v in c.items() if k != "ScarfTails"), default=0)
    hover, _ = check.extents(rig, obs, "hover")
    _, feet = check.extents(rig, obs, "stand")
    tris = {n: sum(len(f.vertices) - 2 for f in o.data.polygons) for n, o in obs.items()}
    moves = check.contacts(rig, p["body_length"])
    feet_path = check.planted(rig, p["body_length"])
    launches = {c: {**v, "length": poses.CLIPS[c][1][-1][0]} for c, v in poses.LAUNCHES.items()}
    tests = {
        "rigid_pieces": all(check.rigid(o) for n, o in obs.items() if n != "Scarf"),
        "loops_close": check.loop_error(rig) < 1e-3,
        "wing_clearance": worst <= MAX_WING_CONTACT,
        "strikes_aim_true": max(m["aim_error_deg"] for m in moves.values()) <= MAX_AIM_ERROR,
        "boots_on_floor": check.floor_error(rig, obs, p["body_length"]) < .03,
        "all_weights_have_bones": all(g.name in rig.data.bones for o in obs.values() for g in o.vertex_groups),
    }
    info = {
        "preset": name, "blender": bpy.app.version_string, "geometry": fingerprint(obs),
        "body_length": p["body_length"], "hover_body_size_w_d_h": hover, "feet_below_origin_standing": -feet,
        "wingspan_spread": round(max(v.co.x for v in obs["Wings"].data.vertices) * 2, 3), "triangles": tris, "triangles_total": sum(tris.values()),
        "bones": [b.name for b in rig.data.bones], "clips": {c: k[-1][0] for c, (_, k) in poses.CLIPS.items()},
        "moves": moves, "launches": launches, "assist": poses.ASSIST,
        "feet_path": feet_path, "grounded": poses.GROUNDED, "wing_contact_share": {c: v for c, v in contacts.items() if v}, "checks": tests,
    }
    return p, rig, obs, info


def export(p, rig, obs):
    OUT.mkdir(exist_ok=True)
    poses.apply(rig, {})
    for clip in poses.CLIPS:
        poses.bake(rig, clip, p["body_length"])
    rig.animation_data.action = bpy.data.actions["Hover"]
    bpy.context.scene.frame_set(0)
    path = OUT / f"{p['name']}.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(path), object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL", use_mesh_modifiers=False, mesh_smooth_type="FACE",
        add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False, bake_anim_simplify_factor=1.0, path_mode="STRIP")
    return path


def reimport(path, before):
    """Read the FBX back into an empty scene and compare it with what was generated."""
    fresh()
    bpy.ops.import_scene.fbx(filepath=str(path))
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    clips = {a.name.split("|")[-1] for a in bpy.data.actions}
    rig.animation_data_clear()
    for b in rig.pose.bones:
        b.matrix_basis.identity()
    bpy.context.view_layer.update()
    size = {o.name: o.dimensions.copy() for o in bpy.data.objects if o.type == "MESH"}
    return {
        "fbx_bones": {b.name for b in rig.data.bones} == before["bones"],
        "fbx_clips": set(poses.CLIPS) <= clips,
        "fbx_size": all((size[n] - d).length < 2e-3 for n, d in before["size"].items()),
    }


def main(args):
    names = [a for a in args if not a.startswith("-")] or ["kid", "commander", "veteran_heavy"]
    ok, skeletons = True, set()
    for name in names:
        fresh()
        p, rig, obs, info = inspect(name)
        skeletons.add(tuple(info["bones"]))
        if "--check" not in args:
            poses.apply(rig, {})
            bpy.context.view_layer.update()
            before = {"bones": set(info["bones"]), "size": {n: o.dimensions.copy() for n, o in obs.items()}}
            path = export(p, rig, obs)
            if "--glb" in args:                      # for the browser viewer, not for Unity
                bpy.ops.export_scene.gltf(filepath=str(path.with_suffix(".glb")), export_animation_mode="ACTIONS",
                                          export_optimize_animation_size=True)
            info["checks"].update(reimport(path, before))
            (OUT / f"{p['name']}.json").write_text(json.dumps(info, indent=1) + "\n")
        ok &= all(info["checks"].values())
        print(name, info["geometry"], info["triangles_total"], "tris", info["checks"])
    if len(skeletons) > 1:
        ok = False
        print("FAIL: presets do not share one skeleton")
    print("PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    sys.exit(main(argv))
