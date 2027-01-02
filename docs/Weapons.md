# Jackpot equipment

OpeningDirector binds PilotWeaponry on the pilot to the same CampaignProgress and Save callback as talents. During play the existing Equipment1 through Equipment4 actions choose learned gear. While the menu is open the number keys remain available to talents. Each strike keeps its weapon from start to last contact, including a charge.

| Key | Gear | Light attack | Heavy cost |
| --- | --- | --- | --- |
| 1 | Unarmed | Existing Fly-Kwan-Do moves and assisted approaches | 20% |
| 2 | Toothpick splinter staff | Hits within 3.8 U of the pilot, including behind | 25% |
| 3 | Dental floss with a pebble | Reaches 16 U, hits within 3 U of contact and throws 4 U | 30% |
| 4 | Floss grapple launcher | Pulls a lightweight enemy close, or pulls the pilot to a marked anchor | 18% |

For a lesson, call `pilot.GetComponent<PilotWeaponry>().Teach(Weapon.Staff)` at Jackpot's safehouse beat, then use Weapon.Pebble before the swarm and Weapon.Grapple before the resource site. These are later story beats. The opening grants none automatically. Replaying a lesson is harmless. Lessons persist as three event IDs in the current save format. Selection begins unarmed per load.

Use GrappleAnchor on a stationary marker slightly clear of World geometry. Aim near it and click while unlocked. The pilot moves with the existing character sweep, stopping 1.85 U short. A lock instead targets the enemy. For a small actor set PracticeEnemy.IsLightweight. The grapple's ordinary pull deals no damage to that actor. A heavy throws outward. Other actors take a regular strike.

WeaponRow in Core/Weapons.cs holds the temporary clip names and tuning. Staff and pebble require a primary contact. Each extra victim checks world cover and defends separately. Aimed bonus applies only to the primary victim. Light attacks remain free.

Run Tests/Targeting and Tests/MissionSession. In Unity run JackpotUnlocksStaffAndSweepHitsBothSides. In a test scene grant all three lessons, reload and try 1 through 4. Verify a wall protects a secondary victim, a quick swap preserves the original attack, a grapple closes distance to an anchor and a lock reels in a small enemy. Check the grip and timing in motion. Unity verification is pending.

## Asset record P2-GEAR-01

January 2, 2027 · ASTRA with ChatGPT/Codex. Original runtime prototype for project use. Unity 6000.7.1f1, generator v1 in Unity/Assets/Flyboyz/Runtime/PilotWeaponry.cs. Fixed scale primitives with disabled colliders and default render pipeline material at Socket_Hand_R. Staff is one cylinder. Floss and pebble use a cylinder and sphere. Launcher uses a cube and cylinder. No seed, external art or serialized models. WeaponRow reuses project clips StrikeSpinKick, ThrowAhead, GrabReach, HeavyKick and HeavyPunch. The PlayMode test reuses the existing Creature sphere. Disclose AI assistance. Presentation fit and release review pending.
