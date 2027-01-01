# Unity setup, tests and builds

[Architecture](Architecture.md) · [Acceptance](Acceptance.md)

**Everything here is provisional until the project has been opened, tested and built on Windows.**

| Item | Provisional target |
| --- | --- |
| Editor | Unity 6.3 LTS (6000.3.x). The exact version will be pinned in `Unity/ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP |
| Input | Input System package only |
| Core code | C# 9, .NET Standard 2.1, no engine references |
| Scripting backend | Mono for daily builds. IL2CPP to be evaluated for release |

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
