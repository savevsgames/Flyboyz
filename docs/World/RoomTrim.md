# Headquarters prop pass two

ATLAS, January 2, 2027. Prototype for close inspection. All shapes and placements are original, authored with ChatGPT/Codex for Greg. No external downloads, textures, fonts or audio. Use the disclosure in [Assets](../Assets.md).

## Rebuild

1. From the root run `python3 Tests/World/check_trim.py --write`, then `python3 Tests/World/check_trim.py`. Python 3.12 reads both Joined room tables and the hoist travel definition. Change the dimensions in `trim` and rebuild. Commit RoomTrim.json with its stable metadata under Editor/Generation.
2. In Unity 6000.7.1f1 follow [the first pass](RoomProps.md) through Dressed. Outside Play use **Flyboyz → P3 → Generate second room props** (RoomPropSurvey.GenerateTrim). It reuses Shape, built-in cubes and cylinders, and the survey materials. It checks each saved overlay for positions, renderer bindings and zero colliders.
3. Preview one Trim prefab alongside its matching Dressed prefab, both at identity. Swap both together for Settled. Keep Joined nested only once inside Dressed. Trim is optional and has no role in room lookup, mission state or collision. No scene or build wiring in this pass.

## Output manifest

Under `Assets/Flyboyz/Generated/Survey/Trim{Opening|Settled}_{suffix}/GeneratedBlockout.prefab` plus Unity folder and prefab metadata. Each detail group culls below 4% relative screen height. The existing proxy geometry stays in the room at distance.

| Register suffix | Room suffix | Opening / settled pieces | Check up close |
|---|---|---:|---|
| H2 | hangar | 4 / 4 | The staple drops 9 units. Its wire lengthens to the roof. |
| A2 | atrium | 6 / 12 | Narrow strands pick out the existing leads. Three broken ends hang from each shortened lead. |
| B2 | barracks | 24 / 24 | The bands turn with the fallen berths. |
| T2 | training | 6 / 6 | Two spool ends frame the bottom of the ruler. |
| E2 | engineering | 3 / 3 | The copper fork sits above the isolation strip. |
| C2 | i8_command | 32 / 32 | Read the three notches on each key. Desks 3 and 7 expose theirs sideways after the fall. |
| L2 | serum_lab | 40 / 40 | Seven graduations each. Pod 05 alone has amber marks. |

Python checks both recipes against the committed data, asset IDs, damage landmarks, the five chamber interiors and two sightlines. Unity generation, inspection for overlap and distance transitions, and flight acceptance remain with Fable. No moving or timed effects are baked here.
