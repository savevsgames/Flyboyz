# Unity setup, tests and builds

[Architecture](Architecture.md) · [Acceptance](Acceptance.md)

**Walking and look-direction flight, checked on Windows on January 1, 2027, in the working project at `1449de9`:** EditMode 88 of 88. PlayMode 124 of 124. The Windows build is about 111 MB. Pictures of standing, walking, take-off, the near-ground stance and flight up and down were looked at. Greg flew the earlier build; notes are in [playtests](Playtests.md).

The project setup was also checked in a fresh clone of `901d692`.

| Item | Setting |
| --- | --- |
| Editor | Unity 6000.7.1f1 (6.7 LTS), pinned in `Unity/ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.7.0. `FlyboyzUrp.asset` and `FlyboyzRenderer.asset` in `Unity/Assets/Flyboyz/Presentation/Rendering/`, assigned in Graphics and every quality level. HDR, 4x MSAA, soft shadows from the sun and one lamp in the training room, corner shading (SSAO), 60 unit shadow distance, 2 cascades. `SceneLook` on the camera adds glow, contrast and the light that reaches everywhere |
| Input | Input System 6.7.0 only, legacy input off |
| Core code | C# 9, .NET Standard 2.1, no engine references |
| Scripting backend | Mono. The reference PC has no Windows IL2CPP module for this editor |
| Tests | Test Framework 1.9.0 |
| Project settings | Linear colour, text serialization, visible `.meta` files, 0.02 second fixed step, no Unity cloud link |
| Layers | 6 `World`, 7 `Player`, 8 `Actor`, 9 `Hazard`, 10 `Trigger` |
| Build scene | `Unity/Assets/Flyboyz/Scenes/Bootstrap.unity` only. `PlayerRoot` spawns at (0, 2, 0) |

`Unity/Packages/packages-lock.json` lists every dependency version. Two of them, `com.unity.searcher` 4.9.5 and `com.unity.nuget.mono-cecil` 1.11.6, come from Unity's package registry, so a PC that has never cached them needs internet access for the first import.

## Flying in Bootstrap

`Bootstrap.unity` is the playable scene, and the Windows build starts in it.

| Control | Action |
| --- | --- |
| Mouse | Look |
| W, S | Fly where the camera points, up and down included, or straight back from it. Release to brake and hover |
| A, D | Fly sideways, always level |
| Left Shift, held | Boost while stamina lasts |
| C | Near-ground stance on or off: he glides with his boots at the floor, facing the view. From the air he sinks to a floor up to 40 units below, and slides off a ledge that catches him. An arrow over a line at the bottom of the screen shows that it is on. It turns cyan and rests on the line once the floor holds him, which happens from half a unit up. Taking off or boosting ends it |
| Left Ctrl, held under a lock | Slow time while stamina lasts. Move the mouse up or down to aim high, middle or low. A yellow diamond is open, a white box is guarded and needs a heavy attack, a cross has no way through |
| W A S D on the floor | Walk. Release to stand |
| On the floor, look up more than 25° and W, or press Shift | Take off |
| Look down more than 30° and W near the floor | Land and walk. Shallower skims over the floor at full speed |
| Mouse wheel | Zoom, from twice the normal distance in to first person |
| Right click | Lock the creature at the reticle. Under a lock, hold to block and tap to parry (not built yet) |
| Left click | Strike the locked creature, or the one at the reticle. Click again to chain. Hold for a heavy attack, which breaks a guard. With a lock, hold a direction to redirect |
| Tab | Switch without attacking. Hold a direction to choose a side |
| M | Game menu: style, the gear he has learned to use and the keys, with time at a crawl. M or Escape closes it |
| Tab in the M menu | Switch between gear and settings. Up and Down pick a setting. Left and Right change camera speed (0.25× to 3×), invert vertical look, adjust effects volume (0–100%) or toggle pilot health. Closing the menu saves these device settings independently of the campaign. Mouse aiming in Fly Time still follows the physical direction of the flick. |
| Escape | Release the lock. Without a lock, pause and free the cursor. Left click then resumes without striking |
| R | Return to the start. Temporary test key, read only in `FlightInputDriver` |

To picture the M menu, run a build with `-menuPicture <file.png> -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. It opens the menu, saves the window there and closes. It does not work in batch mode.

