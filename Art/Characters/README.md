# Procedural fly characters (F1)

Original Blender generator for the kid and, from the same code, the rest of the squad. `Art/` sits outside `Unity/` until the F0 project exists.

| Path | What it is |
| --- | --- |
| `presets/*.json` | Proportions and equipment. `defaults.json` lists every parameter. |
| `generator/flygen.py` | Primitives, skeleton, body parts and equipment modules |
| `generator/poses.py` | Poses as limb directions, 29 clips, strike travel data, wing and scarf motion |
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
| Hover, antennae to boots, no wings or scarf (W x D x H) | 0.51 x 0.47 x 1.15 |
| Boots below origin when standing | 0.52 |
| Wingspan, spread | 1.13 |
| Triangles, all modules | 36,972 |

Suggested first clearance profile for P1: an upright capsule of radius 0.27 and height 1.15, or about 1.05 if the antennae may poke out. The 4-unit bore leaves plenty of room.

## Strikes that travel

Clips never move him. `Kid.json` lists, under `moves`, what the movement code needs to carry him to a target. Units are body lengths, axes are Unity's (right, up, forward) relative to his heading, and times are seconds at normal speed.

| Field | Meaning |
| --- | --- |
| `toward` | Direction to the target that the pose is built for. Pick the move whose direction is closest, then turn his heading to fit. |
| `contact` | Where the fist or boot is at contact, from PlayerRoot. **Root end = target position - heading x `contact`.** |
| `contact_times` | When a blow would land. Combat decides whether it is a hit. Flurry has four. |
| `travel` | Start and end of the move across the gap. Ease in and out between them. |
| `lift` | Extra arc height at mid-travel, as a share of the gap |
| `past` | Distance to carry on beyond the target. Only `EvadeVault` uses it. |

- Ahead: `StrikeDashPunch`, `StrikeFlyingKick`, `StrikeSpinKick`, `StrikeHammer`, `StrikeFlurry`. Above: `StrikeUppercut`, `StrikeFlipKick`. Below: `StrikeDiveStomp`. Behind: `StrikeBackKick`. Beside: `StrikeLeft`, `StrikeRight`. Over and past: `EvadeVault`.
- To chain, start the next clip about 0.13 s after the last contact with a 0.07 s crossfade. A 0.06 s pause on contact sells the blow.
- The preview uses gaps of 1.6 to 3.2 units. For longer ones, try slowing the clip between `travel` start and end instead of raising speed.
- Collision still wins. If the sweep stops him short, treat it as a miss.

## Findings

- **Concept match.** Built against Greg's private squad concept: striped star helmet, curved antennae, headset, all-red eyes, dark scowling face, scarf, plate vest, pouches, shoulder flags, camo trousers, knee pads, laced boots and four wings. He has two arms and no visible abdomen there, so `mid_arms` and `abdomen` are off. Both remain as preset options.
- **Readability.** Helmet stripe and scarf read from behind at 5 units with a 60 degree lens, on light and dark ([actual size](review/chase_camera_actual_size.png)). In fast forward flight the wings cover part of the helmet from directly behind.
- **Wings.** A plain up-and-down flap cut through the helmet. Leaning the stroke back with body pitch fixed it. Worst remaining contact with helmet, head, arms or legs is 14% of a clip's frames. Wings cross the scarf tails in most clips, which needs runtime scarf motion.
- **Martial arts.** Every strike lands within 13 degrees of its travel direction for the kid, and the check fails above 25 for any preset.
- **Shared rig.** The commander and a heavy veteran pass the same checks on all 29 clips with no per-character fixes ([sheet](review/shared_rig.jpg)). Those two are proportion tests, not designs.

## Not verified

Nothing here has been opened in Unity. The FBX was re-imported into Blender and matched on bones, clips and size. Facing, scale, materials and clip import need a check in the F0 project. Materials are plain colours and will need URP versions, with transparency for the wings.
