# Escape the club

Generate the Bootstrap scene first, then choose **Flyboyz → Make club escape scene** in Unity. Play the generated ClubEscape scene. This standalone encounter uses the January floor, ranks and duel blockouts at their authored positions. It never changes campaign saves. A future story director can subscribe to ClubWorks.Escaped.

1. Find the two red tank seals below the bands. The pebble starts equipped. Aim within 16 U and tap left click twice per seal. Slots 1, 2 and 3 select fists, staff and pebble. A kick or heavy strike breaks a fresh seal in one hit.
2. The second broken seal starts a ten-second escape. The first tank erupts first. Bursts follow the runs, chambers and cargo. Fly east down the aisle through the marked vent before the fire fills it. Starting at the east tank leaves a longer flight after the west tank breaks.
3. After the vent, fly to the ledge and then the lookout. Turn the camera back toward the burning club to confirm the cargo is gone.
4. Press R during the timed leg or after a failure to retry from the last tank with a fresh clock. Elsewhere R resets the entire encounter.

## Checks

Run `dotnet run --project Tests/ClubEscape -c Release -p:NuGetAudit=false` and `python Tests/World/check_january.py`. The first check samples clear routes in the source data, both tank orders, expanding hazards, vent timing, retries and the final view. Generate the scene before running ClubEscapeTests in Unity Play Mode. Check both routes by hand for camera clearance and difficulty. The primitive fire volumes are temporary. The boss, cutscene and campaign handoff are separate work.

## Asset record P8-CLUB-01

January 2, 2027. Astra, AI-assisted original prototype geometry for Flyboyz. Generator v1 uses Editor/Build/ClubEscapeScene.cs and Runtime/ClubWorks.cs in Unity 6000.7.1f1. Deterministic placement without a random seed. Tank seals and burst volumes use Unity primitive spheres with existing January band and run materials. Screen labels use the default Unity GUI. Reuses P3-JANUARY-01, Bootstrap and P2-GEAR-01. No external downloads, audio or third-party art. Rebuild locally. Generated output stays out of source control. Pending Unity and release review.
