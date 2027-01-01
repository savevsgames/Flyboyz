# Unity setup, tests and builds

[Architecture](Architecture.md) · [Acceptance](Acceptance.md)

**Verified on Windows on January 1, 2027, in the working project and in a fresh clone of `901d692`:** EditMode 3 of 3, PlayMode 2 of 2, and the Windows build (about 106 MB). The build from the working project also started and ran for 10 seconds with `-batchmode -nographics` and logged no errors. Nobody has looked at the picture or played with the controls yet.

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

Unity also writes `Unity/ProjectSettings/PackageManager.policy`. The fresh clone passed without it. Leave it out of commits.

## Adding files without the editor

Every file and folder under `Unity/Assets` needs a committed `.meta` file. After adding files outside Unity, run:

```
python Unity/BuildTools/check_meta.py --fix
```

Without `--fix` it only reports missing, orphaned and duplicate entries. It never changes an existing `.meta` file. Move or delete a `.meta` file together with its asset.
