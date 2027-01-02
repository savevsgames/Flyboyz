# Jackpot equipment

OpeningDirector binds PilotWeaponry on the pilot to the same CampaignProgress and Save callback as talents. During play the existing Equipment1 through Equipment6 actions choose learned gear. While the menu is open the number keys remain available to talents. Each strike keeps its weapon from start to last contact, including a charge.

| Key | Gear | Light attack | Heavy cost |
| --- | --- | --- | --- |
| 1 | Unarmed | Existing Fly-Kwan-Do moves and assisted approaches | ⅓ |
| 2 | Toothpick splinter staff | Hits within 3.8 U of the pilot, including behind | 25% |
| 3 | Dental floss with a pebble | Reaches 16 U, hits within 3.75 U of contact with .18 s recovery and throws 3 U | 30% |
| 4 | Fly paper reel | Snares a foe and lets the other end hook to a wall or a second foe | No charge |
| 5 | Needle | Slash at .18 s, second strike thrust at .20 s, cleave at .20 s | 22% |
| 6 | Nunchucks | 3.2 U reach in a 90° forward cone. Whip at .16 s, second strike flurry at .16, .30 and .44 s, smash at .20 s | 24% |

For a lesson, call `pilot.GetComponent<PilotWeaponry>().Teach(Weapon.Staff)` at Jackpot's safehouse beat, then use Weapon.Pebble before the swarm and Weapon.Reel before the resource site. These are later story beats. The opening grants none automatically. Replaying a lesson is harmless. Lessons persist as five event IDs in the current save format. Selection begins unarmed per load.

## Group fights

A pebble tap and a nunchuck whip each deal two damage on an ordinary punch, enough to finish a four-health moth in two clean hits before its second-hit guard. A missed, blocked or parried blow still costs time. The extra point also applies to charged blows. The pebble keeps its 1.5 s charge and 8 U heavy throw. A light follow-up can land after .50 s, inside a .70 s warning. The nunchucks keep their 1.2 s charge and three flurry contacts. Aim through a group to catch its neighbours. The staff still covers the whole ring.

For the Unity retest, run F4 five times with pebble taps and dodges. Record completion time, hits taken and any timeout at 45 s. The target is 13–15 s and 5–7 hits. Repeat F4 and F3 with nunchucks without dodging for comparison with the earlier runs. In F3 a full ring of twelve fruit flies at 3.84 U puts a facing trio in reach. Check that rear flies stay safe and that cover still stops secondary hits. The Core checks exercise the geometry and damage thresholds. They do not predict real fight times.

## Fly paper reel

Select 4. Click an enemy within 18 U. The sticky tip interrupts movement and the current attack without dealing damage. The yellow strip follows the target. A light opponent drops and comes closer, an equal opponent reels in, and a heavy one resumes flying after a brief interruption, sways off balance and tows the kid. Fruit flies always use light. Set PracticeEnemy.ReelWeight for other actors. FlyPaperReel.Profiles holds the three proposed tuning rows.

While attached, click another visible foe (Tab can switch the lock) or point toward a nearby World surface and click. The trailing end hooks there for two enemy seconds, the original victim pulls toward it and the spool reloads immediately. A fixed surface can never tow the player. A blocked shot leaves the rope in hand. Unhooked lines expire after 3.5 enemy seconds. Losing the victim, crossing cover or retrying releases the line. Walls stop enemy movement and normal pilot sweeps protect against towing through cover. A line may release without pulling if a blocking wall intervenes.

WeaponRow in Core/Weapons.cs holds the clip names and tuning. A clip lands its blow at the row's Contact, so change the two together. WeaponAnimator in Presentation draws the weapons and the fly paper in place of the plain shapes. Staff, pebble and nunchucks require a primary contact. Each extra victim checks world cover and defends separately. Aimed bonus applies only to the primary victim. Light attacks remain free.

Run Tests/Targeting and Tests/MissionSession. In Unity run JackpotUnlocksStaffAndSweepHitsBothSides. In a test scene grant all three lessons, reload and try 1 through 4. Verify a wall protects a secondary victim, a quick swap preserves the original attack, each of the three weights reacts, a wall tie leaves the kid stationary, and the next line can fire while the first is still tied. Check the grip and timing in motion. Unity verification is pending.

## Asset record P2-GEAR-01

January 2, 2027 · ASTRA with ChatGPT/Codex. Original runtime prototype for project use. Unity 6000.7.1f1, generator v1 in Unity/Assets/Flyboyz/Runtime/PilotWeaponry.cs. Fixed scale primitives with disabled colliders and default render pipeline material at Socket_Hand_R. Staff is one cylinder. Floss and pebble use a cylinder and sphere. Launcher uses a cube and cylinder. No seed, external art or serialized models. WeaponRow reuses project clips StrikeSpinKick, ThrowAhead, GrabReach, HeavyKick and HeavyPunch. The PlayMode test reuses the existing Creature sphere. Disclose AI assistance. Presentation fit and release review pending.

Practice grants 5 and 6 for testing. Story lessons stay locked until explicitly taught in order. The reach and costs are provisional. The animation marks follow Art/Characters/README.md at a7060f4. ReelFire makes contact at .22 s even if held. ReelPull, ReelTow and ReelPayOut follow the attached line. ReelHook plays on a successful hook. Snared shows on the victim. A heavy flyer keeps flying, so it is not wrapped.
