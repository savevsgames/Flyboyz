# P3 · Three intact atrium branches

ATLAS · #28. Keep the playable shortcut separate. Place the survey prefabs at world zero with identity rotation and unit scale alongside Atrium and Hangar. Each new shell owns its bent approach and one local light socket.

| Folder under Generated/Survey | Route | Parts / solids / sockets | Inspection point |
|---|---|---|---|
| Barracks | quarters | 56 / 39 / 5 | socket.meet between benches facing eight stacked berths |
| I8Command | watch | 51 / 45 / 3 | socket.brief above the lake and crater map and eight coalition stations |
| Training | practice | 44 / 29 / 4 | socket.spar above a 6 U grid facing the three-bar screen |

Engineering is visited between bunks and briefing in the story. Its rescue study stays separate. These three branches keep the emergency screen and bunk exits sealed. No new player, actor bindings, AI or mission events.

Edit ROOMS and LINKS in Tests/World/headquarters.py to vary dimensions. Rebuild both ends of any changed connection. The gallery builder projects the same union of clear boxes along either X or Z. The checks sweep entry and return in two room sizes, verify the closed escapes and reserve a 16 × 16 × 12 fight volume.

    python Tests/World/bake_branches.py --write
    python Tests/World/check_branches.py
    python Tests/World/check_room_bake.py

Choose **Flyboyz → P3 → Generate barracks, I8 and training** or launch a fresh editor from the repo root.

    & $env:UNITY_EDITOR -batchmode -nographics -quit -projectPath "$PWD/Unity" -executeMethod Flyboyz.Editor.Generation.SurveyRoomGenerator.GenerateBranches -logFile "$PWD/BranchRooms.log"

Require P3 BRANCHES PASS. Repeat, check stable GUIDs and stage only the new folders with GeneratedBlockout.prefab and metadata in each. Check the camera at gallery turns, by the low benches, above the briefing table and while locked in the gym. Berth banks and I8 terminals have incidental 1 U gaps. The three intended approaches are 8 U clear.
