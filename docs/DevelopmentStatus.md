# Development status

January 1, 2027 · Planning baseline · [PR #1](https://github.com/savevsgames/Flyboyz/pull/1)

**Next playtest:** enter the high pipe, scan, climb across the atrium, chain three airborne targets and brake inside the landing ring.

| Work | Owner | State | Next evidence |
| --- | --- | --- | --- |
| Planning and design | Astra | PR #1 merged | [design](GameDesign.md) and [architecture](Architecture.md) |
| P0 / F0 | Fable | First playable build: Bootstrap has the flight controller, camera, mouse and keyboard, animated kid and a practice course | [Controls and test results](UnitySetup.md#flying-in-bootstrap). Next: Greg flies it |
| F2 camera | Fable | In Bootstrap, following real flight with mouse look | Tune by hand with mouse and gamepad and capture tube footage |
| P0 / P1 | Astra | Flight controller merged and tested against Unity collision. Open flaw: crossing the seam in a long wall face can lift or drop him by up to about 1 unit | Fix the wall bob, then confirm with the PlayMode wall-slide test |
| F1 | Fable | Kid flies with matching hover, cruise, boost, climb, dive, bank and brake clips | Walk, walking take-off and landing are in the [character notes](../Art/Characters/README.md). Connect them once movement reports when he is on the floor |
| P3 / P4 | Astra | Ready for independent fixtures | Route validation and repeatable scan event |
| Gate A | Fable | Pending | [Acceptance record](Acceptance.md) for integrated candidate |

Use [work packages](WorkPackages.md) for ownership and [roadmap](Roadmap.md) for dates. The [movement checks](Flight.md) pass 115 cloud cases including walking and low hover. Fable owns Unity verification of wall seams, floor clearance and the flight camera. There are no production assets yet, and no playtest has been recorded.

## Handoff format

At a milestone or ownership change, record the branch and commit, passed and pending checks, open risks, next ready package and [asset IDs](Assets.md). Keep personal files and credentials out of reports.
