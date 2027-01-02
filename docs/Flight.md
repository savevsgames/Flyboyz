# P1 flight trial

FlightController owns movement. The Unity foundation supplies the parent folders, assemblies, packages and input setup.

## Cloud test

Run `dotnet run --project Tests/Flight -c Release` with .NET SDK 10. First restore may download the .NET Standard reference pack. The executable compiles the actual Flight*.cs files in Core against .NET Standard 2.1 and C# 9. It exits nonzero on failure. The replay check groups identical tick inputs by render rate. It does not measure device latency or Unity rendering.

| Profile | Cruise | Boost | Start | Turn | Brake | Full boost stopping distance |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Precise | 20 | 40 | 200 | 400 | 320 | 2.50 |
| Swift | 24 | 52 | 240 | 480 | 208 | 6.50 |

In Play select PlayerRoot → FlightController and expand the active profile (Precise by default). Change Cruise, Boost, Start, Turn or Brake while flying. The next physics step uses the values. Cruise and boost are capped at 80 and boost cannot fall below cruise. Rates range from 1 to 800. Play changes are temporary.

Both presets reach cruise from rest and reverse cruise in 0.10 s. Precise reaches boost in 0.20 s. Turns over about 11.5 degrees use the turn rate through zero. Releasing input always uses brake. The default stopping distances fit the ring. Custom speeds and braking can overshoot it. Reaction time before releasing the controls matters more at these speeds.

One length equals one adult body. Rates use seconds. Test Precise first for ducts and Swift for the atrium. Stopping distances start on the first idle physics tick and exclude reaction time. Release movement to hover. Releasing boost while holding direction returns to cruise.

## Unity handoff

1. Use a disposable scene with the Input System active, 0.02 s fixed step, and no preview driver. Give a unit-scale PlayerRoot a direct child PresentationRoot at local zero. Add Visual and CameraTarget under that child. Use a primitive without an extra collider as Visual.
2. Add FlightController to PlayerRoot in the editor. Check its CharacterController has centre Y +0.086, height 1.10, radius 0.35, step offset 0, slope limit 90, skin 0.04 and minimum move 0. Assign Presentation Root and the camera transform to View. No Rigidbody, gravity script or animation root motion.
3. Follow CameraTarget in LateUpdate. Fable's FlightCameraRig can follow the same pivot. Keep look input in the presentation driver. Connect PoseReset to camera snap on respawn. The motor translates only. Facing and banking belong on Visual.
4. Preview keys are WASD, Space up, left Ctrl down and left Shift boost. For action-map input, turn off Use Preview Keyboard and call SetIntent(move, climb, boost) every Update, including zero when input is released. Heading comes from the view's horizontal forward.
5. Test a 4-unit tube, an 8-unit landing ring and a solid wall. Check braking from boost, vertical reversal, diagonal wall slide, a ceiling hit and immediate release away from contact. RequestSpawn at a verified clear position and confirm no interpolation streak. Compare both profiles using the same course. Record the tested commit, editor, observations and any overshoot.

## Provenance P1-FLIGHT-01

January 1, 2027. Astra with ChatGPT/Codex, original project implementation for Flyboyz. Scope is Core/FlightMotor.cs, Runtime/FlightController.cs and corresponding metadata under Unity/Assets/Flyboyz, Tests/Flight and Tests/.gitignore. No imported art, sound or third-party source. Metadata generated using Fable's check_meta.py at 2503b2b. Build-only tools are Microsoft .NET SDK 10.0.405 and NETStandard.Library.Ref 2.1.0, neither redistributed. Unity and Input System follow the foundation package manifest. Record AI coding assistance for the jam. Unity acceptance pending.

## Ceiling clearance

With 0.04 skin the effective top is 0.676 above the root and the bottom remains 0.504 below. In Blender 4.3.2 the sampled Hover helmet reached 0.623 and the solid body 0.658. Decorative wings and scarf are outside this clearance check. P1-FLIGHT-01 covers the new geometry checks. The cloud harness constrains the motor against ideal box and circular bores and a plane. In Unity rerun SolidBodyFitsBelowCeiling, all 16 TubeDoesNotSnag cases and all four CeilingStopsClimbAndReleasesAtOnce cases to verify the imported poses, PhysX and camera together.

## Wall contact regression

The motor now removes blocked horizontal momentum using requested minus resolved travel. A triangle normal cannot add climb speed. For a level side contact only, a vertical correction uses a second collision-checked sweep if Unity displaced the capsule. Do not assign the transform to correct a slide.

P1-FLIGHT-01 also covers the original Flyboyz PlayMode suite from Fable at 25e6311 and Astra's seam regression checks. Run Flyboyz.Tests.PlayMode.Flight including all 280 wall cases. At Swift boost 15 degrees, require the same final height error below 0.01 as every other angle. The cloud checks simulate contact response only. Unity must verify actual sweep behaviour.

## Walking and low hover

