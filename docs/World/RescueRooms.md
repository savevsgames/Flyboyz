# P3 · Rescue room inspection

ATLAS · #28. The two shells show the post-surge, pre-release geometry. The lab owns the corridor, leaf and five open cradles. Engineering owns the suspended AA hoist, isolation bench and battery exit. No actor, water, trigger, lock or checkpoint logic. Inspect separately from the training shortcut.

## Generate

From the repository root use Python 3.10 or newer. The existing survey is the authority for room bounds, pod roots, service link, crossing and holding points.

    python Tests/World/bake_rescue.py --write
    python Tests/World/check_rescue_rooms.py

Use **Flyboyz → P3 → Generate engineering and serum lab** outside Play or start Unity with the project closed.

    & $env:UNITY_EDITOR -batchmode -nographics -quit -projectPath "$PWD/Unity" -executeMethod Flyboyz.Editor.Generation.SurveyRoomGenerator.GenerateRescue -logFile "$PWD/RescueRooms.log"

Require exit 0 and P3 RESCUE PASS. Generate twice. Expect identical assets on the second run. Check the original Generate command still reproduces hangar and atrium, then run python Unity/BuildTools/check_meta.py. Only commit the two new folders and metadata under Unity/Assets/Flyboyz/Generated/Survey. Both roots go at zero with identity rotation and unit scale. Existing Survey materials are shared.

| Folder | Prefab | Parts | World solids | Empty transforms |
|---|---|---:|---:|---:|
| Engineering | GeneratedBlockout.prefab | 27 | 25 | 3 |
| SerumLab | GeneratedBlockout.prefab | 62 | 58 | 15 |

## Camera and placement checks

Under room.shiter.serum_lab, anchor.shiter.pod_01 through anchor.shiter.pod_05 are the actual root transforms. All face +Z. Veterans use the first four, Kid the gold fifth. Follow the open fronts toward the high east exit. Check the following narrow spaces in Unity.

- Each cradle clears 2.4 wide by 3.4 high. At root height the top clearance is 1.2. Check helmet, fade, backing out and escape from all five. Gaps between housings are 1.5. These are incidental gaps.
- The closed door has a 1.65 wide × 2.1 high aperture, 0.6 deep. Centre at (33, −108, −44) facing +X. Approach level from (29, −108, −44). Check reverse, 20° down and camera recovery. The four leaf.* panels can be disabled together in a disposable instance to inspect full release. Both sizes physically fit the crack. P4/P7 must enforce eligibility.
- The hoist has a 2.77 high space above its cell and two support straps. The main route stays west of the load. Check the camera if flying between straps.

Local socket.hold.1 through .4 mark the veterans. socket.crossing, socket.far_fork and socket.reunion are placement aids only. After the fork, fly through the reunion centre, then climb diagonally from (46, −108, −44) to (49, −100, −44). Turn north into Engineering. The silver strip overhead and red bench face mark the new room. Avoid registering these local inspection names as gameplay events.

Tests compare the bake to its source, check nominal and resized geometry, sweep from every cradle, verify the narrow opening and the released path, and sample the corridor walls. Verify lighting, camera, control feel and collider seams separately in Unity.
