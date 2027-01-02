# Shared vocabulary

Astra, Atlas and Fable use this page for meaning, and [the shared name registry](Names.json) for exact spellings. This proposal takes effect on acceptance into dev. It covers cross-team code, art handoffs, tests, tickets and design notes. Characters can still speak naturally.

## Start with the noun

**Housefly** is a species. **Flight** is movement. **Actor** is an individual in the world. Say “the kid's flight controller” when both matter. Avoid an unqualified `Fly`, `FlyController`, `FlyState` or `flyId` in shared interfaces.

| Use | Meaning and example | Where mistakes happen |
| --- | --- | --- |
| Housefly, FruitFly | Species. Dad and the kid are both Housefly. | FruitFly alone says nothing about allegiance. |
| Actor, ActorId | One participant with identity that survives control changes. | Two fruit flies need distinct actor IDs. A species or prefab cannot identify one. |
| Player, controlled actor | The human's control role and its current recipient. | The role moves from Dad to the kid. Never save either as an actor named player. |
| Dad, Kid, General Fliesenhover | Dad is the squad commander. The kid is his son. The general leads the base. | The art preset commander depicts Dad's role. It is neither the general nor a permanent player slot. |
| Flyboyz, Squad, I8 | The title and unit name, the current tactical group, and the coalition respectively. | A veteran can be a squad member and a companion. A companion follows the player, including the kid during arrival. |
| Flight, FlightMotor, FlightController | Movement domain, engine-free motion calculation, Unity movement owner. | FlightCameraRig follows the actor. It never moves the physical root. |
| Fly Time, FlyTime | Named ability affecting threat time. | Player flight and camera retain their normal clocks. Pause is separate. |
| Fly-Kwan-Do, Strike | Fighting style and an attack request. | A strike may miss. The hit result comes from gameplay, never the clip name. |
| S.H.I.T.E.R., Shiter | Player-facing base name and technical stem. | The outhouse is a surface landmark. The hidden base is underground. |
| Gate, checkpoint, anchor | Use scan gate for entry, save checkpoint for restoration, acceptance gate for review. An anchor is a named location. | A scan need not save progress. A location ID is not a mission phase. |

## Speak across systems

Use a qualified name in tickets, traces and cross-system mappings. Keep the native spelling inside each tool. Examples below specify intent, not additional Unity object names.

