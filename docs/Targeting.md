# P2 targeting trial

The three practice spheres in the hall after the tube opt into targeting. Production enemies opt in with an enabled `Targetable` on the creature, a world-space radius, and an optional aim transform. Bare markers report contact. Add PracticeEnemy for health and reactions.

1. Approach a sphere within 24 units. The reticle chooses the aim point closest to the view centre within 25 degrees. If there is none, it chooses the nearest creature within 5 units and 45 degrees. Right click locks that creature without attacking. Under a lock, right click belongs to blocking and parrying, and turns a camera the player moved away back to the target. Escape releases the lock, and pauses only when there is none. Both the player and camera need clear sight through the World layer. A click to recapture the cursor does nothing else.
2. Left click requests a strike on the locked creature. Without a lock it strikes the reticle's choice, leaves the camera free, and chooses again on each click. Click again within 0.8 s to continue a punch, punch, kick sequence. With a lock, hold a direction while clicking to redirect toward a different target within 45 degrees of that direction on screen. If none qualifies, keep attacking the same one. A and D alone never switch.
3. Tab cycles by player distance and wraps. Equal distances use registration order. Direction plus Tab uses the directional rule. Tab never attacks. A retained lock ends beyond 30 units, on losing sight, disabling the target, Escape or respawn.
4. The prototype emits a strike request at lock range. It signals contact only within 1.25 units plus the target radius. Only configured partners take damage. There is no pull through walls.

## Presentation handoff

Read `FlightInputDriver.Targeting` after OnEnable. `TargetLock.Current` is the lock, `Candidate` previews the next left click, and `Lockable` what right click would lock. All are nullable Targetable references. `TargetChanged` carries the new target or null. It fires again when right click is pressed under a lock while the view is free. Use `Aim` and `Radius` with the camera and marker in #19. Hide the candidate pointer when it matches the current lock. Use the target line for locked steering. Fable owns this visual and steering hookup.

`StrikeRequested(target, kind, count)` fires once when a strike starts. Read TargetLock.StrikeClip in that callback and play at normal speed. Close punches and kicks use StrikePunch (0.18 s) and StrikeSide (0.20 s). Across a gap use StrikeDashPunch (0.34 s) and StrikeFlyingKick (0.36 s). Above +50 degrees use StrikeUppercut (0.38 s) or StrikeFlipKick (0.34 s). Below −50 degrees use StrikeHammer (0.42 s) or StrikeDiveStomp (0.40 s). Grounded or in near-floor stance takes priority and uses StrikeGroundJab (0.09 and 0.25 s) or StrikeGroundKick (0.24 s). Times follow exported contacts in scaled game seconds. A jab signals two hits from one start if both connect. A disabled current target releases the lock while preserving recovery and a queued redirect. Recheck reach and both sightlines at contact. Tab and a new lock cancel a queued click and leaves the current blow aimed at its original recipient. Clear cancels both. The first early click keeps its chosen target until 0.13 s after final contact, even on a miss. Additional clicks during that wait are ignored. Only actual starts advance the chain. `Targetable.Hit(kind)` signals close contact in this trial. LaunchKick, GrabThrow and Equipment1–4 are action bindings only. Equipment is unassigned.

`TargetPresenter` on the Bootstrap camera makes that connection. The camera turns to the target on each lock and each attack on the locked target. An attack without a lock leaves the camera alone. The reticle shows while the view is free, and opens when `Lockable` is set, and turns cyan when a strike would reach it from here. Marks on a creature too far to strike are fainter, with short corners on a lock. `TargetLock.CanReach` decides, and changes no rule. Turning the mouse more than about 12 degrees takes the view back, and the lock then lasts until its target leaves the frame, when `TargetPresenter` calls `TargetLock.Clear`. While the camera is free, a neutral click prefers the closest aim to the centre in the acquisition cone, falling back to the existing lock. While tracking it stays on the existing lock.

`StrikeAnimator` on PlayerRoot plays `StrikeClip` through `FlightAnimator.PlayMove`, facing the target. The second close punch of a chain uses `StrikePunchLeft`, which lands at the same time as `StrikePunch`. An EditMode test compares every strike's hit time with `Kid.json`.

