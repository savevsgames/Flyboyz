# Independent work packages

[Calendar](Roadmap.md) · [Ownership](Architecture.md) · [Current state](DevelopmentStatus.md)

A package delivers a capability. Use smaller commits and tests inside it. Dependencies describe integration order. Start rules, fixtures and mock inputs as soon as the contract is known.

Atlas delivers P3 and the environment states that P7 uses. Astra delivers the other packages in this table.

| Package | Depends on | Deliverable and check |
| --- | --- | --- |
| P0 Foundation | PR #1 baseline | Match core build target to Fable's editor, link test sources, run a clean smoke test |
| P1 Flight | P0 contract | Flight step, tuning presets and primitive course. Brake, reverse, clear pipe and land |
| P2 Combat | P1 poses | Aim, chain, counter, Fly Time. Hit three staggered targets and reject occluded ones |
| P3 Base (Atlas) | P0 scale | Rebuildable atrium, six enclosed branches, high entrance pipe, reservoir and bypass. Validate both routes |
| P4 Interaction | P0 IDs | Scan, optional dialogue and mission triggers. Repeat interaction without duplicating rewards |
| P5 Squad | P1 poses | Follow, regroup and tactical orders. Recover a stuck ally and restrict orders by trust |
| P6 Opening | P2–P5 | Dad's training and ceremony. Reach the fifth pod with four veterans accounted for |
| P7 Escape | P6 | Switch control once, block return, flood in stages, release door and regroup. Retry each checkpoint |
| P8 Enemies | P2 | Reusable group behaviours and attack cues. Test a coordinated attack and recovery |
| P9 Progression | P2, P4 | One gadget, swat lure, attributes and save. No build can lose a required move |
| P10 Assault | P5, P7–P9 | Planning beat, household ambush and eclipse. Reach the club on two tactics |
| P11 Finale | P8–P10 | Stop dispatch, fight Mantis and rescue the harvest. Win, lose and restart |
| P12 Integration | P11 | Full route, timing, balance, accessibility and blocker fixes |
| P13 Release | P12 | Support Fable's candidate build, credits and capture. Greg controls public launch |

## Fable's parallel lane

| Window | Independent work | Handoff |
| --- | --- | --- |
| P0–P1 | F0 Unity skeleton, F1 articulated kid proxy, F2 camera on preview root | Version and input pins first, then clean launch and tube footage |
| P2–P5 | F3 hit cues, F4 reusable room kit, F5 squad silhouettes | Test one strike and one dressed room after regeneration |
| P6–P9 | F6 enemy rigs, F7 household props and flood presentation | Verify handoff, contrast, camera and retry in editor |
| P10–P13 | F8 villains, F9 audio, lighting and performance, F10 packaged builds and capture | Report candidate commit, hardware, playback duration and blockers |

While Unity is pending, Atlas can validate P3 data and Astra can validate P4 state transitions using fixtures. While gameplay is pending, Fable can test camera and rigs on a preview path. Keep previews out of the shipping scene. Delegate independent checks or data work on distinct paths. A single owner assembles each shared scene.
