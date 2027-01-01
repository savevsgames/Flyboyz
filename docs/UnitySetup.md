# Unity setup, tests and builds

[Architecture](Architecture.md) · [Acceptance](Acceptance.md)

**The project imports in this editor on Windows. The bootstrap scene, tests and Windows build are not verified yet.**

| Item | Setting |
| --- | --- |
| Editor | Unity 6000.7.1f1 (6.7 LTS), pinned in `Unity/ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.7.0. Pipeline asset still to be created |
| Input | Input System 6.7.0 only, legacy input off |
| Core code | C# 9, .NET Standard 2.1, no engine references |
| Scripting backend | Mono. The reference PC has no Windows IL2CPP module for this editor |

## Commands

Close the Flyboyz project in the editor first, because Unity locks an open project. Run from the repository root:

```
powershell -File Unity/BuildTools/unity.ps1 EditMode
powershell -File Unity/BuildTools/unity.ps1 PlayMode
powershell -File Unity/BuildTools/unity.ps1 Build
```

The script uses the pinned editor from Unity Hub's default folder. Set `UNITY_EDITOR` to the full path of `Unity.exe` if it is elsewhere. Logs and test results go to `Unity/Artifacts/`. The build goes to `Unity/Builds/Windows/`. Git ignores both.

## Adding files without the editor

Every file and folder under `Unity/Assets` needs a committed `.meta` file. After adding files outside Unity, run:

```
python Unity/BuildTools/check_meta.py --fix
```

Without `--fix` it only reports missing, orphaned and duplicate entries. It never changes an existing `.meta` file. Move or delete a `.meta` file together with its asset.
