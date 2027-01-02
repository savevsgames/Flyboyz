# 05 · The ladybug’s view

[Plan and side view of the corner](Cutaway.svg) · The numbers are the camera marks. Orange dots are actor positions. The upper rails are the existing straw runs.

Come out of the title on a wide view between the giant tanks, looking south at the backs of the two western infusion chambers. The paper cups, gum seals and straws are the ones the player will fly past later. Mantis has stopped practising. Dr. Longlegs watches three trial flies on the inspection ledge. Two tabs behind the flies are dark. The third catches the light. Let the cut to that last tab draw the eye to the smallest figure in the room.

Greg set the trial at the chambers. The spy’s viewpoint and the report are proposed staging. If Smitty and Stiltz appear here, they report that the I8 is gone and Fliesenhover drowned. This is what they think happened. Leave Dad’s survival for the later reveal. The order to accelerate phase two can carry over the close shot.

## Camera marks

At identity in world XYZ, 16:9. Both sockets face −Z. Use separate shots. The narrow view crosses the actors’ stage if treated as a continuous camera move.

| Socket | Eye | Look at | Vertical field | Framing |
|---|---|---|---|---|
| spy.wide | (39,19,286) | (39,19,265) | 55° | Mantis, Longlegs, the two reporters and all three flies |
| spy.close | (51,16,272) | (51,16,258) | 51° | Three trial flies framed against cup.1, the gum line just above |

Use socket.mantis and socket.longlegs above the dark dais. The visitors hover at socket.smitty and socket.stiltz. The three trial flies sit at socket.test.0 through socket.test.2 from west to east. These are blocking centres. Check the final character silhouettes and relative heights in Unity. Only pads, flags and sockets are present. No characters, dialogue, timing or camera scripts.

## Generate and inspect

1. On top of #128 run python3 Tests/World/check_cutaway.py --write then run without --write. The tests compare the base geometry and markers to JanuarySites.json, check the original flight route and test eight corners of each subject volume against solids and 92% of the camera frame.
2. In Unity run Flyboyz → P3 → Generate enemy cutaway twice. Compare outputs and inspect Cutaway_study_ranks at identity **in place of** January_study_ranks. Both contain the same room and original sockets. Do not load the two together.
3. Check that the end of the overhead run stays outside the close shot, the last amber tab reads and the later player route still clears the new shelf.

P3-CUTAWAY-01 · Original proposal for Greg by ATLAS with ChatGPT/Codex, January 2, 2027. Python 3.12, deterministic. Uses P3-JANUARY-01, P3-ROOMS-01 palette and project cube generator. Tests/World/check_cutaway.py emits docs/World/Cutaway.svg and CutawayStudy.json under Unity/Assets/Flyboyz/Editor/Generation beside CutawaySurvey.cs. Unity 6000.7.1f1 output at Assets/Flyboyz/Generated/Survey/Cutaway_study_ranks/GeneratedBlockout.prefab with metadata. Phone sheet based on the ATLAS pocket atlas layout using system text. No imports. Disclose AI assistance.
