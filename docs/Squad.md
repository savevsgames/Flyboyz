# P5 squad movement trial

Use `SquadFormation.Actor(0..3)` in pod order. These are the four veteran IDs expected by RescueMission. Veteran 04 is the Scout (she/her), a stealth specialist. Her name is open. She treats the kid as a little brother. Keep the other roles unassigned until the squad data lands.

## Fixed step

1. Pass the controlled root and its last valid planar heading to Slot. In open flight the pairs trail 2.5 U and 5 U behind. Regroup places them at the four corners around the player. Keep the slots fixed per ID. In a narrow passage supply authored waypoints or hold positions instead of the open formation.
2. Call Step once per veteran per fixed tick with the measured position. The clearance callback must check the whole swept body, other actors, water, doors and mission access along the segment. Apply the proposed position through the movement owner. Feed the actual resulting pose back next tick. The trial uses 14 U/s follow, 22 U/s regroup and a 0.15 U arrival tolerance.
3. After half a second without progress the veteran tries a two-leg bypass. Both segments must be clear and the movement remains speed limited. If the path is sealed, wait and recheck. Update the route externally for longer obstructions. Reset the formation on teleport, checkpoint restore or a change of mission route.
4. During rescue keep all four at the dry hold points until the kid releases the leaf. Never send a veteran through the crack. After release steer through the main door. Regrouped only describes relative formation. Feed actual reunion-volume occupancy for the kid and all four veterans to RescueMission.SetPresent before advancing the objective.

These are movement rules and simulated positions. They do not add scene objects, tactical command privileges or navigation meshes. Run `dotnet run --project Tests/Squad -c Release` for follow, regroup, clearance, a blocked gate, recovery despite stationary feedback and a reset.

## Unity stand-in trial

Attach `SquadFollow` to the controlled root and call Configure with four independent visual transforms in veteran ID order. Give these roots no other movement owner. The adapter reads planar movement, retains heading through a stop or vertical dive and resets guidance on PoseReset. Checkpoint code places the roots. Call Follow(false) to trail, HoldAt with four world anchors for an authored passage, or Follow(true) for reunion.

The adapter sweeps against solid World geometry and reserves space for the pilot and other roots. The Scout uses her measured 0.705 U sole offset. The unassigned three use the default adult capsule until presets are mapped. Set Permission before enabling a rescue route to veto segments across water, closed gates and other mission exclusions, including both legs of detours. Without it only solid geometry and squad separation apply. Regrouped does not award mission progress. A follower who stays more than 6 U from his place for 3 s catches up through solid geometry and the others, until he is near the pilot and in free space. `Permission` still holds him back at closed mission gates. Test with AVeteranLeftBehindAWallCatchesUp.

Moving slots track even below the arrival tolerance. Beyond 2 U of lag, a moving slot increases follow speed progressively up to 60 U/s at 6 U so the 52 U/s pilot cannot outrun the group indefinitely in open flight. Stationary goals and detours retain their ordinary limits. Test with FourVeteransRespectGateAndRegroup in Unity. No scene or model changes in this trial.
