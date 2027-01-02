# Concurrent geometry budget · ATLAS

Count every cube in the seven-room inspection, all foreground and distant park shapes, plus the optional twenty door-sign cubes. Before the attack use both lids. After it remove both. Use one room set only. No actors, lights, transforms without renderers, VFX or runtime fan included. Figures below are original parts → joined parts, then original colliders → joined colliders.

| Area | Opening parts | Opening solids | Settled parts | Settled solids |
|---|---:|---:|---:|---:|
| Hangar and ducts | 262 → 104 | 254 → 96 | 123 → 109 | 103 → 89 |
| Atrium | 93 → 63 | 55 → 25 | 81 → 59 | 42 → 20 |
| Barracks | 56 → 44 | 39 → 27 | 90 → 63 | 71 → 44 |
| Training | 44 → 36 | 29 → 21 | 79 → 55 | 62 → 38 |
| Engineering | 36 → 25 | 34 → 23 | 49 → 34 | 43 → 28 |
| I8 | 51 → 35 | 45 → 29 | 51 → 35 | 45 → 29 |
| Serum lab | 59 → 47 | 58 → 46 | 66 → 60 | 58 → 52 |
| **Interior** | 601 → 354 | 514 → 267 | 539 → 415 | 424 → 300 |
| Park | 221 | 119 | 221 | 119 |
| Lids | 2 | 2 | 0 | 0 |
| Optional signs | 20 | 0 | 20 | 0 |
| **Full set** | 844 → 597 | 635 → 388 | 780 → 656 | 543 → 419 |

Join touching structural panels only within one family, tint and equal cross-section. Check exact shared faces and unchanged endpoints. Keep the first private panel key. Leave socket names, props, moving pieces, cues and landing pads alone. No eligible joins among the park slabs. Its 54 grass blades remain separate so pilots can pass between them. Joining the boxes preserves the occupied volume. Unity may still resolve contacts differently at a removed seam. Verify sliding along the widened intake and both exits. No performance numbers claimed.

Use #100 c38e26a, #98 93d11cd and #93 c17bb0d together with #96 for optional signs. Run python Tests/World/check_panels.py --write and python Tests/World/check_panels.py. Missing branch checks are marked skipped until combined. Require no skips on integration. Generate JoinedOpening and JoinedSettled twice via PanelSurvey.Generate and GenerateReturn in a disposable project. Compare origin, layers, material, swept passage and framing with the original sets, including the unchanged park. Never load the originals and replacements together.

P3-PANELS-01 · Original ATLAS reduction with ChatGPT/Codex, January 2, 2027. Python 3.12, no seed or imports. Reuses P3-PACE-01, P3-JOIN-01 and Unity references from P3-ROOMS-01. JoinedOpeningRooms.json and JoinedSettledRooms.json produce Generated/Survey/{JoinedOpening,JoinedSettled}_<room suffix>/GeneratedBlockout.prefab with metadata for the seven rooms above. No replacement park files.

## Coplanar faces · January 2

Two separate corners had overlapping faces. In the standalone gym the last unit of the entry link occupied the same place as the frame. At the headquarters practice bend the wall returns overlapped the adjoining panels. This is a geometric explanation to verify in Unity. Check both with a slow oblique pan, including from inside the tunnel.

- Standalone P3-TRAINING-01 keeps 45 solids. Stop both linings at their frames. Terminate the shaft at the ends of its framing boards and run the floor around those boards. The side walls now fill the outer corners by the seat, beyond the clear opening. Shorten the climb stripe to the lower lip. Separate the two directions of grid strips in height.
- For the seven rooms, panel_faces.py extends P3-PANELS-01. Preserve each small panel and cut only the overlapping volume from its neighbour with the same collision role. Keep the largest remaining cuts as separate boxes where needed. Raw keys remain, compacted private panel IDs can combine differently. Watch hands cross at different depths. No collision clearance is gained by weakening a wall.
- Run python Tests/World/training.py --write, then check_opening.py, check_settled.py and check_panels.py with --write from the same directory. Run check_panel_faces.py. It compares every pair of same-facing cube faces with positive shared area to six decimal places, across rooms and the simultaneous park geometry, before and after joining. Also checks TrainingLayout. Opposite faces touching along a seam are valid. Optional LOD wrappers, separately spawned actors and dynamically duplicated surfaces are outside this data check.
- Rebuild both survey sets, training and opening in Unity. Compare retry, seal and both exits. Regenerate optional dressed variants against the new bases after integration. No new assets beyond the existing procedural cube recipes.
