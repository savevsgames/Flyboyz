# Playtests

What the [roadmap](Roadmap.md#playtest-record) asks to record for each session. "Not recorded" means nobody noted it.

## January 1, 2027

| Field | Record |
| --- | --- |
| Build | Playable-2027-01-01, PR #15 at ff13f54 |
| Tester | Greg |
| Input | Mouse and keyboard |
| Hardware, start and finish, active minutes | Not recorded |
| Time lost, deaths, skips, first confusion | Not recorded |

**Feedback, paraphrased.** It feels pretty good for only WASD and mouse. Greg found no way to move up or down, and had not tried Space or left Ctrl. Forward should follow the look: level toward the horizon, up toward the sky. Buttons should stay free for moves and fighting. Greg wants a stamina meter on fast flight later.

**Resulting change.** W and S follow the look direction. Space and left Ctrl are free. Greg chose to keep fast flight on held left Shift. The stamina rules are still to be settled.

## January 1, 2027, strike build

| Field | Record |
| --- | --- |
| Build | Windows flight build with punches and kicks, from `33d29f0` |
| Tester | Greg |
| Input | Mouse and keyboard |
| Hardware, start and finish, active minutes | Not recorded |
| Time lost, deaths, skips, first confusion | Not recorded |

**Feedback, paraphrased.** The test went really well. Without a reticle it is hard to click on things. Stopping after a short flight is too abrupt: he makes a full mid-air stop even when he has hardly moved. Greg suggests a full stop only after about one or two seconds of flight, and a half stop or no stop animation below that.

**Resulting changes.** A reticle, right click to lock, left click to attack, and block, parry and dodge on Q, E and R. See the fighting controls in the [game design](GameDesign.md#flight-and-combat). A softer stop after short flights.

**Still to look at.** With his back to a wall and a target high above him, or under a low ceiling, the camera may lose one of them (#31).