`PlayerRoot` starts with three gameplay components. FlightInputDriver adds TargetLock to PlayerRoot and Targetable to the three course markers at runtime. See [the targeting trial](Targeting.md) for current limitations. `FlightController` moves him, with the Precise profile and its preview keyboard off. `FlightInputDriver` passes the `Gameplay` action map to the controller and camera. `FlightAnimator` turns and tilts `Visual` along the flight path, keeps him upright above about 70 degrees, where `Climb` and `Dive` take over, and plays the clip that `FlightClipSelector` picks from the speed, `IsGrounded`, `IsLowHover` and `GroundDistance`. Thresholds are constants in `FlightClipSelector.cs`.

`LookFlight` turns the view's pitch into level and climb input. Within 6° of the horizon he flies exactly level, and from 15° he follows the true angle. Its angles and heights are constants in one place. The `Climb` action has no key, so Space is bound to Evade and left Ctrl to SlowTime. In `Bootstrap` the camera's climb assist is off (`ClimbAssistPitch` 0, `ClimbAssistMinSpeed` 1000), because W would follow a tilt the player did not choose.

`FlightAnimator.PlayMove(clip, facing)` plays one strike or other move over the movement clips and turns him toward its target. It never moves `PlayerRoot`.

`StaminaMeter` on the Main Camera draws a curved bar to the right of the kid, where the speed effect stays clear. It appears when he spends stamina, fades once the bar is full, and turns thin and red while `CanBoost` is false. It reads `FlightController.Stamina` and draws with the target marker's shader.

On the floor `Walk` plays at his real speed divided by 1.056, so the boots hold their place. Climbing out of a walk starts `WalkTakeOff` near its push off, because the movement leaves the floor at once. Touching down at a run plays `WalkLanding`. The stance clips play only within 0.2 of the floor, and higher up he uses the normal flight clips.

`SpeedEffectDriver` on the Main Camera blurs the scene along the flight path and draws comic speed lines above about 26 units per second, so cruising is clear and boosting shows it. It follows real speed, not the key. The kid, the locked target, the next target and anything added to `Focus` stay sharp. `Strength` is the player comfort setting, from 0 (off) to 1. While the blur is strong this camera also draws at lower detail, which saves time only on models that have an LOD Group or Mesh LOD.

`Training.unity` is the outhouse, pipe and training room with three sparring partners. **Flyboyz → Make training scene** (`TrainingScene.Generate`) makes it from `Bootstrap`, `GeneratedBlockout.prefab` and the partner prefab, so change those and run it again instead of editing the scene. `TrainingRoom` places the partners, and moves the place R returns to once he reaches the room. `WindowsBuild.BuildTraining` builds it alone to `Unity/Builds/Training/`. It is not in the normal build yet. A fresh clone opens on it, and so does Play pressed in an untouched Untitled scene (`OpenPlayableScene`). Every other scene is left alone.

The practice course is under the scene root `Course`, on layer `World`: a 4-unit tube straight ahead of the start, then a tall hall with platforms, an 8-unit landing ring and three markers to fly through.

`BootstrapFlightTests` flies the scene with a virtual keyboard and mouse. With a graphics device it also saves pictures to `Unity/Artifacts/BootstrapFlight/`.

## Commands

Close the Flyboyz project in the editor first, because Unity locks an open project. Run from the repository root:

```
powershell -File Unity/BuildTools/unity.ps1 EditMode
powershell -File Unity/BuildTools/unity.ps1 PlayMode
powershell -File Unity/BuildTools/unity.ps1 Build
```

The script uses the pinned editor from Unity Hub's default folder. Set `UNITY_EDITOR` to the full path of `Unity.exe` if it is elsewhere. Logs and test results go to `Unity/Artifacts/`. The build goes to `Unity/Builds/Windows/`. Git ignores both.

On the reference PC the editor is not in the default folder, so these were run with:

```
$env:UNITY_EDITOR = 'D:\UnityDev\6000.7.1f1\Editor\Unity.exe'
```

Unity also writes `Unity/ProjectSettings/PackageManager.policy`. The fresh clone passed without it, and Git ignores it.

## Adding files without the editor

Every file and folder under `Unity/Assets` needs a committed `.meta` file. After adding files outside Unity, run:

```
python Unity/BuildTools/check_meta.py --fix
```

Without `--fix` it only reports missing, orphaned and duplicate entries. It never changes an existing `.meta` file. Move or delete a `.meta` file together with its asset.
