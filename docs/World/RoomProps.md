# First room props · ATLAS

P3-PROP-H1 through P3-PROP-L1 are seven original families listed in [Assets](../Assets.md). Use with the exact [Joined rooms](Panels.md) from #107. All placement comes from the matching room's baked host centre, including the fallen watch and tipped locker. Nothing moves on its own. No third-party art, runtime scripts, scene edits or new collision.

## Rebuild

1. Run python Tests/World/check_room_props.py --write with Python 3.12, then python Tests/World/check_room_props.py. The first command writes RoomProps.json from JoinedOpeningRooms.json and JoinedSettledRooms.json. Run the name checks and metadata checks on the combined checkout.
2. Outside Play, generate both sets with PanelSurvey.Generate and PanelSurvey.GenerateReturn. Run Flyboyz.Editor.Generation.RoomPropSurvey.Generate twice. Require P3 ROOM PROPS PASS and no second-run changes. Stop on a stale host. Rebuild from the matching source instead of moving the wrapper.
3. Inspect DressedOpening or DressedSettled at identity in a disposable scene. Each wrapper **already contains** its Joined room as a nested prefab. Never stack a wrapper over a second room instance. Original prefabs stay unchanged. Runtime room lookups that expect an immediate room child must still use the Joined instance. These wrappers are presentation studies only.

## Asset manifest and flight card

Every row produces two prefabs under Unity/Assets/Flyboyz/Generated/Survey/Dressed{Opening,Settled}_<suffix>/GeneratedBlockout.prefab with folder and file metadata. RoomProps.json records every local piece by key, tint, shape, XYZ size and offset. Prefix each group with its local code and existing host name. All seven use RoomPropSurvey.cs, Tests/World/check_room_props.py and Unity cube/cylinder references.

| Code and suffix | Near parts per state | Existing far renderers | What to inspect |
|---|---:|---:|---|
| H1 hangar | 6 | 1 | Rolled landing lip, inset and three amber stamps. Check the pad edges from the intake. |
| A1 atrium | 15 | 3 | Both dial faces, marks, chipped bezel and original hands. Check the shifted centre after the drop. |
| B1 barracks | 24 | 4 | Recessed paper, metal folds and berth edges. The fallen first locker faces up. |
| T1 training | 24 | 1 | Ruler offcut with 23 ticks. Read the three existing bars through a fast dive. |
| E1 engineering | 5 | 1 | Cell, two ends, insulating band and button. Check both straps and the gap overhead. |
| C1 i8_command | 3 | 1 | Rounded pedestal, rim and inset lid beneath the lake and crater. Verify eight stations. |
| L1 serum_lab | 30 | 10 | Split caps and bases on five vials. Four cyan, fifth amber. Check extraction and the face-on shot. |

Each complete state adds 107 visual primitives. Twenty-one host renderers serve as the distant representations. Unity uses a two-level LODGroup per host, switching at 9% relative height. Verify transitions at cruise, boost and back. Objects use the existing shared materials. In the saved wrapper, verify the nested source, unchanged transform, collider count, no detail colliders and LOD links. Confirm in Unity that the pilot can land, slide and pass the same openings. Curved details retain the original box physics, so check for visible gaps at rounded corners. No frame-time result is claimed.
