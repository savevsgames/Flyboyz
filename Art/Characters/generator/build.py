"""Generate, check and export characters.

    python -m venv .venv && .venv/bin/pip install bpy==5.3.1 pillow   # Python 3.13
    python generator/build.py kid sparring_partner                    # FBX and manifest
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
import weapons  # noqa: E402

OUT = HERE.parent / "export"
MODELS = HERE.parents[2] / "Unity/Assets/Flyboyz/Presentation/Characters"   # one copy of each FBX, where Unity imports it
TRACKS = MODELS.parent / "Combat" / "LooseTracks.cs"
MAX_AIM_ERROR = 25           # degrees between a strike and the direction it travels
MAX_SLACK = 0.08             # units his left fist may fall short of a two-handed grip
MAX_THROW_ERROR = 40               # degrees between where the hands let go, seen from the pivot, and where the body flies
MAX_MOTION_ERROR = 0.02      # matrix entries, so about 1 degree or 0.02 units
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
    throws = check.throws(rig, p["body_length"])
    feet_path = check.planted(rig, p["body_length"])
    launches = {c: {**v, "length": poses.CLIPS[c][1][-1][0]} for c, v in poses.LAUNCHES.items()}
    tests = {
        "rigid_pieces": all(check.rigid(o) for n, o in obs.items() if n != "Scarf"),
        "loops_close": check.loop_error(rig) < 1e-3,
        "wing_clearance": worst <= MAX_WING_CONTACT,
        "strikes_aim_true": max(m["aim_error_deg"] for m in moves.values()) <= MAX_AIM_ERROR,
        **({"weapons_aim_true": max(d for _, d in weapons.hits(rig).values()) <= MAX_AIM_ERROR,
            "both_hands_reach": weapons.slack(rig) <= MAX_SLACK} if name == "kid" else {}),
        "throws_aim_true": max(m["aim_error_deg"] for m in throws.values()) <= MAX_THROW_ERROR,
        "boots_on_floor": check.floor_error(rig, obs, p["body_length"]) < .03,
        "walking_boots_hold": check.walk_slide(rig, p["body_length"]) < .01,
        "all_weights_have_bones": all(g.name in rig.data.bones for o in obs.values() for g in o.vertex_groups),
    }
    props = weapons.props(rig, name)
    info = {
        "preset": name, "blender": bpy.app.version_string, "geometry": fingerprint(obs),
        "body_length": p["body_length"], "hover_body_size_w_d_h": hover, "feet_below_origin_standing": -feet,
        "wingspan_spread": round(max(v.co.x for v in obs["Wings"].data.vertices) * 2, 3), "triangles": tris, "triangles_total": sum(tris.values()),
        "bones": [b.name for b in rig.data.bones], "clips": {c: poses.CLIPS[c][1][-1][0] for c in used(p)},
        "loops": [c for c in used(p) if poses.CLIPS[c][0]],
        "materials": [{"name": m.name, "rgba": [*flygen.MATERIALS[m.name][0], flygen.MATERIALS[m.name][2]], "roughness": flygen.MATERIALS[m.name][1]}
                      for m in sorted({m for o in (*obs.values(), *props) for m in o.data.materials}, key=lambda m: m.name)],
        "moves": {**{c: m for c, m in moves.items() if c not in poses.DRAFTS}, **(weapons.moves(rig, poses.CLIPS) if name == "kid" else {})}, "launches": launches, "throws": throws, "assist": poses.ASSIST,
        "walk": {"speed": round(poses.walk_speed("walk", p["body_length"]), 3), "run_up_speed": round(poses.walk_speed("run", p["body_length"]), 3),
                 "step_times": [0, poses.STEP / 2], "take_off_release": .44, "landing_touch": .16},
        "feet_path": feet_path, "grounded": poses.GROUNDED,
        "floor": round(-poses.floor(rig), 4),
        "on_floor": [c for c, keys in poses.GROUNDED.items() if keys == [(0, 1)] and c in used(p) and poses.CLIPS[c][0]], "wing_contact_share": {c: v for c, v in contacts.items() if v and c not in poses.DRAFTS}, "checks": tests,
    }
    return p, rig, obs, info


def drop_still_curves():
    """Leave out position and scale curves that never leave the bone's own value, two thirds of the file.

    Rotation is always written, so each clip keeps its length. So is the Hips position: other clips move it, and a
    clip without it can inherit their height when clips are sampled one after another. The exporter's own switch
    for this drops steady rotations too, which changes poses.
    """
    from io_scene_fbx.export_fbx_bin import AnimationCurveNodeWrapper as Curves
    if hasattr(Curves, "keep_all"):
        return
    Curves.keep_all = Curves.simplify

    def simplify(self, *args):
        self.keep_all(*args)
        if "Hips" in str(self.elem_keys[0]) and self.fbx_group[0] == "Lcl Translation":
            self._frame_write_mask_array[:, [0, -1]] = True
        elif self.fbx_group[0] in ("Lcl Translation", "Lcl Scaling") and self._frame_values_array is not None:
            if all(abs(row - d).max() < 1e-4 for row, d in zip(self._frame_values_array, self.default_values)):
                self._frame_write_mask_array[:] = False
    Curves.simplify = simplify


def used(p):
    """The clips a character carries. A preset can name the few it needs, so a minor part stays a small file."""
    return p["clips"] or [c for c in poses.CLIPS if c not in poses.DRAFTS]


def motion(rig, actions, names, start=0):
    """How far every bone has moved and turned from rest, every other frame of every clip."""
    out = {}
    world = rig.matrix_world
    for clip in names:
        keys = poses.CLIPS[clip][1]
        rig.animation_data.action = actions[clip]
        for f in range(0, round(keys[-1][0] * poses.FPS) + 1, 2):
            bpy.context.scene.frame_set(f + start)
            for b in rig.pose.bones:
                out[clip, f, b.name] = world @ b.matrix @ b.bone.matrix_local.inverted() @ world.inverted()
    return out


def write_fbx(path, simplify=1.0):
    bpy.ops.export_scene.fbx(
        filepath=str(path), object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL", use_mesh_modifiers=False, mesh_smooth_type="FACE",
        add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False, bake_anim_simplify_factor=simplify, path_mode="STRIP")


def export(p, rig, obs):
    OUT.mkdir(exist_ok=True)
    folder = MODELS / p["name"]
    folder.mkdir(parents=True, exist_ok=True)
    poses.apply(rig, {})
    for clip in used(p):
        poses.bake(rig, clip, p["body_length"])
    moved = motion(rig, bpy.data.actions, used(p))
    drop_still_curves()
    rig.animation_data.action = bpy.data.actions["Hover"]
    bpy.context.scene.frame_set(0)
    path = folder / f"{p['name']}.fbx"
    write_fbx(path)
    return path, moved


def reimport(path, before, names):
    """Read the FBX back into an empty scene and compare it with what was generated."""
    fresh()
    bpy.ops.import_scene.fbx(filepath=str(path))
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    clips = {a.name.split("|")[-1] for a in bpy.data.actions}
    actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}
    first = {round(a.frame_range[0]) for a in actions.values()}
    after = motion(rig, actions, names, min(first))
    error = max(abs(x - y) for k, m in before["motion"].items() for q, w in zip(m, after[k]) for x, y in zip(q, w))
    print("largest motion difference after the FBX round trip: %.4f" % error)
    lengths = all(abs(actions[c].frame_range[1] - actions[c].frame_range[0] - round(poses.CLIPS[c][1][-1][0] * poses.FPS)) < .01
                  for c in names)
    # Every clip must set his height itself, or the one before it shows through.
    height = all(any('"Hips"' in c.data_path and c.data_path.endswith("location") for bag in a.layers[0].strips[0].channelbags for c in bag.fcurves)
                 for a in actions.values())
    rig.animation_data_clear()
    for b in rig.pose.bones:
        b.matrix_basis.identity()
    bpy.context.view_layer.update()
    size = {o.name: o.dimensions.copy() for o in bpy.data.objects if o.type == "MESH"}
    return {
        "fbx_bones": {b.name for b in rig.data.bones} == before["bones"],
        "fbx_clips": set(names) <= clips,
        "fbx_hips_height": height,
        "fbx_motion": len(first) == 1 and lengths and error < MAX_MOTION_ERROR,
        "fbx_props": {o.name for o in bpy.data.objects if o.name.startswith("Prop_")} == set(before["props"]) and
                     all(max(abs(x - y) for v in bpy.data.objects[n].data.vertices[:40] for x, y in zip(bpy.data.objects[n].matrix_world @ v.co, m @ before["verts"][n][v.index])) < 2e-3
                         for n, m in before["props"].items()),
        "fbx_size": all((size[n] - d).length < 2e-3 for n, d in before["size"].items()),
    }


def main(args):
    names = [a for a in args if not a.startswith("-")] or sorted(f.stem for f in flygen.PRESETS.glob("*.json") if f.stem != "defaults")
    ok, skeletons = True, set()
    for name in names:
        fresh()
        p, rig, obs, info = inspect(name)
        skeletons.add(tuple(info["bones"]))
        if "--check" not in args:
            poses.apply(rig, {})
            bpy.context.view_layer.update()
            before = {"bones": set(info["bones"]), "size": {n: o.dimensions.copy() for n, o in obs.items()},
                      "props": {o.name: o.matrix_world.copy() for o in bpy.data.objects if o.name.startswith("Prop_")}}
            before["verts"] = {n: [v.co.copy() for v in bpy.data.objects[n].data.vertices[:40]] for n in before["props"]}
            if name == "kid":
                TRACKS.write_text(weapons.unity_tracks())
            path, before["motion"] = export(p, rig, obs)
            if "--glb" in args:                      # for the browser viewer, not for Unity
                bpy.ops.export_scene.gltf(filepath=str(OUT / f"{p['name']}.glb"), export_animation_mode="ACTIONS",
                                          export_optimize_animation_size=True)
            info["checks"].update(reimport(path, before, used(p)))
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
