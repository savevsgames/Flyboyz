# P3 survey fixtures · ATLAS

Run `python Tests/World/check_headquarters.py` from the root with Python 3.10 or later. This is a cloud planning fixture for [the complete base](Headquarters.md). It produces no assets and makes no scene, gameplay, camera or build changes. The shortened training approach in #36 has a different origin and intentionally skips these connections. Greg’s scale flight precedes dimensional acceptance.

## How to read the fixture

Tests/World/headquarters.py maps the seven registered room IDs to clear bounds in XYZ, with ground at Y 0. The five registered pod anchors denote pilot roots. Lowercase route keys are private to the survey. Each Passage has endpoints, ordered bends, width, height and permitted phases. Its terminal points and normals derive from those bends. Each leg expands into a clear box. The room and passage keys supply both geometry and route checks. Right-angle legs reserve space for a later rounded path, including diagonal steering at near-vertical climbs. No literal vertical input is assumed.

The checks reject overlapping room interiors and unintended intersections between corridors. The dry sleeve crosses the tank above liquid. Local staging volumes intentionally meet at hold, fork and root. The two intake and escape paths pass different parts of the hangar. The barracks has separate doors to the hub, torn screen and wrecked hangar. The 4 U gap between Training and I8 stays empty. Keep the tank, damage, water and all rooms except Training out of the first build.

| Phase | Spatial change | Play intent |
|---|---|---|
| intact | Scanner and hangar gallery open | Visit six branches from the atrium and reach pod 05 |
| rescue | Gallery and lab frontage fail, east service staging opens | Four dry hold positions. Kid crosses the split beside the leaf |
| released | Main leaf latches open | Regroup beyond the fork, rise through Engineering and I8 |
| ring | Screen, bunks, fan and two grates passable | Repeat Dad’s turn and reach daylight |
| ruin | Lab upper access reopened | Fly back to the ledge above the flooded pods |

No state transition is executed here. P4/P7 own the handoff, direction and eligibility. The 0.6 deep slot is physically reversible and fits both envelopes. Its narrow straight alignment is conservative over the whole approach. During escape only the controlled kid may enter from the hold before release. Operate the fork on the far side. Save the latch with objective, squad and flood state. Restore on the staging side before release or beyond the open door after it. No identity inference from width.

## Evidence and limits

Using (radius, below root, above root) in U gives Kid (0.39, 0.504, 0.676) and provisional Adult (0.54, 0.700, 0.940) from #35. The older 1.60 tall proxy is also tested. A 0.9 bore passes Kid and rejects Adult. A 0.6 bore fails both without changing graph connectivity. Flood hazard boxes are derived separately from clear structure. The post-drain stages are planning heights, not fluid simulation.

This proves reserved clearance along corridor axes, room endpoint containment, waterline separation and the listed connections. Rooms are empty convex volumes in this study. Future meshes, wall thickness, trim, the watch swing, occupancy by several actors, hazard timing, rounded bends, stopping distance and camera behaviour require separate geometry and Unity checks. The slot and main opening share a station and are alternative permissions, not a game-ready door mesh.

## Hangar and atrium wall proof

Run `python Tests/World/check_shells.py` as well. The same link IDs cut openings in half-unit box walls. Wall sections close when a connection is unavailable. Sweep each body through the active mouths and verify closed mouths stop the same route across all five phases. Recheck a 50, 52 and 54 U atrium width without moving the hub doors. The first solid pass exposed a balcony blocking the dive and a collision with the front of the star pad. Moving the launch edge behind Dad and adding a rising approach before the pad clears both. The watch remains solid and the negative control hits it.

This additional fixture includes the arrival pad, bay divider, launch balcony, watch and star. Only the two surveyed shells have solid walls here. These are Python bounds for testing and never written into Unity.
