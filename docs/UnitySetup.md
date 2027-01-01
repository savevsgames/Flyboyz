# Unity setup, tests and builds

[Architecture](Architecture.md) · [Acceptance](Acceptance.md)

**First playable build, checked on Windows on January 1, 2027, in the working project:** EditMode 27 of 27. PlayMode 18 of 18. A further 53 flight controller tests ran from `claude/project-thread-d884ca`: 52 passed, and the strict wall-slide test failed because sliding along a long wall can bob him up or down. They join dev with that fix. The Windows build is about 110 MB, and it ran for 12 seconds with `-batchmode -nographics` without logging an error. Rendered pictures of the start, cruise, boost and tube were looked at. Nobody has flown it by hand yet.

The project setup was also checked in a fresh clone of `901d692`.

| Item | Setting |
| --- | --- |
| Editor | Unity 6000.7.1f1 (6.7 LTS), pinned in `Unity/ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.7.0. `FlyboyzUrp.asset` and `FlyboyzRenderer.asset` in `Unity/Assets/Flyboyz/Presentation/Rendering/`, assigned in Graphics and every quality level. HDR, 2x MSAA, 60 unit shadow distance, 2 cascades |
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
| Mouse | Look. He flies where the camera points, level with the ground |
| W A S D | Fly, or walk when he is on the floor. Release to brake and hover, or stand |
| Space, left Ctrl | Up, down. Down to the floor lands him, up takes off |
| Left Shift | Boost |
| Left Alt, held | Near-ground stance: he glides with his boots at the floor, facing the view |
| Escape, left click | Free the cursor and ignore input, take it back |
| R | Return to the start. Temporary test key, read only in `FlightInputDriver` |

`PlayerRoot` carries three components. `FlightController` moves him, with the Precise profile and its preview keyboard off. `FlightInputDriver` passes the `Gameplay` action map to the controller and camera. `FlightAnimator` turns `Visual` toward the flight path and plays the clip that `FlightClipSelector` picks from the speed, `IsGrounded`, `IsLowHover` and `GroundDistance`. Thresholds are constants in `FlightClipSelector.cs`.

On the floor `Walk` plays at his real speed divided by 1.056, so the boots hold their place. Climbing out of a walk starts `WalkTakeOff` near its push off, because the movement leaves the floor at once. Touching down at a run plays `WalkLanding`. The stance clips play only within 0.2 of the floor, and higher up he uses the normal flight clips.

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
