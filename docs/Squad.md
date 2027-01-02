# P5 squad movement trial

Use `SquadFormation.Actor(0..3)` in pod order. These are the four veteran IDs expected by RescueMission. Veteran 04 is the Scout (she/her), a stealth specialist. Her name is open. She treats the kid as a little brother. Keep the other roles unassigned until the squad data lands.

## Fixed step

1. Pass the controlled root and its last valid planar heading to Slot. In open flight the pairs trail 2.5 U and 5 U behind. Regroup places them at the four corners around the player. Keep the slots fixed per ID. In a narrow passage supply authored waypoints or hold positions instead of the open formation.
2. Call Step once per veteran per fixed tick with the measured position. The clearance callback must check the whole swept body, other actors, water, doors and mission access along the segment. Apply the proposed position through the movement owner. Feed the actual resulting pose back next tick. The trial uses 14 U/s follow, 22 U/s regroup and a 0.15 U arrival tolerance.
3. After half a second without progress the veteran tries a two-leg bypass. Both segments must be clear and the movement remains speed limited. If the path is sealed, wait and recheck. Update the route externally for longer obstructions. Reset the formation on teleport, checkpoint restore or a change of mission route.
4. During rescue keep all four at the dry hold points until the kid releases the leaf. Never send a veteran through the crack. After release steer through the main door. Regrouped only describes relative formation. Feed actual reunion-volume occupancy for the kid and all four veterans to RescueMission.SetPresent before advancing the objective.

These are movement rules and simulated positions. They do not add scene objects, tactical command privileges or navigation meshes. Run `dotnet run --project Tests/Squad -c Release` for follow, regroup, clearance, a blocked gate, recovery despite stationary feedback and a reset.