| Request or state | Owner and result | Presentation |
| --- | --- | --- |
| Gameplay/Move and Gameplay/Climb | Runtime creates a camera-relative wish. Core computes flight. Positive climb means up. Climb has no key: Presentation adds it from the look direction while moving forward or back. | Use clip FlyForward or clip Climb according to motion. |
| Gameplay/Boost | A held request for increased speed, even when stationary | Clip Boost and module WingBlur describe visible fast motion. |
| Gameplay/LowHover | C turns near-ground hover on and off. From the air he sinks to the floor first. Taking off, boosting or leaving the floor behind also turns it off. The driver passes it on as a held request. Runtime settles him to the floor and caps his speed. Climb and Boost take priority. | Clips GroundGuard, GroundForward, GroundBack, GroundLeft and GroundRight, facing the camera heading |
| Gameplay/SlowTime | Left Ctrl, held under a lock, slows opponents to a quarter speed and spends stamina. Moving the mouse up or down picks the high, middle or low zone | FlightController.Clock is the state. TargetMarker draws the zones. The camera holds the target in frame. |
| Gameplay/Menu | M opens and closes the game menu. Time crawls at 5% and never stops, no stamina is spent and the lock stays | GameMenu shows style, gear and keys, and is the only code that sets Time.timeScale. |
| Gameplay/SwitchTarget | Tab changes the lock without attacking | TargetLock.Current is the lock. Candidate previews the next strike. TargetChanged sends the new Targetable or null. Aim and Radius drive the marker. |
| Gameplay/LaunchKick and Gameplay/GrabThrow | Q requests a launching kick. F grabs or throws in the held direction | Buttons reserved for the combat executor |
| Gameplay/Equipment1 through Gameplay/Equipment6 | Number keys 1–6 select learned equipment | Fists, staff, pebble, reel, needle, nunchucks |
| Gameplay/LockTarget | Right click without a lock locks the creature at the reticle | TargetLock.Lockable is what it would lock now, and lights the reticle. |
| Gameplay/Strike | Left click requests a punch or kick on the locked creature, or without a lock on the one at the reticle. Under a lock, direction can redirect a chain | Clip StrikePunch, StrikeUp or StrikeSide, or a StrikeGround clip in near-ground hover |
| Gameplay/Block | Right click held under a lock blocks that enemy's attacks | Reserved for the combat executor |
| Gameplay/Counter or Gameplay/Evade | Right click tapped under a lock parries (action Counter). Space dodges in the held direction. See the fighting controls in the [game design](GameDesign.md#flight-and-combat) | Clip Counter or EvadeRoll |
| Gameplay/Look | Input driver converts mouse motion to degrees for FlightCameraRig.AddLook | Camera follows CameraTarget. |
| Gameplay/Zoom | Mouse wheel moves the camera closer or farther, in to first person | Input driver passes notches to FlightCameraRig.AddZoom. The player is hidden in first person. |
| Gameplay/Interact or Gameplay/Pause | Interaction request or menu pause | A prompt or menu never changes actor identity. |

The action path includes the map. Clip names are case-sensitive within a rig. Repeated words in different categories are allowed. Preserve existing F1 names such as FlyForward and the generator file flygen.py. No churn to serialized assets for style alone.

## Space and ownership

- Each controllable actor has a separate PlayerRoot. Handoff redirects input and camera follow to the new actor. It never teleports one root onto the other.
- CameraTarget is the follow pivot. TrackTarget is an optional subject to keep in frame. Combat chooses its own target independently.
- While TrackTarget is set, fly "forward" along FlightCameraRig.PlanarForward and AimPitch. AimPitch is the view pitch in free look and the line to the target while tracking, because the view then aims beside and below it.
- TargetMarker draws the locked target and the candidate, which is what a lock or switch would choose next. It draws only what it is given.
- AddLook takes degrees this frame. Multiply stick input by degrees per second and elapsed seconds. Scale mouse delta by sensitivity only.
- **PlayerRoot** owns simulation and collision. Runtime interpolates its child **PresentationRoot**. Under that sit **Visual** for art and **CameraTarget** for the camera. The skeleton's **Root** bone belongs under Visual. Hips can lean without shifting collision.
- **Body length** means crown to abdomen tip. One world unit equals one reference adult body length. **Hover height**, **spread wingspan** and **capsule height** are separate measurements. Report the axis and unit. Rates use seconds. Use +Y up and +Z forward.
- F1's kid measures 0.72 body lengths with a suggested capsule radius 0.27 and height 1.15, antennae included. P1's preview capsule is radius 0.35 and height 0.90. Keep them separate until a joint clearance test. Neither profile changes world scale.
- **Heading** is horizontal facing. **View** can pitch. **Wish** is requested movement. **Velocity** is motion per second. **Displacement** is one step's travel. Distinguish desired movement from collision-resolved travel.
- **Contact** is where and when a strike clip's fist or boot arrives. It is art timing, never a **hit**. **Strike travel** is the movement across the gap that gameplay applies to PlayerRoot while the clip plays in place. Fable exports both in `Kid.json` under `moves`. Astra's combat and movement code consume them.
- **Perch** is boots resting on a surface, actor or object, ready to push off. The **anchor point** is where they rest. It is unrelated to a location `anchor` ID. A **launch** is the push off. Its **press** is the deepest crouch and its **release** is when the boots leave. An **assist** is a launch from an ally who knows it is coming. Fable exports the timings and foot path in `Kid.json` under `feet_path`, `launches` and `assist`. Astra's movement and combat code consume them, and decide what a launch does to the other side.
- **Near-ground hover** is hovering low enough for boots to touch the floor, to slide and fight there. It is flight, with the wings going. `Ground*` and `StrikeGround*` clips present it. `grounded` in `Kid.json` says when the boots sit on the floor. Fable owns those. Astra's movement code owns when it starts and ends.
- **Walk** is stepping on the floor with the wings folded. It is slower than flight. **WalkTakeOff** and **WalkLanding** connect it to forward flight without stopping. Fable exports the speed at which the boots stand still in `Kid.json` under `walk`. Astra's movement code owns the speed and when he changes between walking, near-ground hover and flight.
- **Stunned**, **Knockback** and **KnockbackImpact** are clip names. They show a state that Astra's combat code starts, moves and ends. Knockback is thrown travel and KnockbackImpact is striking a surface.
- **Sparring partner** is an adult housefly from the base in training pads. It is a practice target, neither a faction nor one of the veterans. A **hit reaction** is what a target shows when struck: flinch, launched, dazed or knocked out. `HitReactions` is presentation. Fable owns it. Health and the knocked out state are Astra's `PracticeEnemy`.
- **Block** is a held guard. **Parry** is a timed deflection that leaves the attacker open. **Parried** is the clip of that opening. **AttackPunch** and **AttackKick** are an opponent's slow attacks. Its `Strike*` clips are quick. Fable exports the clips. Astra's combat code decides what was blocked or parried.
- **Heavy attack** is a strike charged by holding the attack button. It breaks a **Block**, and a **Parry** beats it. `HeavyHold` is the charge, and `HeavyPunch` and `HeavyKick` are the release. `HeavyHoldKick` is the charge before a heavy kick, and a clip ending in `Miss` is the short swing of a charge let go too early. `ChargeEffect` shows the charge with the lines of the speed effect, which turn gold when it is ready. **GuardBroken** is a defender left open after a heavy attack lands on a block. An **aimed strike** goes for the high, middle or low part of an opponent in slow time. `StrikeHookLeft` and `StrikeHookRight` go round the side of a guard. Fable exports the clips. Astra's combat code owns the charge, zones and damage.
- **Weapon clips** start with the weapon: `Needle`, `Nunchuck`, `Staff`, `Pebble` or `Reel`. `*Guard` is the ready pose and `*Charge` holds a heavy attack. The **loose part** is the free nunchuck stick, the pebble or the **fly paper head**, which is the sticky end. **Snared** is a captive wrapped in fly paper. `ReelPull` hauls one in, `ReelTow` is being dragged by a heavy one, `ReelPayOut` flies with the line behind him and `ReelHook` ties its tail to something. Fable exports the clips and draws the line. Astra's `WeaponRow`, `TargetLock` and `FlyPaperLine` own the rules.
- **Grab** is taking hold of an actor or object. A **throw** sends it away, and its **release** is when the hands let go. `GrabReach`, `GrabHold` and `Throw*` are the grabber's clips. `Grabbed` is the held actor's. Fable exports the hands' path, release time and direction in `Kid.json` under `throws`. Astra's combat code decides what can be grabbed, carries it and applies the throw.

## Stable identifiers

Use PascalCase for shared C# types and members, camelCase for parameters and locals. Keep established Blender socket names, file casing, serialized names and action GUIDs. Use lowercase dotted IDs for new authored gameplay records. Group names in the registry are namespaces. In shared data use the entire ID, for example `actor.kid`, `species.housefly`, `room.shiter.serum_lab` or `anchor.shiter.pod_05`. These identifiers are proposed reservations, not a claim that scenes exist.

For example, the serum handoff changes the controlled actor from `actor.dad` to `actor.kid`. Both use `species.housefly`. The spawn anchor remains `anchor.shiter.pod_05`. No character, input or location must be renamed when control changes.

Reserve `actor.veteran_01` through `actor.veteran_04` for the four professionals, in original pod order. Their IDs remain fixed even if callsigns or squad positions change.

## Adding a name

1. Search this page, the registry and open PRs. Reuse the exact name for an existing concept. Private helper names need no registration.
2. Reserve new shared names in the introducing PR before parallel work depends on them. Include meaning, owner and consumer. Astra maintains gameplay IDs and input after F0. Atlas proposes room and anchor IDs, and Astra reviews them. Fable maintains rig and clip exports. Both review changes to meaning across that boundary.
3. Run `python Tools/check_names.py` at repo root. For an integrated checkout use `python Tools/check_names.py --require-exports` to require F0 and F1. The check covers registered IDs, action names and types, exported clips and attachment sockets. It does not infer intent from prose or validate live scenes.
4. For a rename update producers, consumers, fixtures and docs together. Preserve Unity GUIDs. Supply a migration and a load test for persisted IDs, and retire old IDs without reassigning them. Disagreements stay on the PR. Continue independent work using the last agreed contract.
