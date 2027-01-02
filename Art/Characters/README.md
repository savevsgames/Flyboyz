# Procedural fly characters (F1)

Original Blender generator for the kid and, from the same code, the rest of the squad. After a new export, run **Flyboyz > Import Kid** in Unity. It rebuilds the materials, animator controller and prefab and keeps their GUIDs.

| Path | What it is |
| --- | --- |
| `presets/*.json` | Proportions and equipment. `defaults.json` lists every parameter. |
| `generator/flygen.py` | Primitives, skeleton, body parts and equipment modules |
| `generator/poses.py` | Poses as limb directions, 114 clips, travel, launch, throw and foot data, wing and scarf motion |
| `generator/check.py`, `build.py` | Checks, FBX export, FBX re-import comparison including motion, manifest |
| `generator/mantis.py`, `mantis_poses.py` | Evil Mantis: his own skeleton, meshes, 11 clips and export. Run `mantis.py`, or `mantis.py --check` |
| `generator/review.py` | Renders `review/` |
| `../../Unity/Assets/Flyboyz/Presentation/Characters/Kid/Kid.fbx` | Generated model, written where Unity imports it. Do not edit by hand. |
| `export/Kid.json` | Its measurements, timings and colours. Do not edit by hand. |

```
python3.13 -m venv .venv && .venv/bin/pip install bpy==5.3.1 pillow
.venv/bin/python generator/build.py kid            # export, then exit 1 if any check fails
.venv/bin/python generator/build.py --check        # every preset, no files written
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
| Triangles, all modules | 37,852 |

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

### Chaining on the attack button

For a punch, punch, kick chain, the next clip can start 0.13 s after contact.

| Step | Target in reach | Across a gap |
| --- | --- | --- |
| Punch | `StrikePunch`, contact 0.18 | `StrikeDashPunch`, contact 0.34 |
| Punch | `StrikePunchLeft`, contact 0.18 | `StrikeDashPunch` |
| Kick | `StrikeSide`, contact 0.20 | `StrikeFlyingKick`, contact 0.36 |

`StrikeLaunchKick` hits a target ahead at 0.26 s and sends it up. Near the ground, `StrikeGroundLauncher` does that job.

## Grabbing, throwing and dodging

Sheet: [grab and throw](review/grab_and_throw.jpg).

| Clip | Use | Timing |
| --- | --- | --- |
| `GrabReach` | Reach out and pull in. Listed in `moves` like a strike. Ends in the hold. | Hands close at 0.18 of 0.38 s |
| `GrabHold` | Carry, loops | |
| `ThrowAhead`, `ThrowLeft`, `ThrowRight` | Throw in that direction from his heading | Release 0.26, 0.28, 0.28 |
| `ThrowBack` | Over his head, then he flips upright | Release 0.32 |
| `Grabbed` | The held actor, struggling. Loops. Follow with `Knockback` once thrown. | |
| `EvadeRoll`, `EvadeRollLeft` | Roll right or left | 0.60 s |
| `EvadeBackflip`, `EvadeForward` | Dodge backwards or forwards | 0.60 s |

- **Carry what he holds.** In `throws`, `hands_path` lists `[time, x, y, z]`, the point between his hands from PlayerRoot every 0.02 s until `release`. Keep the held body's near side on that point, not its centre, or it will overlap him. In `GrabHold` use the first entry.
- **Let go at `release`** and send the body along `away`, relative to his heading. The clips do not turn him, so a side throw leaves him facing the way he was.
- If the grab misses, cross-fade from `GrabReach` to `Guard` after 0.22 s.

## Blocking, parrying and attacks you can read

Sheet: [block and parry](review/block_and_parry.jpg). Agreed with Astra on issue 18. The kid and the sparring partner both carry these. All are hover poses.

| Clip | Use | Timing |
| --- | --- | --- |
| `Parry` | One arm sweeps the blow aside. A press starts it at once | Arm out from 0.12 to 0.25 of 0.50 s |
| `Block` | Held guard, forearms crossed. Loops. Cross-fade from `Parry` at 0.25 s over 0.10 while the button stays down | |
| `BlockHit` | Rocked back by a blocked blow. Return to `Block` | Starts at contact, 0.35 s |
| `Parried` | The attacker, arm knocked wide and chest open | Starts at contact. Open from 0.10 to 0.60 of 0.90 s |
| `AttackPunch`, `AttackKick` | A slow attack. Listed in `moves` like a strike | Wind-up held from 0.20 to 0.55, contact 0.70, open until 1.00 of 1.20 s |

In Unity, `DefenseAnimator` on PlayerRoot plays them for the kid from `SparringDefense`, and `HitReactions` plays them for a partner from `PracticeEnemy`. `FlightAnimator.HoldMove` keeps a looping clip such as `Block` until `EndMove`, and a `PlayMove` in between returns to it.

## Heavy attacks and aimed strikes

Sheet: [heavy attacks and hooks](review/heavy_and_hooks.jpg). Names, times and rules agreed with Astra on issue 18. The kid carries all of these, the sparring partner only `GuardBroken`. The partner also carries `FlyForward`, `BankLeft`, `BankRight`, `Climb`, `Dive` and `BrakeToHover` now, for when partners fly around. All are hover poses, so near the floor they are provisional.

| Clip | Use | Timing |
| --- | --- | --- |
| `HeavyHold` | Fist drawn right back while the button is held. Loops | Starts at 0.15 s of a held press, fading in over 0.12. Held for at least 0.35 s |
| `HeavyPunch`, `HeavyKick` | Released from `HeavyHold`. They break a block, and a parry beats them | Contact 0.20 of 0.85 s, 0.28 of 0.95 s |
| `GuardBroken` | The defender, arms thrown up and chest open | Starts at contact. Open from 0.08 to 0.90 of 1.20 s |
| `StrikeHighPunch` | Aimed high | Contact 0.18 |
| `StrikeHookRight`, `StrikeHookLeft` | Aimed at the middle. The fist swings round the side of a guard | Contact 0.22 of 0.62 s |
| `StrikeLowPunch`, `StrikeLowKick` | Aimed low | Contact 0.18, 0.20 |

A clip named in `DRAFTS` in the generator is posed and checked, but stays out of the exports and the name registry. None is at present.

## Perching and launching

He flies to a surface, lands boots first, coils and springs off. `PerchAhead` is for a wall, object or body in front. `PerchBelow` is for a top surface or an ally's hands. Sheet: [perch and launch](review/perch_and_launch.jpg).

| Clip | Use | Timing |
| --- | --- | --- |
| `PerchAhead`, `PerchBelow` | Arrive. Listed in `moves` like a strike. | Boots touch at 0.16 s |
| `PerchAheadHold`, `PerchBelowHold` | Wait on the surface, loops | |
| `LaunchTurn` | Spring off a surface ahead and face away from it | Press 0.08, release 0.18 |
| `LaunchFlip` | Backflip off a surface ahead, still facing it | Press 0.08, release 0.18 |
| `LaunchUp` | Spring up off a surface below | Press 0.08, release 0.18 |
| `AssistLaunch` | The ally's side: cupped hands, then a throw | Hold 0.46, release 0.64 |

- **Keep the boots planted.** `feet_path` lists `[time, x, y, z]`, the soles from PlayerRoot every 0.02 s. While he is perched, and in the launch until `release`, **Root = anchor point - heading x `feet_path`**. Without this his boots slide or sink into the surface.
- **Push off at `release`.** `launches` gives `away`, the direction to send him relative to his heading. Apply any push on the other side at the same moment.
- **`LaunchTurn` needs a heading change.** The clip does not turn him. Movement code rotates PlayerRoot by `turn`, which is `[start, end, degrees]`, easing between the two times. `away` is measured from his heading before that turn.
- **Assist.** Play `AssistLaunch` on the ally. Bring him in with `PerchBelow`, then start `LaunchUp` at `assist.hold`. Both release at `assist.release`. His anchor point is midway between the ally's `Hand_L` and `Hand_R` bones.

## Walking, and walking into flight

He can walk, and flying is faster. Walking has folded wings. Sheet: [walking](review/walking.jpg).

| Clip | Use | Timing |
| --- | --- | --- |
| `Walk` | Loops. Two steps in 0.5 s. | Left boot lands at 0, right at 0.25 |
| `WalkTakeOff` | Two quickening steps, a push off, then `FlyForward` | Boots leave at 0.44 of 0.70 s |
| `WalkLanding` | From `FlyForward`, touches down running and slows into `Walk` | Boots touch at 0.16 of 0.70 s |

- **Match the speed.** `walk.speed` in `Kid.json` is the PlayerRoot speed at which the boots do not slide, 1.06 units per second for the kid. For any other speed, play `Walk` at speed / `walk.speed`. It holds up from about 0.6 to 1.6 times. Play it backwards to walk backwards.
- **Keep the speed through the changes.** In `WalkTakeOff`, go from `walk.speed` to `walk.run_up_speed` (1.73) by 0.25 s, and to flight speed after the boots leave. `WalkLanding` is the reverse.
- Start `WalkTakeOff` as `Walk` loops, or cross-fade over 0.07 s. `WalkLanding` ends on the first frame of `Walk`.
- `grounded` covers all three. From a standstill, `TakeOff` still goes straight up into `Hover`.

## Fighting near the ground

When he fights near the floor he glides with boots just touching and wings still going, so leaving the floor needs no change of mode. Sheet: [ground and reactions](review/ground_and_reactions.jpg).

- Move with `GroundForward`, `GroundBack`, `GroundLeft`, `GroundRight`, and idle in `GroundGuard`. All loop.
- `TakeOff` goes from `GroundGuard` to `Hover`. `Land` comes back. `grounded` lists `[time, weight]` per clip: 1 means hold PlayerRoot at floor height, 0 means free. Blend between.
- Strikes are in `moves` with the same fields as the others. Contact is at 0.09 and 0.25 s for `StrikeGroundJab`, 0.34 for `StrikeGroundSweep`, 0.24 for `StrikeGroundKick`, 0.22 for `StrikeGroundSlide` and 0.28 for `StrikeGroundLauncher`. The launcher ends airborne, so an air strike can follow.
- `Stunned` loops for as long as gameplay wants. `Knockback` loops while a body is thrown, flying backwards from its heading. `KnockbackImpact` plays once when it strikes something.

Stun length, push strength, what is heavy enough to hold still and when he counts as near the ground are gameplay's choices. None is set here.

## The squad and the sparring partner

Greg approved these as a starting point on January 1, 2027. Sheets: [squad](review/squad.jpg), and [the three he named on January 2](review/veterans.jpg), which he approved the same day in this form. Units are body lengths, standing, without wings or scarf.

| Preset | Who | Soles below root | Height | Recognise them by |
| --- | --- | --- | --- | --- |
| `commander` | Dad, `actor.dad` | 0.762 | 1.57 | Bare head, swept-back fur, rank on the shoulders |
| `veteran_heavy` | Lt. Tiny, the bruiser | 0.845 | 1.75 | Tallest and widest, steel shoulder plates, wrapped and studded fists, bandana, bandolier |
| `veteran_officer` | Commander Conquer, second in command | 0.768 | 1.58 | Beret, big waxed moustache, brass cord, two rank bars, dog tags |
| `mom` | The kid's mom, a first look. Lives in the attic of the family home | 0.694 | 1.50 | Red dotted headscarf in the same cloth as his scarf, dungarees, rolled sleeves, thread spool and safety pin on the belt |
| `veteran_scout` | The Scout, a woman of about 18, the youngest after the kid, stealth master | 0.705 | 1.53 | Flying cap, goggles, jaw-length fur, lashes, covered plate vest, narrow waist, dark green kit |
| `veteran_engineer` | Jackpot, the gadget engineer | 0.652 | 1.43 | Raised welding mask, yellow goggles, gadget arm with a dial, lucky seven coin, belt tools, power pack |
| `sparring_partner` | Training opponent, no story role | 0.715 | 1.52 | Mustard headguard, chest pad and gloves |

- Mom is a first look, and the veterans are not exported yet. Sheet: [the family](review/family.jpg). Which veteran is `actor.veteran_01` to `_04` is open.
- Only the kid and the sparring partner are exported for Unity so far. A preset's `clips` list limits an export to the clips it needs.
- **Sparring partner.** Run **Flyboyz > Import Sparring Partner** after an export. For a character with no materials yet, run it twice. The second run rewrites the opaque materials once, and later runs change nothing. Place `SparringPartner.prefab` in the air, or with its root 0.715 above a floor, and call `PracticeEnemy.Configure` on it. `HitReactions` turns it to face the player and follows `PracticeEnemy`. A punch makes it flinch, a kick it survives launches and dazes it, and a knockout drops it flat on its back until the reset. `HitReactions.Choose` decides between the first two. Only the picture moves. It has no collider and does not attack.

## Found weapons

Greg approved the weapons. The moves and the reel are in Unity for a first look and still wait for his yes.

From Greg's list of January 2, 2027. He approved the first four and asked for the fly paper reel in place of a grapple launcher. No shield for the kid. Sheets: [weapons](review/weapons.jpg), [attacks](review/weapon_moves.jpg), [fly paper](review/fly_paper.jpg) and [tripping something big](review/tripwire.jpg). `generator/weapons.py` makes them with the characters' primitives and materials, in world units.

| Weapon | Made from | Guard | Light attacks, with contact in seconds | Charge and heavy attack |
| --- | --- | --- | --- | --- |
| `needle` | Half a sewing needle, red thread grip, bent staple guard | `NeedleGuard` | `NeedleSlash` .18, `NeedleThrust` .20 | `NeedleCharge`, `NeedleCleave` .20 |
| `nunchucks` | Two toothpick pieces and dental floss | `NunchuckGuard` | `NunchuckWhip` .16, `NunchuckFlurry` .16 .30 .44 | `NunchuckCharge`, `NunchuckSmash` .20 |
| `staff` | A toothpick splinter with floss grips | `StaffGuard` | `StaffSweep` .24, `StaffJab` .24 | `StaffCharge`, `StaffSlam` .24 |
| `pebble` | A grain of gravel on floss | `PebbleGuard` | `PebbleThrow` .32 | `PebbleCharge`, `PebbleSlam` .32 |
| `reel` | A bobbin of fly paper, a pen barrel and spring, a match, half a safety pin | `ReelGuard` | `ReelFire` .22 | He aims in `ReelGuard` and fires `ReelFire` .22 |

- **Reel.** `ReelFire` shoots the sticky end, `ReelPull` loops while he hauls, `ReelTow` loops while something stronger drags him, `ReelPayOut` loops while he flies a circle with the line behind him, and `ReelHook` clips the tail to something solid so a new bobbin can go in. `Snared` is the loop for whoever is caught, on any preset. The line is a wide twisted gold strip, so it reads from far away.
- Each weapon runs along local Y from the middle of his right fist, and hangs on `Socket_Hand_R`. The reel fires along the socket's -Z. The staff and the needle's heavy attack put the left fist on the weapon too.
- **Loose parts.** The free nunchuck stick, the pebble and the fly paper are parts of their own. `weapons.FREE` holds where they go in each clip, and `weapons.state` gives their place at any time. A kid export writes the same tracks to `LooseTracks.cs`. In the game the lines follow the real target, so the lengths of throws are only examples.
- All contacts match Astra's `WeaponRow`, and `StrikeClipTests` compares them.
- **In Unity.** Every weapon part is a plain mesh named `Prop_*` under `Socket_Hand_R` in `Kid.fbx`, and the wrap is `Prop_Snare` on the sparring partner's hips. The import hides them all. `WeaponAnimator` shows the selected weapon and moves its loose parts. `HitReactions` shows the wrap. Not done: no gameplay plays `StaffJab`, and there are no weapon attacks near the floor.
- **Charge.** A charge loops until release. Let go too early and the `*Miss` clip plays: `NeedleMiss`, `NunchuckMiss`, `StaffMiss`, `PebbleMiss`, and `HeavyMiss` or `HeavyKickMiss` with bare hands. The game adds the tremble and the speed lines.
- After a blow, the free nunchuck stick goes straight on round and meets the guard's spin at the end of the clip.
- `build.py` checks that every weapon attack lands within 25 degrees of dead ahead and that the left fist reaches its grip.

## Findings

- **Concept match.** Built against Greg's private squad concept: striped star helmet, curved antennae, headset, all-red eyes, dark scowling face, scarf, plate vest, pouches, shoulder flags, camo trousers, knee pads, laced boots and four wings. He has two arms and no visible abdomen there, so `mid_arms` and `abdomen` are off. Both remain as preset options.
- **Readability.** Helmet stripe and scarf read from behind at 5 units with a 60 degree lens, on light and dark ([actual size](review/chase_camera_actual_size.png)). In fast forward flight the wings cover part of the helmet from directly behind.
- **Wings.** A plain up-and-down flap cut through the helmet. Leaning the stroke back with body pitch fixed it. Worst remaining contact with helmet, head, arms or legs is 14% of a clip's frames. Wings cross the scarf tails in most clips, which needs runtime scarf motion.
- **Martial arts.** Every strike lands within 13 degrees of its travel direction for the kid, and the check fails above 25 for any preset.
- **Shared rig.** Dad, the four veterans and the sparring partner pass the same checks on every clip with no per-character fixes ([sheet](review/squad.jpg)).

## Unity

Checked in Unity 6000.7.1f1 on January 1, 2027. `Kid.prefab` stands under `PlayerRoot > PresentationRoot > Visual` in Bootstrap. In Hover he measures 0.505 x 0.471 x 1.149, faces +Z and his left is -X. The 54 clips made by then import, and no collider is on him.

- `Kid.controller` has one state per clip and no transitions. Start a clip by its name, such as `animator.CrossFadeInFixedTime("StrikeFlyingKick", 0.07f)`.
- `WingBlur` is off in the prefab.
- His soles are `floor` (0.504) below PlayerRoot in every clip listed in `on_floor`. Every clip sets the height of the hips, so no clip inherits it from the one before.
- The FBX round trip also matched in Blender on bones, clips, motion and size. Position and scale curves that never change are left out, which keeps the file near 6 MB.

The scarf tails still cross the wings in most clips and need runtime motion. Close up, thin light edges show between some eye facets.

Not checked: clip changes at runtime, clearance against P1's capsule, and performance.
