# Guard eyes and cover · ATLAS

Placement proposal for Astra. In Editor/Generation/CoverSurvey.json, guards lists room, eye, unit forward, visible sample, cover part key, approach, covered polyline and exit. All positions use world XYZ for the individual study at identity. An eye is a sight origin, not an actor root. No scene binding, detection radius, cone, suspicion, hearing or timing is assigned. Visibility means a clear segment through static World geometry only.

| Place | Watch point | Exposed choice | Concealed run |
|---|---|---|---|
| Research bench | (70,8,66), east | Lifting over the low edge at (96,7,54) | Slip behind the pen clip heel at X 89. Follow the underside to the archive control, then continue to X 117 before climbing to the feeds. |
| Kitchen | (28,15,44), toward the centre of the book | Swat lure at (6,10,43) | Hold X −23 and Y 7. The spine hides the crossing between Z 24 and 64. Follow the recess past the last page before turning. |
| Club | (0,12,78), south | Right flank at (25,20,48) has a clear ray both ways | Cross left to right at Z 36 under the hoarding’s shadow from X −15 to 15. Wait at the last edge before moving onto the exposed flank. |

Only the covered sections are guaranteed here. Entry, exit and the sound of a boost can still give the pilot away. A guard looking toward an opaque object can watch the edges on either side.

Run python Tests/World/check_cover.py --write then python Tests/World/check_cover.py with both #102 and #128 present. Require no skips. Each run is swept against all solids for three body envelopes. Every half unit or less, the named blocker must hide all eight corners of the largest pilot box. Inspect from each eye at cruise and boost. Compare actual sight loss, warning delay and hearing separately in Unity. Original spatial data, no new art or actors.
