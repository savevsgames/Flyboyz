# P1 flight trial

This branch adds movement only. Combine with the [Unity foundation](https://github.com/savevsgames/Flyboyz/pull/2) before opening Unity. The foundation owns parent folder metadata, assemblies, packages and input setup.

## Cloud test

Run `dotnet run --project Tests/Flight -c Release` with .NET SDK 10. First restore may download the .NET Standard reference pack. The executable compiles the actual Flight*.cs files in Core against .NET Standard 2.1 and C# 9. It exits nonzero on failure. The replay check groups identical tick inputs by render rate. It does not measure device latency or Unity rendering.

| Profile | Cruise | Boost | Acceleration | Brake | Full boost stopping distance |
| --- | ---: | ---: | ---: | ---: | ---: |
| Precise | 10 | 20 | 50 | 80 | 2.50 |
| Swift | 12 | 26 | 60 | 52 | 6.50 |

One length equals one adult body. Rates use seconds. Test Precise first for ducts and Swift for the atrium. Stopping distances start on the first idle physics tick and exclude reaction time. Release movement to hover. Releasing boost while holding direction returns to cruise.

## Unity handoff

1. Use a disposable scene with the Input System active, 0.02 s fixed step, and no preview driver. Give a unit-scale PlayerRoot a direct child PresentationRoot at local zero. Add Visual and CameraTarget under that child. Use a primitive without an extra collider as Visual.
2. Add FlightController to PlayerRoot in the editor. Check its CharacterController is centered, height 0.90, radius 0.35, step offset 0, slope limit 90, skin 0.04 and minimum move 0. Assign Presentation Root and the camera transform to View. No Rigidbody, gravity script or animation root motion.
3. Follow CameraTarget in LateUpdate. Fable's FlightCameraRig can follow the same pivot. Keep look input in the presentation driver. Connect PoseReset to camera snap on respawn. The motor translates only. Facing and banking belong on Visual.
4. Preview keys are WASD, Space up, left Ctrl down and left Shift boost. For action-map input, turn off Use Preview Keyboard and call SetIntent(move, climb, boost) every Update, including zero when input is released. Heading comes from the view's horizontal forward.
5. Test a 4-unit tube, an 8-unit landing ring and a solid wall. Check braking from boost, vertical reversal, diagonal wall slide, a ceiling hit and immediate release away from contact. RequestSpawn at a verified clear position and confirm no interpolation streak. Compare both profiles using the same course. Record the tested commit, editor, observations and any overshoot.

## Provenance P1-FLIGHT-01

January 1, 2027. Astra with ChatGPT/Codex, original project implementation for Flyboyz. Scope is Core/FlightMotor.cs, Runtime/FlightController.cs and corresponding metadata under Unity/Assets/Flyboyz, Tests/Flight and Tests/.gitignore. No imported art, sound or third-party source. Metadata generated using Fable's check_meta.py at 2503b2b. Build-only tools are Microsoft .NET SDK 10.0.405 and NETStandard.Library.Ref 2.1.0, neither redistributed. Unity and Input System follow the foundation package manifest. Record AI coding assistance for the jam. Unity acceptance pending.

## Wall contact regression

The motor now removes blocked horizontal momentum using requested minus resolved travel. A triangle normal cannot add climb speed. For a level side contact only, a vertical correction uses a second collision-checked sweep if Unity displaced the capsule. Do not assign the transform to correct a slide.

P1-FLIGHT-01 also covers the original Flyboyz PlayMode suite from Fable at 25e6311 and Astra's seam regression checks. Run Flyboyz.Tests.PlayMode.Flight including all 16 wall cases. At Swift boost 15 degrees, require the same final height error below 0.01 as every other angle. The cloud checks simulate contact response only. Unity must verify actual sweep behaviour.
