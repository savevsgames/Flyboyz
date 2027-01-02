# Flyboyz production roadmap

January 1, 2027 · v0.2 · [Game design](GameDesign.md)

**First playable goal:** fly into S.H.I.T.E.R., chain three airborne targets at different heights and brake inside a marked landing ring. A player should want another lap before we add finished art.

This is a proposed schedule. No gameplay milestone has passed yet. Greg directs the game and controls release. Astra integrates routine work on dev. Fable reviews major changes and accepts candidates for main. Astra owns movement and combat rules, encounter state and automated tests. Atlas owns world design and level generation. Fable owns Unity scenes, camera, animation, builds and art integration. Invite Greg to playtest without holding up independent development. Keep a single shared playable build.

[Current work](DevelopmentStatus.md) · [Packages](WorkPackages.md) · [Acceptance](Acceptance.md) · [Asset register](Assets.md)

## Milestones

| Target in January | Deliverable | Advance when |
| --- | --- | --- |
| M0 · 1–2 | Fresh Unity project, Windows build, primitive flight room, documented editor version and input actions | A clean checkout opens, builds and starts at the same spawn |
| M1 · 2–4 | Father flight, follow camera, entrance pipe, scan gate, vertical atrium | A tester can fly in, stop, reverse, climb and land without losing orientation |
| M2 · 4–6 | Training targets, aerial chains, counter, Fly Time, first squad order | An uninterrupted 30-second capture shows a deliberate target switch, dodge and recovery |
| M3 · 6–9 | All six base branches, son following, short conversations, training and five pods | A new player reaches chamber 05 without developer directions |
| M4 · 9–12 | Attack, control transfer, flooding, blocked route, kid bypass and surface reunion | Finish intact and damaged routes in one session. Retry from each checkpoint without a softlock |
| M5 · 12–15 | Villain reveal, planning beat, first squad assist, household ambush and club approach | The kid resolves a problem the adults cannot and leads one useful action |
| M6 · 15–18 | Longlegs, Mantis, shipment outcome, ending, restart | Play from the fence to credits in a packaged greybox build without debug commands |
| M7 · 19–24 | Improve readability, sound, performance and encounter pacing. Capture trailer from real play | Fresh players finish, gameplay duration is verified and release candidate passes below |
| Release · 25–28 | Target submission January 25. Reserve remaining days for verification and fixes | Confirm entry receipt, ownership proof and review status before deadline |

Art runs throughout. Compare one gameplay screenshot with its concept at each milestone. Integrate the kid first, then enemy silhouettes, then environment detail. Retain the greybox collision shapes until a playtest demonstrates a reason to change them.

## First work packages

| ID | Proposed owner | Work and evidence |
| --- | --- | --- |
| M0-01 | Fable | Select and record the installed Unity editor and render pipeline. Commit project settings, package lock, Unity ignore rules and required asset metadata. Record how to open and build. |
| M0-02 | Astra + Fable | Use the [first integration contract](Architecture.md) and flag deviations. Express tube clearance and braking distance in fly lengths. One component advances movement. |
| M1-01 | Astra | Implement configurable acceleration, braking, hover, boost and speed limit. Test diagonal inputs, release from boost, reversal and the same timed input at several render rates. |
| M1-02 | Astra + Fable | Astra generates the fence, seat opening, high pipe, scan gate, atrium and landing ring. Fable tests wall and ceiling camera clearance. |
| M1-03 | Astra + Fable | Fly the same course with two tuning presets. Record overshoots, collisions, camera obstructions and which felt better. Keep the winning values in a shared profile. |
| M2-01 | Astra | Score reachable targets by aim and distance. Exclude occluded targets. Test stacked enemies, a disappearing target and a wall between strikes. |
| M2-02 | Fable | Add facing markers, attack anticipation, hit feedback, Fly Time cues and a visible next-target indicator. Capture a real-time pass and a slowed review pass. |

M0-01 and movement design can proceed together. Agree on M0-02 before connecting scene motion. For each review include the commit, how to run it, what passed, known issues and one clip or screenshot for visible changes.

## Early decisions and cuts

- **January 4:** if the tube or vertical turn causes disorientation, simplify camera banking and increase clearance before adding speed.
- **January 6:** if combat misses the intended target, reduce enemy density, improve the cue and test again. Hold additional moves.
- **January 12:** if flooding breaks progression, use staged water heights and authored failures. Keep the kid's bypass, the rescue and the sunny reveal.
- **January 18:** freeze new systems. If the campaign is incomplete, combine the club perimeter with the main floor, use one contextual squad order and tell the villain cutaway with in-engine poses. Keep the final fight.
- **January 22:** cut optional content that introduces blockers. Expand short playtime through meaningful encounters and alternate tactics. Do not count cutscenes, idle time or forced retries as gameplay.

## Playtest record

Sessions are in [playtests](Playtests.md).

Record build, tester, input device, hardware, start and finish, active play minutes, time spent lost, deaths, skips and first point of confusion. Ask what they thought they could do next. Keep a short list of reproducible blockers separate from preferences.

| Segment | Initial active-play budget |
| --- | ---: |
| Arrival, base and training | 8–11 min |
| Flood and escape | 5–7 min |
| Regroup, household and approach | 8–11 min |
| Club and finale | 11–15 min |
| **Total to test** | **32–44 min** |

These are estimates. Run at least one uninterrupted fresh-player session and a fast-route check. Record actual times before claiming the game meets the minimum. Use testers outside the jam Discord.

## Release checklist

Planning baseline from the [official rules](https://joinaigamejam.com/#/rules) read January 1. Recheck final terms, eligibility and submission requirements before release.

- [ ] Confirm with organizers how the existing setting may be used. Keep dated evidence of new game work, a reuse and credit log, and AI tool disclosures. Keep the original tabletop manuscript and working reference art out of public commits unless Greg chooses to publish them.
- [ ] Verify creator accounts, Discord eligibility and team details before first submission. One entry per participant.
- [ ] Confirm a clear beginning, ending and at least 30 minutes of gameplay. Test pause, retry, checkpoint reload, control handoff, loss, victory and a second run.
- [ ] Proposed target is a free Windows itch.io build. Check the standalone ZIP on a clean machine, including size limits of 512 MiB compressed and 2 GiB unpacked. Keep the submitted build unchanged after verification.
- [ ] Capture a trailer of at least 60 seconds including at least 30 seconds of uninterrupted gameplay. Try a continuous flight-to-combat sequence. Check the public trailer and description for prohibited download directions.
- [ ] Submit early, complete ownership verification and monitor review status. Deadline is January 28 at 11:59 PM Central, 10:59 PM Calgary time. Qualifying runs January 29–31 and the showcase is February 1.