P1-FLIGHT-01 includes FlightGround.cs and the movement tests. Original project code, no external assets. Speeds and sole offset come from [#12 at df684cd](https://github.com/savevsgames/Flyboyz/blob/df684cd/Art/Characters/export/Kid.json). The motor does not load the art manifest at runtime.

- Place the root 0.504 above a level World floor to start walking. Radius stays 0.35. Height is now 1.10 to clear the helmet. On enable the controller raises older capsules to at least 1.10 and adjusts centre Y so the outer skin meets the soles. Support uses radius plus skin on grades. A grounded stride follows the slope at planar walk speed. Minor contact losses up to 5% preserve momentum. Larger losses use resolved travel, including stopping against a wall. The character must remain upright at unit scale.
- Read FlightController.IsGrounded, IsLowHover, GroundDistance and Velocity after the physics tick. GroundDistance is the vertical gap from the standing soles to the first World hit, capped at 3 including a miss. Triggers are ignored. Support uses a centre ray, a 45 degree slope limit and a rounded capsule correction. Enter within 0.025 at planar speed up to 1.728 and downward speed up to 2. Leave beyond 0.085 or on takeoff, lost support or combat glide.
- Walk at 1.056. Scale Walk playback by planar speed divided by 1.056. Moving climb lifts immediately and reaches 1.728 planar speed after 0.25 s at full input. Boost skips the ramp. Blend out of WalkTakeOff on physical release. Waiting for its 0.44 s marker would delay control. WalkLanding touches at 0.16 s and slows from 1.728 to 1.056 over 0.29 s.
- Tap Space or Boost to lift into low hover. Release vertical input to brake and hold altitude. Descend with left Ctrl to settle. A fast skim remains flight. Low hover describes airborne motion within 0.5 of support, including takeoff and landing. The wings can stay active even at zero sole gap.
- Hold left Alt in keyboard preview or call SetLowHover(true) for combat gliding near the floor. Release with SetLowHover(false). This caps target speed at 1.728 and settles to contact. A ledge ends support immediately. Climb and Boost take priority. Preview keys are for testing only.

Run WalkLiftHoverAndLand on both profiles and LedgeSkimAndRespawn in the Flight PlayMode suite, then repeat the original tube, wall, ceiling, braking and reset cases. Check visible boots and camera during a short tap, a running departure, fast skimming and a controlled descent. Run LandsAndWalksOnGrade on both profiles. Land from above, then cover 3.00–3.22 planar units in 3 seconds on 5°, 10°, 20°, 30° and −30° ramps without stalling. Check edge overhangs by hand. Moving platforms, stair climbing, animation playback and scene wiring are outside this motor change.

## Fast flight stamina

P1-FLIGHT-01 covers the original FlightStamina code and tests. No imported assets. The fixed tick grants fast flight while Shift is held and CanBoost is true. Only commanded movement with resolved travel spends stamina. Ordinary flight, walking, idle hovering, a fully blocked push and combat are free. At empty the usual brake returns the actor to cruise. Read FlightController.Stamina (0–1) and IsBoosting for the meter and effects. Tune Duration, Delay, Refill and Restart on FlightController (defaults 6 s, 0.75 s, 3 s and 0.25). Respawn restores a full bar. Check HeldBoostExhaustsAtCruiseAndRefillsOnRespawn in Unity.


### Tall capsule and wall seams

In free flight, sweep the upright capsule against World before moving. The query radius includes the skin minus 0.002 U so the cast can start close to a wall. Reserve 0.010 U outside the skin and clip only the inward displacement. Look ahead up to three tick lengths plus 0.02 U to detect shallow approaches. The second cast handles another wall. CharacterController.Move still checks the entire final path. Slopes, floor, ceiling and nonvertical bore facets use the existing controller response.

Run WallSlideKeepsSpeedAndStaysOutside in both profiles, cruise and boost, at 14 wall angles with level travel and ±10° / ±20° along the face. Keep at least 95% tangent speed and less than 0.01 U drift from the intended line. Failure reports include position and both sweep normals. Run SlideRetryStopsAtRealCorner and the round and box tube tests as well. The cloud harness simulates analytic planes. Only Unity can verify the actual triangle seam.

## Collision at handoff

Choose Actor Build per controller. Existing scenes default to Kid. Adult uses Dad’s provisional standing sole measurement from Fable’s Blender check on PR #35. Verify in Unity. FlightCapsule accepts a separate adultSole for each veteran when the individual floor exports arrive. Ignore wings and scarf. The 0.04 skin is already included below.

| Build | Width | Height | Sole below root | Top above root | Centre Y |
|---|---:|---:|---:|---:|---:|
| Kid | 0.78 | 1.18 | 0.504 | 0.676 | +0.086 |
| Adult | 1.08 | 1.64 | 0.762 | 0.878 | +0.058 |

Use `RequestSpawn(clearRootPosition, FlightBuild.Adult)` for Dad and `FlightBuild.Kid` for his son. The fixed tick applies size and position together before sampling support and notifying PoseReset. A position-only reset retains the current build. Position the root one sole offset above a flat floor. Test HandoffChangesFloorAndCeilingTogether in PlayMode. A 1.65 × 2.1 opening admits both builds geometrically. Mission state and actor ID control the bypass.
