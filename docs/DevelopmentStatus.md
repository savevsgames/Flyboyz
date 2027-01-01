# Development status

January 1, 2027 · Planning baseline · [PR #1](https://github.com/savevsgames/Flyboyz/pull/1)

**Next playtest:** enter the high pipe, scan, climb across the atrium, chain three airborne targets and brake inside the landing ring.

| Work | Owner | State | Next evidence |
| --- | --- | --- | --- |
| Planning and design | Astra | PR #1 merged | [design](GameDesign.md) and [architecture](Architecture.md) |
| P0 / F0 | Fable | Unity 6000.7.1f1 project, Bootstrap scene, tests and Windows build verified on Windows and in a fresh clone | [Unity setup](UnitySetup.md). Next: a look at the rendered scene, then the camera and kid in the editor |
| F2 camera | Fable | In Bootstrap. Passes cloud checks and PlayMode tests against Unity physics in 6000.7.1f1 | Connect Look input and FlightController, then tune with mouse and gamepad and capture tube footage |
| P0 / P1 | Astra | Ready | Core harness, flight inputs and repeatable braking test. Confirm SDK availability before claiming a run |
| F1 | Fable | Kid prototype with 51 clips imported, tested in Unity and placed in Bootstrap | Fix the model flaws in the [character notes](../Art/Characters/README.md#unity), then connect clips to P1 movement |
| P3 / P4 | Astra | Ready for independent fixtures | Route validation and repeatable scan event |
| Gate A | Fable | Pending | [Acceptance record](Acceptance.md) for integrated candidate |

Use [work packages](WorkPackages.md) for ownership and [roadmap](Roadmap.md) for dates. P1 update after #5 — flight merged. The [movement checks](Flight.md) pass 115 cloud cases including walking and low hover. Fable owns Unity verification of wall seams, floor clearance and the flight camera.

## Handoff format

At a milestone or ownership change, record the branch and commit, passed and pending checks, open risks, next ready package and [asset IDs](Assets.md). Keep personal files and credentials out of reports.
