# P3 · Damage survey for the two upper rooms

ATLAS · [#28](https://github.com/savevsgames/Flyboyz/issues/28) · Planning data and assertions only. Run `python Tests/World/check_damage.py`. No runtime reader, mission behaviour or generated asset changes. P4/P7 retain timing, actor eligibility and checkpoint ownership.

| Checkpoint | Water | Geometry |
|---|---|---|
| BeforeSeal | Dry | Intact intake, flight deck and hanging watch |
| Protected | Surge | While sealed, the roof plate falls to the sump and rock fills the intake. The curtain is a temporary hazard separate from solids. |
| Rescued | Rescue | Rubble stays. Both original return openings close. The squad waits on the dry side of the service leaf. |
| Released, Regrouped | DoorOpen | Restore beyond the leaf. Later, request the watch drop and hoist jam. The stage alone cannot imply either has finished. |
| Ring, ruin | Survey only | After the hoist settles and the late route is permitted, retract the stopped fan guard. Leave a dry route through the two rooms. |

The plate, rock, hoist, watch and guard each have start and settled boxes. Only dust, sparks and loose ribbon are presentation-only. The watch moves down and sideways by translation in this proof. Any later tilt will need a revised swept volume. The hoist physically covers the old gallery. Its shutter closes earlier, so there is no usable return during the wait.

The survey distinguishes requested and settled pieces. Before movement, check the whole sweep against the five distinct bodies including root offsets. Missing actors invalidate the sample. On occupancy keep the previous pose and the dry approach, hold flood escalation, then sample again after clearance. Keep the guard shut while the hoist is pending. Both settled flags and a late phase are required for access. Stable restore records contain the phase, settled IDs and five dry positions. Restore the final boxes directly, without playing a fall or reopening a prior route. Protected restore remains in the sealed pods under P4.

The conservative adult envelope stands in for each veteran until measured. The checks cover each actor blocking each sweep, body overlap without root penetration, the dry waiting positions, closure of both old routes, passage through the hook and fan, and a JSON round trip of stable fixtures. They do not simulate a moving character, effects or water physics.

## One dry staging set

For Rescued, use the lab’s existing socket.staging exclusively for actor.kid. It faces +X at (25, −108, −46), derived from the lab east wall and staging link. Veterans 01–04 take socket.hold.1 through socket.hold.4 in order. The five root positions are at least 2 U apart. Discard the old kid position (28, −108, −46). Slide toward +Z by 2 U before advancing along +X to the crack, keeping clear of the veterans. The name map in damage_survey.py uses the short keys from RescueRooms.json. The generator adds the socket. prefix. Do not create a duplicate transform.

Run python Tests/World/check_rescue_marks.py. The second check uses the actual rescue JSON from #63 when present. The separate Released and Regrouped mission checkpoints still share a geometric pose. Save the checkpoint independently of geometry.