## Reproduce

Run `dotnet run --project Tests/Targeting -c Release`, then `python Tools/check_names.py --require-exports`. In Unity run ClickChainsAndTabOnlySwitches and WorldCoverBlocksSelectionAndReleasesLock in BootstrapFlightTests with the existing flight tests. The tests supply temporary targets near the start and verify cursor capture, input, chain selection, hit range, occlusion and release without depending on visible markers.

## Three stationary partners

For each of the three world positions, add `PracticeEnemy` to a stationary unscaled actor root, subscribe the visual child, then call `Configure(player, worldPosition)`. This adds no geometry. Keep the root active. Configure and player PoseReset restore the position, facing, four HP and Targetable, then signal ResetPerformed. Rebinding removes prior subscriptions.

Hit(kind, direction) supplies a world unit vector from attacker to aim. Each contact costs one HP for a punch and two for a kick. Surviving blows signal Staggered and refresh 0.30 s stagger. The last blow disables Targetable and signals KnockedOut once. Animations own the child pose. Run ThreePartnersKnockOutAndReturnOnRespawn in PlayMode.

## Assisted approach

Only a configured practice partner needs assisted travel. Bare markers keep their old behaviour. At strike start commit to a straight approach to a stationary partner within 10.15 U (10 U plus 0.15 U of placement tolerance), stopping 0.55 U from its surface. Near punches and side kicks need no approach. Ground strikes stay level, require the aim to be within one target radius vertically and limit average travel speed to 24 U/s. A distant lock still allows a swing and manual flight, with no remote damage.

FlightController owns every fixed step. Hold boost and steering during the approach, ease through the exported travel window, and arrive a physics tick before contact to allow for rendering phase. An obstructed body sweep, lost sight, reset or disabled opponent cancels assistance. The ordinary contact test still decides the hit. Check ApproachUsesSweptBody with and without a shoulder obstruction in Unity.

## Active sparring trial

Add `SparringDefense` to PlayerRoot to enable the trial. Without it the partners remain passive. The driver reads Counter, Block and Evade from the same action map as LockTarget. Leave the scene unchanged until Unity verification.

- The first right press acquires a lock. Holding that press never guards. Release and press again. A blow in the first 0.25 s from the new press is parried even if the button has already come up. At exactly 0.25 s a held button blocks until release. Switching or losing the lock cancels protection. Only the locked attacker is covered. A new parry requires 0.50 s between starts unless the last parry succeeded. Early repeats can block but cannot extend the parry.
- Space cancels a strike and guard. Dodge 3.5 U over 0.20 s (more if already faster than 17.5 U/s) along camera-relative planar movement, backwards by default. The controller sweeps against World and restores the incoming velocity afterwards. Another dodge can start after 0.45 s.
- The nearest visible configured partner in contact range warns for 0.70 s. Only one attacks at once. The recipient of a player strike cannot start a warning until its last contact or cancellation. A warning already in progress continues. Other partners can still attack. Cover or lost range interrupts. A parry opens the attacker without dealing damage. Follow with left click. Only an unprotected hit increases HitsTaken. Respawn resets the bout.
- The partner is open for 0.60 s after resolution, then blocks for 0.35 s and parries for 0.25 s. A successful player parry extends only the opening to 0.95 s. The same block and parry follow, so the next warning can begin after 1.55 s instead of 1.20 s. A successful hit breaks this sequence into stagger. Contact during attack or block is blocked. Contact during parry is parried. Both consume the strike without damage or a forced chain reset.

Use PracticeEnemy.StateChanged and StrikeDefended for partner poses. TargetPresenter warns of each blow on screen: four crimson arrowheads close in on the attacker and reach it at contact. If the attacker is locked, they turn white and larger for the last 0.25 s, when a parry works. An attacker out of view gets two arrowheads at the screen edge that close up the same way. Test it with AttackWarningClosesInAndCallsTheParry. SparringDefense emits AttackCue(target, absolute scaled deadline), GuardChanged, Dodged(world direction) and Resolved(target, outcome). Countered means the player parried. Parried means the partner parried. Run OpeningDashLandsOnActivePartner, AnswerOneAttack, GuardDoesNotCoverAnotherPartner and DodgeStopsAtWorld in BootstrapFlightTests.

