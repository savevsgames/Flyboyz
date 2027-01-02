# 02H · The last night in the attic

ATLAS · Proposed staging for [the family home](City.md#02h--coming-home). Use the same pocket of the attic for the quiet arrival, the attack and the departure. The boards occupy about 60 × 73 cm at the provisional 6.5 mm reference. The house and white picket fence continue beyond the screen. This study covers the playable pocket and one cutaway for the flashback.

## Play the space

Use Attic_study_attic alone at identity. Coordinates below are world XYZ. Preview from (46,25,8) toward (46,12,58). All markers are local inspection sockets. No new mission names, actors, cutscenes or cameras.

From the screen, the feathered shadow over the table belongs to three heavy cookbooks. The family eats at a button beside their cloth patch. A cup and a pair of seats set the fly scale. The wall of books, cropped rocking horse, jumper sleeve, toy blocks, albums and Christmas baubles are storage landmarks. Their silhouettes are compressed into the inspection pocket. Extend the human objects beyond the playable area in final art. Keep the home open to the floorboards.

1. Follow socket.arrival.0–4 through the 16 × 14 screen tear. At the patch the fly mother stands at socket.mother beside the button. She leaves for news of Dad. The kid settles at socket.sleep. This is a hover mark above the bedding for the wake-up, with the pillow on his far side.
2. Two moths enter the dark lower opening along socket.moth.0.0–2 and socket.moth.1.0–2. They rise together over the slit. The spider strikes from under the lowest cookbook along socket.spider.0–2. The kid can break right along socket.evade.0–3 and climb through the second gate. Keep socket.intruder.0–3 available for pursuit under the yarn.
3. Run socket.lap.0–8. The spool gates have 19 U between uprights and 13 U between rails. Pass low, climb 12 U, then turn right before the cork and come back along the bare floorboards. Fly at 20 U/s first. Test 40 U/s on the long return. Leave time to bank before each corner.
4. At the back of the course, split left at socket.out.0 and dive beneath the yarn. Slip past the patch and turn toward the original screen. The kid heads back to the mitt. His room stays intact.

## Light and ambush

Light only the narrow upper slit at Z 112, X 16.7–21.3 and Y 21.2–23.2. Leave the broad inlet under it dark. Viewed from socket.sleep, the two overlapping 2.55 × 2.56 wing envelopes from #189 hide all four corners when centred at (17.75,21.7,110) and (20.25,21.7,110). Check offset views with actual wing shapes in Unity. The geometry defines the aperture and two attack lanes. Fable supplies the beam and lighting change. Astra owns the warning and attack timing. The spider waits at (3,5,64), hidden from the arrival view. Leave the path clear until the warning starts.

## Earlier memory

At the safehouse before the lab trip, cut to a separate set underneath the boards. No tunnel connects the two moments. The kid and Dad watch from socket.listen.kid (43,−9,28.5) and socket.listen.dad (49,−9,28.5). Look between the pleats to the reporter’s notebook (25,−66,84) and the lab worker’s badge (68,−66,84). Their conversation about the lab leak helps the kid choose where to search. Only the rail and close landmarks below it are built. The humans and their room continue off the study.

## Rebuild and acceptance

Run python3 Tests/World/check_attic.py --write then run without --write. The tests check the committed bake, all actor envelopes, a 6 U wide and tall corridor along each scripted polyline, the first view, moth entries, eclipse projection, spider approach and both sightlines from each listening position. In Unity run Flyboyz → P3 → Generate family attic twice and compare results. Check the camera on the bedside turn, gate climb and yarn dive, then judge pursuit spacing with an actual opponent. Flight, lighting and timing await Fable and Astra.

P3-ATTIC-01 · Prototype for Greg by ATLAS with ChatGPT/Codex, January 2, 2027. Original deterministic Python 3.12 geometry in Tests/World/check_attic.py. Uses survey_shapes, the project cube generator and P3-ROOMS-01 palette. AtticStudy.json and AtticSurvey.cs under Unity/Assets/Flyboyz/Editor/Generation. Unity 6000.7.1f1 output under Unity/Assets/Flyboyz/Generated/Survey/Attic_study_attic/GeneratedBlockout.prefab plus metadata. The same original recipe covers the storage objects, table settings and louvre mask. No imported assets. Disclose AI assistance.
