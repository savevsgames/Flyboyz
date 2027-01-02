# Architecture and first integration contract

[Packages](WorkPackages.md) · [Asset records](Assets.md) · [Acceptance](Acceptance.md)

These are starting defaults for the first trial. Fable can flag a conflict in PR #1. Record changes in the same PR as both sides of a contract.

## Independent ownership

Unity project root is `Unity/`. Keep docs and cloud tooling outside it. Paths below are planned.

| Path | Owner | Responsibility |
| --- | --- | --- |
| `Unity/Assets/Flyboyz/Core/` | Astra | Plain C# state, commands and rules. No UnityEngine references. |
| `Unity/Assets/Flyboyz/Core/World/` | Atlas | Level data: spatial definitions and their validation. No UnityEngine references. Astra reviews types that other systems read |
| `Unity/Assets/Flyboyz/Runtime/` | Astra | Input handoff, single movement owner, collision queries and objective bindings |
| `Unity/Assets/Flyboyz/Editor/Generation/` | Atlas | Build and validate disposable geometry from level data |
| `Unity/Assets/Flyboyz/Scenes/`, `Presentation/` under the same Flyboyz root | Fable | Bootstrap scene, camera, visual prefabs, rigs, sound, lights and UI |
| `Unity/Packages/`, `Unity/ProjectSettings/` | Fable | Editor and package pins, input backend, build configuration |
| `Unity/Assets/Flyboyz/Generated/` | Atlas | Output of the level generator: blockout prefabs and saved meshes. Never hand-edited |
| `Unity/Assets/Flyboyz/Runtime/Input/` | Astra | `.inputactions` asset. Fable supplies the initial file |
| `Unity/Assets/Flyboyz/Tests/` | Shared | In-editor tests. Each author covers their own area |
| `Unity/Assets/Flyboyz/Editor/Build/`, `Unity/BuildTools/` | Fable | Build and test entry points, `.meta` check |
| `docs/World/`, `Tests/World/` | Atlas | World design, scale references, route fixtures and cloud checks of the level data |
| `Tests/`, `Tools/` at repo root | Astra | Cloud harness linking the same core sources, scenario checks and diagnostics |

Fable creates the Unity project using the installed editor and records its exact version, scripting compatibility, render pipeline, input backend and Windows build steps. Commit required Unity metadata with its assets. Preserve existing GUIDs. Coordinate new shared folder metadata. Exclude generated caches, generated project files and build outputs. Keep Unity serialization edits with one owner per scene.

Assemblies depend in one direction: `Flyboyz.Core` ← `Flyboyz.Runtime` ← `Flyboyz.Presentation`. Core sets `noEngineReferences`. Fable edits `ProjectSettings`, and Astra requests changes such as new collision layers. Starting layers are `World`, `Player`, `Actor`, `Hazard` and `Trigger`. See [Unity setup](UnitySetup.md) for tool versions and commands.

## P1 flight contract

- One Unity unit represents one reference adult fly body length. Use +Y up, +Z forward, +X right. The kid can have a smaller clearance profile. Wings are visual. Keep colliders independent of animation.
- Read controls each rendered frame. Supply a normalized planar wish direction from camera yaw, signed climb, boost held and latched action presses. Clamp combined input length to one. Consume a press once even if multiple simulation ticks occur. Keep the last valid yaw when looking straight up. `FlightController.SetIntent(planar, climb, boost)` is unchanged and knows nothing about pitch: the Presentation driver converts forward input and the camera's pitch into planar and climb.
- Begin with a 0.02 second fixed step. Core takes prior state, intent, tuning and elapsed seconds and computes desired velocity and displacement. The runtime sweeps the body through Unity collision, resolves contact and feeds the actual position and velocity back. Only one runtime component writes the player root. No competing physics integration or animation root motion.
- `PlayerRoot` holds the simulation pose and collider, and Runtime writes it in `FixedUpdate` only. Its child `PresentationRoot` holds the interpolated pose, which Runtime writes every rendered frame before `LateUpdate`. `Visual` and `CameraTarget` sit under `PresentationRoot`. Presentation animates only below `Visual`, and the camera reads `CameraTarget` in `LateUpdate`.
- Runtime signals teleports, checkpoint restores and the control handoff so that interpolation and the camera snap to the new pose.
- Core owns a threat time scale for Fly Time and applies it to enemies and hazards. The player, camera and UI keep real time. Only the pause menu changes `Time.timeScale`.
- Test with a stationary marker or scripted preview path before Core arrives. Disable the preview driver when runtime takes ownership.
- First fixture uses a 4-unit clear bore, 8-unit landing ring and three offset airborne markers. These are trial values. Measure braking distance, target visibility and clearance before dressing the route.

## Rebuildable levels

Atlas defines positions, rotations, sizes, connections, surface roles and intact/damaged overrides. Use explicit authored layouts and fixed seeds for optional dressing. Validate IDs, reachable routes and character clearances. A graph check alone cannot prove traversal. Test the geometry in Unity.

Regenerate only a named `GeneratedBlockout` prefab under `Generated/`. Scenes hold an instance of it, so a rebuild never edits a scene file. Save generated meshes as assets. Fable keeps `Presentation` separate and finds anchors by stable string ID, never by a serialized reference to a generated object. Author materials, lights and animations there. Rebuilding twice must leave the same layout, preserve hand work and report missing anchors. No per-frame mesh rebuilding for static rooms.

Use cubes, cylinders, icospheres, rings and facing wedges first. Build the kid from rigid pieces around named pivots to test readability and wing clearance. Retain procedural geometry for modular architecture. Move individual deforming characters to original Blender rigs when pose tests justify skinning. Keep identical anchors, collision and gameplay state.

## Campaign boundary

Use stable objective and actor IDs. Dialogue, companion orders and triggers consume state changes once. Persist phase, controlled actor, doors, squad locations, flood state and safe spawn together. Verify save recovery on both sides of the handoff. Runtime signals drive effects. Audio or a missing animation must never be the only way to advance.
