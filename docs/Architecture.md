# Architecture and first integration contract

[Packages](WorkPackages.md) · [Asset records](Assets.md) · [Acceptance](Acceptance.md)

These are starting defaults for the first trial. Fable can flag a conflict in PR #1. Record changes in the same PR as both sides of a contract.

## Independent ownership

Unity project root is `Unity/`. Keep docs and cloud tooling outside it. Paths below are planned.

| Path | Owner | Responsibility |
| --- | --- | --- |
| `Unity/Assets/Flyboyz/Core/` | Astra | Plain C# state, commands, rules and level data. No UnityEngine references. |
| `Unity/Assets/Flyboyz/Runtime/` | Astra | Input handoff, single movement owner, collision queries and objective bindings |
| `Unity/Assets/Flyboyz/Editor/Generation/` | Astra | Build and validate disposable geometry from level data |
| `Unity/Assets/Flyboyz/Scenes/`, `Presentation/` under the same Flyboyz root | Fable | Bootstrap scene, camera, visual prefabs, rigs, sound, lights and UI |
| `Unity/Packages/`, `Unity/ProjectSettings/` | Fable | Editor and package pins, input backend, build configuration |
| `Tests/`, `Tools/` at repo root | Astra | Cloud harness linking the same core sources, scenario checks and diagnostics |

Fable creates the Unity project using the installed editor and records its exact version, scripting compatibility, render pipeline, input backend and Windows build steps. Commit required Unity metadata with its assets. Preserve existing GUIDs. Coordinate new shared folder metadata. Exclude generated caches, generated project files and build outputs. Keep Unity serialization edits with one owner per scene.

## P1 flight contract

- One Unity unit represents one reference adult fly body length. Use +Y up, +Z forward, +X right. The kid can have a smaller clearance profile. Wings are visual. Keep colliders independent of animation.
- Read controls each rendered frame. Supply a normalized planar wish direction from camera yaw, signed climb, boost held and latched action presses. Clamp combined input length to one. Consume a press once even if multiple simulation ticks occur. Keep the last valid yaw when looking straight up.
- Begin with a 0.02 second fixed step. Core takes prior state, intent, tuning and elapsed seconds and computes desired velocity and displacement. The runtime sweeps the body through Unity collision, resolves contact and feeds the actual position and velocity back. Only one runtime component writes the player root. No competing physics integration or animation root motion.
- Fable follows a plain `PlayerRoot` transform with a separate `Visual` child and `CameraTarget` pivot. Update the camera after movement. Test with a stationary marker or scripted preview path before Core arrives. Disable the preview driver when runtime takes ownership.
- First fixture uses a 4-unit clear bore, 8-unit landing ring and three offset airborne markers. These are trial values. Measure braking distance, target visibility and clearance before dressing the route.

## Rebuildable levels

Astra defines stable IDs, positions, rotations, sizes, connections, surface roles and intact/damaged overrides. Use explicit authored layouts and fixed seeds for optional dressing. Validate IDs, reachable routes and character clearances. A graph check alone cannot prove traversal. Test the geometry in Unity.

Regenerate only a named `GeneratedBlockout` root in a disposable scene or prefab. Fable keeps `Presentation` separate and binds it to stable anchors. Author materials, lights and animations there. Rebuilding twice must leave the same layout, preserve hand work and report missing anchors. No per-frame mesh rebuilding for static rooms.

Use cubes, cylinders, icospheres, rings and facing wedges first. Build the kid from rigid pieces around named pivots to test readability and wing clearance. Retain procedural geometry for modular architecture. Move individual deforming characters to original Blender rigs when pose tests justify skinning. Keep identical anchors, collision and gameplay state.

## Campaign boundary

Use stable objective and actor IDs. Dialogue, companion orders and triggers consume state changes once. Persist phase, controlled actor, doors, squad locations, flood state and safe spawn together. Verify save recovery on both sides of the handoff. Runtime signals drive effects. Audio or a missing animation must never be the only way to advance.
