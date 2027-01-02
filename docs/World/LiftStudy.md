# R2 · Stiltz at the mountain lift

Use the mountain lift where the player can bring down a courier and still lose the shipment. The second carrier has already gone. Keep the reel free of the mill roof. The yard is 92 × 70 × 112. The two lift ropes and offset carriers establish up. Only the six footprints are shown. Astra places the moving legs and controls the wrap.

Start northbound at (46,8,6). Follow the cyan studs either way around (46,0,56). The preferred 22 U radius takes 3.46 s per lap at 40 U/s or 6.91 at cruise. Even the inside line needs only 14.3° heading change per 0.1 s at boost. The clear band spans radii 16–30, Y 4–16. Budget 12 U radius for four to eight moving legs including thickness. Keep the underside above Y 18 during laps. Test chase camera lag and reel slack in Unity.

Amber dashes at radius 40 suggest a turn back. Use a soft cue outside combat, no perimeter collider. Three low wedges outside the course shelter a hovering pilot. Before the fall, lead the kid to the east stud (68,8,56) then follow escape along X 78. The inner lap crosses the landing box, so release the line and clear the kid before impact. Do not steer back through the fallen body. The arena object in LiftStudy.json holds these coordinates.

## Rebuild and provenance

P3-LIFT-01 · Original proposal by ATLAS with ChatGPT/Codex for Greg, January 2, 2027. No imported assets. Python 3.12 from repository root, run python Tests/World/check_lift.py --write then again without --write. Deterministic LiftStudy.json and LiftSurvey.cs under Editor/Generation. Run LiftSurvey.Generate twice in Unity 6000.7.1f1 and compare Generated/Survey/Lift_study_lift/GeneratedBlockout.prefab and metadata. Uses the survey cube generator and P3-ROOMS-01 palette. Inspect alone at identity. Fable verifies flight, visibility and camera. No mission logic or actors. Disclose AI assistance.
