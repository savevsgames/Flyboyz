# Concurrent geometry budget · ATLAS

Count every cube in the seven-room inspection, all foreground and distant park shapes, plus the optional twenty door-sign cubes. Before the attack use both lids. After it remove both. Use one room set only. No actors, lights, transforms without renderers, VFX or runtime fan included. Figures below are original parts → joined parts, then original colliders → joined colliders.

| Area | Opening parts | Opening solids | Settled parts | Settled solids |
|---|---:|---:|---:|---:|
| Hangar and ducts | 260 → 102 | 252 → 94 | 119 → 105 | 99 → 85 |
| Atrium | 93 → 63 | 55 → 25 | 81 → 59 | 42 → 20 |
| Barracks | 56 → 44 | 39 → 27 | 90 → 64 | 71 → 45 |
| Training | 44 → 36 | 29 → 21 | 79 → 57 | 62 → 40 |
| Engineering | 36 → 26 | 34 → 24 | 49 → 35 | 43 → 29 |
| I8 | 51 → 37 | 45 → 31 | 51 → 37 | 45 → 31 |
| Serum lab | 59 → 47 | 58 → 46 | 64 → 58 | 56 → 50 |
| **Interior** | **599 → 355** | **512 → 268** | **533 → 415** | **418 → 300** |
| Park | 122 | 105 | 122 | 105 |
| Lids | 2 | 2 | 0 | 0 |
| Optional signs | 20 | 0 | 20 | 0 |
| **Full set** | **743 → 499** | **619 → 375** | **675 → 557** | **523 → 405** |

Join touching structural panels only within one family, tint and equal cross-section. Check exact shared faces and unchanged endpoints. Keep the first private panel key. Leave socket names, props, moving pieces, cues and landing pads alone. No eligible joins among the park slabs. Its 54 grass blades remain separate so pilots can pass between them. Joining the boxes preserves the occupied volume. Unity may still resolve contacts differently at a removed seam. Verify sliding along the widened intake and both exits. No performance numbers claimed.

Use #100 c38e26a, #98 93d11cd and #93 c17bb0d together with #96 for optional signs. Run python Tests/World/check_panels.py --write and python Tests/World/check_panels.py. Missing branch checks are marked skipped until combined. Require no skips on integration. Generate JoinedOpening and JoinedSettled twice via PanelSurvey.Generate and GenerateReturn in a disposable project. Compare origin, layers, material, swept passage and framing with the original sets, including the unchanged park. Never load the originals and replacements together.

P3-PANELS-01 · Original ATLAS reduction with ChatGPT/Codex, January 2, 2027. Python 3.12, no seed or imports. Reuses P3-PACE-01, P3-JOIN-01 and Unity references from P3-ROOMS-01. JoinedOpeningRooms.json and JoinedSettledRooms.json produce Generated/Survey/{JoinedOpening,JoinedSettled}_<room suffix>/GeneratedBlockout.prefab with metadata for the seven rooms above. No replacement park files.
