# P3 · Speed survey · ATLAS

Reproduce with python Tests/World/check_opening.py --write then python Tests/World/check_pace.py. Rebuild GenerateOpening. Repeat after #81 lands for the late ducts. Measurements here include #81 at 1744e72. Python checks against estimated bodies and geometry only. P3-PACE-01 is an original adjustment of the P3-OPENING-01 intake using the same generator, materials and outputs by ATLAS with ChatGPT/Codex, January 2, 2027.

Using FlightMotor at #80 0466008, full release distance is speed² / (2 × brake). A right-angle input change at constant target speed takes √2 × speed / turn rate. Lead the corner by half that time times speed to finish centred. Cruise reversal takes 0.10 s. Boost does not. At 40 U/s a 90° change takes 0.141 s. A 0.10 s delay adds 4 U before braking even starts.

| Profile | Stop | 90° lead | Stop with 0.10 s delay |
|---|---:|---:|---:|
| Precise 20 | 0.625 | 0.71 | 2.625 |
| Precise 40 | 2.50 | 2.83 | 6.50 |
| Swift 52 | 6.50 | 3.98 | 11.70 |

| Passage | Shortest leg | Minimum centred camera probe | Recommendation |
|---|---:|---:|---|
| Intake | 16 | 3.8 | Three 8 U elbow pockets replace 4 U corners. Release by the centre at latest. Re-centre before exiting. |
| Arrival | 5 | 3.8 | Cruise. Two boost turns need 5.66 U between centres. |
| Quarters | 13 | 3.8 | Boost with lead. |
| Practice, battery | 8 | 3.8 | Precise with lead. Avoid delayed Swift stops. |
| Watch | 7 | 3.8 | Brake before the command table. |
| Lab | 10 | 3.8 | Drop to cruise before pods. |
| Staging, screen | 2 | 3.8 | Brake first. Coast through the offset at cruise or hover. |
| Slot, leaf | 8 | 7 | Level approach. Hover before the 1.65 × 2.1 slot. No boost. |
| Service | 5 | 3.8 | Use the reunion pause before the lift. |
| Bunks | 7 | 3.8 | Lead the climb. |
| Fan | 24 | 3.8 | Wait clear of sweep. Timing belongs to P7. |
| Grass | 5 | 3.8 | Cruise for the root dip. |
| Reserve | 12 | 3.8 | Easier fast route. |
| Trial door, seat, mouth, outlet, entry | 21.2, 17, 8, 4, 5 | 7 | Straight last two legs share braking space. Stop the dive before pivoting toward the mouth. |

Camera column uses a 0.2 U box on the centreline up to 7 U back at both ends of each leg. No yaw interpolation, target lock offset, floor correction, wing or other actor. Fable should retest off-axis turns and check the slot looking down. The curve sweep checks isolated corners. It does not guarantee two overlapping turns. Centre release fits the enlarged bends, but late reaction does not.

The ring card's 693–698 U from release gives a nominal 35 s at cruise or 17.5 s at continuous boost. Both omit the lead-in, boost limits, pauses and interactions. Time the full attempt before lengthening the route.