Stage 2 will key strike rows by style ID, screen zone and chain index. Each row supplies clip, strike kind and contact timing. Start with one style. Centre and ambiguous aim use middle. Preserve vertical and ground overrides.

### Active partner pressure

With Pressure Enabled on SparringDefense, two contacts less than or equal to 0.8 s apart let a surviving partner block for up to 0.65 s and start a warned attack even against another queued strike. The opening dash remains protected. One nearby idle partner within 9 U may approach at 6 U/s until reaching range, meeting an obstruction or being targeted. Only one warning can own an attack. Disable Pressure Enabled for comparison. Tuning lives in PartnerPressure. Respawn restores the training marks. Run TwoHitsGiveThePartnerATurn with the opening dash and passive partner tests.

## Aimed sparring integration trial

The driver owns bindings. Before reading defense and targeting each frame call `TargetLock.SetCombatInput(slowTimeHeld, strikeHeld, selectedZone)` from the existing action map. Pass false, false and None when suspended. Without this call every click remains light. Render the current locked PracticeEnemy.GuardedZones mask against TargetLock.AimZone. Only explicitly selected zones on the focused locked target at press are queued. Redirects and normal-speed presses are plain. Middle is a hook, low bypasses the standard high and middle block. Steep, distant and floor attacks retain their original light movement clips. Hit an exposed aimed zone for one extra point. A parry beats a heavy. A heavy into a blocked zone causes StrikeDefended with GuardBroken, no damage and a 0.90 enemy-second opening.

StrikeRequested also signals HeavyHold and the subsequent HeavyPunch or HeavyKick with unchanged chain count. Read StrikeClip on each event. A new left press starts light, a continuous 0.15 s hold replaces pending contacts and release takes effect after at least 0.35 s charging. The first ground jab at 0.09 s still lands, replacing only the second. A distinct click never charges an earlier queued input.

FlightController.Clock is the FlyTime instance. Read Active, Changed(bool), EnemyRate and FlightController.EnemyTime. Partner playback uses EnemyRate. SparringDefense.SecondsToContact uses player seconds for the white cue. Multiply by EnemyRate before dividing by the windup to draw normalized progress. AttackCue supplies the initial projected deadline only. Re-read ContactTime after a rate change. Player movement, contacts, guard and stamina stay at normal game rate. Enemy time advances at 25% when focused. Focus drains 25% per second in addition to any boost and locks out at exhaustion until released and refilled to restart threshold. Only the menu changes global time scale.

This branch needs Fable's held inputs, reticle, exported clips and animation speed hookup before enabling the trial. No new art or external material.

### Training ring

SparringDefense reads the inner faces of the generated arena.floor and arena.ceiling boxes once at startup. SetArena accepts a world-space Bounds for other axis-aligned rooms. The entry plane limits pursuit even through the open door. The squad waits on its marks until the pilot enters. Leaving stops pursuit. Respawn restores all marks and the opening turn. Disable Pressure Enabled to compare stationary sparring.

In Play, tune Closing Speed (16 U/s), Travel Speed (12 U/s), Orbit Speed (5 U/s around the ring) and Orbit Radius (7 U). One partner approaches at a time. After a resolved warning the next takes the lead. A blocked approach passes its turn after 2.5 s. An active strike pins its recipient through contact. The 0.70 s warning, two-hit guard and single attack window still apply. PracticeEnemy.Velocity reports actual world-space movement per combat second, zero while held. HitReactions already turns the visual toward the player.

The core checks replay idle bouts near the entrance, centre and corner at 30, 60 and 144 Hz. Run IdlePilotFacesThreeAttackersInTurn, CommittedDashCatchesCirclingPartner and PartnerCannotCrossThinWorldWall in Unity, then check the generated Training scene at its entry. Clearance is local with a tangent retry. Partners can yield to a teammate behind a persistent obstruction.
