# Procedural fly characters (F1)

Original Blender generator for the kid and, from the same code, the rest of the squad. `Art/` sits outside `Unity/` until the F0 project exists.

| Path | What it is |
| --- | --- |
| `presets/*.json` | Proportions and equipment. `defaults.json` lists every parameter. |
| `generator/flygen.py` | Primitives, skeleton, body parts and equipment modules |
| `generator/poses.py` | Poses as limb directions, 17 clips, wing and scarf motion |
| `generator/check.py`, `build.py` | Checks, FBX export, FBX re-import comparison, manifest |
| `generator/review.py` | Renders `review/` |
| `export/Kid.fbx`, `Kid.json` | Generated model and its measurements. Do not edit by hand. |

```
python3.13 -m venv .venv && .venv/bin/pip install bpy==5.3.1 pillow
.venv/bin/python generator/build.py kid            # export, then exit 1 if any check fails
.venv/bin/python generator/build.py --check        # all three presets, no files written
.venv/bin/python generator/review.py
```

## Rig

- One skeleton, same bone names and hierarchy for every preset. Each bone is a named pivot and every piece follows exactly one bone, so the body is rigid pieces as the architecture asks. Only the scarf tails blend between links. Polishing a character later means repainting weights, not replacing the rig, anchors or clips.
- Modules are separate renderers: `Body`, `Eyes`, `Gear`, `Helmet`, `Scarf`, `Wings`, `WingBlur`. Equipment swaps by toggling or replacing one. Attach props at `Socket_Helmet`, `Socket_Back`, `Socket_Hand_L` and `Socket_Hand_R`.
- `WingBlur` is a static translucent fan for boost. **Hide it by default.**
- Origin is the flight pivot at mid-body, not the feet. `Root` is never keyed. `Hips` carries lean, roll and a small hover bob. Gameplay keeps ownership of movement and heading.
- Clips are baked per character, because an FBX also stores that character's bone positions. Export a character to get its clips.
- Wings and scarf are keyed in every clip for preview. In Unity, mask `Wing_*` and `Scarf*` and drive them from a script if flap rate should follow speed.

## Kid in numbers (1 unit = adult body length, crown to abdomen tip)

| Measure | Units |
| --- | --- |
| Body length, same definition | 0.72 |
| Hover, helmet to boots, no wings or scarf (W x D x H) | 0.48 x 0.52 x 1.05 |
| Boots below origin when standing | 0.44 |
| Wingspan at rest | 0.47 |
| Triangles, all modules | 20,268 |

Suggested first clearance profile for P1: a sphere of radius 0.3, or an upright capsule of radius 0.27 and height 1.05. The 4-unit bore leaves plenty of room either way.

## Findings

- **Readability.** Helmet star and scarf read from behind at 5 units with a 60 degree lens, on light and dark ([actual size](review/chase_camera_actual_size.png)). In fast forward flight the scarf trails toward the camera and foreshortens, so the helmet carries the read.
- **Wings against an oversized helmet.** A plain up-and-down flap cut through the helmet in every flying clip. Leaning the stroke back with body pitch and seating the kid's wings lower fixed it. Remaining contact is the side kick, 11% of sampled frames. Wings also brush the scarf tails in up to 68% of frames of a clip. That needs runtime scarf motion.
- **Martial arts.** Punch, rising kick, side kick, counter and roll all work with rigid pieces. Big head and short arms hid the punch until his arms and legs were lengthened. Strikes aim in the heading frame so they land dead ahead while the torso twists.
- **Shared rig.** The commander and a heavy veteran play the same poses with no per-character fixes ([sheet](review/shared_rig.jpg)). Those two are proportion tests, not designs.

## Not verified

Nothing here has been opened in Unity. The FBX was re-imported into Blender and matched on bones, clips and size. Facing, scale, materials and clip import need a check in the F0 project. Materials are plain colours and will need URP versions, with transparency for the wings. Greg's concept art has not been compared yet.
