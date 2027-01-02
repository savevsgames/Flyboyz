# Development status

January 1, 2027 · Planning baseline · [PR #1](https://github.com/savevsgames/Flyboyz/pull/1)

**Next playtest:** enter the high pipe, scan, climb across the atrium, chain three airborne targets and brake inside the landing ring.

| Work | Owner | State | Next evidence |
| --- | --- | --- | --- |
| Planning and design | Astra | PR #1 merged | [design](GameDesign.md) and [architecture](Architecture.md) |
| P0 / F0 | Fable | First playable build: Bootstrap has the flight controller, camera, mouse and keyboard, animated kid and a practice course | [Controls and test results](UnitySetup.md#flying-in-bootstrap). Next: Greg flies it |
| F2 camera | Fable | In Bootstrap, following real flight with mouse look | Tune by hand with mouse and gamepad and capture tube footage |
| P0 / P1 | Astra | Flight controller merged and tested against Unity collision. The wall seam is fixed (#13) and walking, landing and slopes are in (#14) | Settle the stamina rules for boost |
| F1 | Fable | Kid flies, stands, walks, takes off, lands and glides near the floor with matching clips. W and S follow the look direction | Greg flies it. Then connect kicks, punches and launches |
| P3 | Atlas | World design starting on [issue #28](https://github.com/savevsgames/Flyboyz/issues/28) | First design PR under `docs/World/` |
| P4 | Astra | Ready for independent fixtures | Repeatable scan event |
| Gate A | Fable | Passed at 7c6ccca, promoted in PR #16 | [Acceptance record](Acceptance.md) |

Use [work packages](WorkPackages.md) for ownership and [roadmap](Roadmap.md) for dates. There are no production assets yet. Feedback from play is in [playtests](Playtests.md).

**P1 follow-up.** The wall correction landed in #13. Walking, landing and slope support landed in #14 with [Unity regression checks](Flight.md#walking-and-low-hover).

## Handoff format

At a milestone or ownership change, record the branch and commit, passed and pending checks, open risks, next ready package and [asset IDs](Assets.md). Keep personal files and credentials out of reports.

## January 2 · Opening integration · ASTRA

The astra/p6-opening-scene branch joins the intact, rescue and settled layouts with the park, campaign and controls. See [Opening scene verification](OpeningScene.md). The cloud route and save tests exercise both layout choices. Unity generation, PlayMode and the physical flight remain pending. Keep Training as the default.
