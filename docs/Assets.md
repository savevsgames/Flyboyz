# Asset provenance and credits

**Record every asset at first use**, including temporary shapes, concept references, generated outputs, code libraries, shaders, fonts, textures, rigs, models, motion, UI, samples, sound, voices and music. This repository is public. Documenting a source does not grant permission to redistribute it.

## Working method

1. Begin with original authored primitives and procedural generators. Record the generator, parameters or recipe, seed when applicable, inputs, author, tool version and output paths. One record may cover a reproducible family when a manifest or explicit path list accounts for each item. Record individual overrides separately.
2. Before importing anything, check its origin, rights to modify, public source redistribution, game distribution, trailer use and attribution. Track underlying inputs and dependencies as well as final exports. Keep evidence privately if it includes receipts, private prompts or personal information. Cite a non-sensitive evidence ID.
3. Add the record in the same PR. Keep status as reference only, pending, approved for stated uses or retired. If uncertain, leave the file out and use an original proxy. Ask Greg before paid use, unclear rights, required attribution or restrictions. Approval cannot substitute for missing rights.
4. At each milestone reconcile files, generator outputs and dependency manifests against records. At release reconcile the actual build and trailer, generate credits, disclose tools and substantial reuse, and resolve or replace gaps.

### Reusable entry template

- ID, status, date, contributor and owning package
- Asset name, purpose, source and output paths or itemized manifest
- Creator, source URL or project origin, version, modifications and input IDs
- Tools, model or generator revision, recipe, seed or job reference where applicable
- License or permission, evidence ID, allowed uses and restrictions
- Credit text, disclosure, reviewer and decision date

See [P1-FLIGHT-01](Flight.md#provenance-p1-flight-01) for the flight implementation, test harness and build-only dependencies.

## Starting register — January 1, 2027

| ID | Material and origin | Use and status |
| --- | --- | --- |
| REF-01 | Greg's earlier Flyboyz screenplay and Quarryton tabletop setting, described by Greg | Background for the new design. No manuscript, third-party rules text or artwork imported. Confirm jam treatment of existing material before submission. |
| REF-02 | Greg's outhouse cutaway sketch and design direction | Layout reference only. Private sketch excluded from Git. |
| REF-03 | Greg and Astra, OpenAI image generation, January 1 concept series listed below | Art direction only. No source images or textures in the build or repo. Check inputs and permissions again before any direct use. |
| CAM-01 | Fable (Claude Code) for Greg, F2, January 1. Original work: camera code under `Unity/Assets/Flyboyz/Presentation/FlightCamera/` and checks under `Tests/FlightCamera/` | Project code. The preview builds its course and creatures at runtime from Unity cube and sphere primitives, so there are no asset files. Fixed layout in `FlightCameraCourse.cs`. No third-party code or packages. Record AI assistance in jam disclosure. |
| CAM-02 | Fable (Claude Code) for Greg, F2, January 2, 2027. Original target marker: code and `TargetMarker.shader` under `Unity/Assets/Flyboyz/Presentation/Targeting/` | Project code. Brackets, pointer and arrow are built at runtime from plain triangles, with no textures, fonts or models. The shader includes URP's `Core.hlsl` by reference. AI-written, disclose. |
| DOC-01 | Astra with Greg's direction, ChatGPT/Codex, PR #1 Markdown files | Original project planning and writing. Record AI assistance in jam disclosure. |
| TOOL-01 | Fable (Claude Code) for Greg, F0, January 1. Original work: assembly definitions, smoke tests and Windows build script under `Unity/Assets/Flyboyz/`, plus `Unity/BuildTools/` | Project code and tooling. No third-party code or assets. `.meta` GUIDs are random, from `check_meta.py --fix`. Record AI assistance in jam disclosure. |
| PKG-01 | Unity Technologies packages for Unity 6000.7.1f1, pinned in `Unity/Packages/manifest.json` and `packages-lock.json`: URP 17.7.0, Input System 6.7.0, Test Framework 1.9.0 and their dependencies | Referenced by version only. No package source, samples or fonts are in the repo. License notices still need checking before release. |
| P2-TARGET-01 | Astra, ChatGPT/Codex, January 1. Original selection and chain logic in Core/TargetSelection.cs, Runtime/TargetLock.cs, Runtime/Targetable.cs, the driver adapter, Tests/Targeting and BootstrapTargetTests.cs. Extends INPUT-01 and reuses PLAY-01 marker spheres at runtime | No new art, audio, packages or external assets. Record AI coding assistance. |
| INPUT-01 | Claude for Greg, F0, January 1. Original `Unity/Assets/Flyboyz/Runtime/Input/FlyboyzControls.inputactions`, from the proposed first bindings in the game design, plus pause on Escape and LowHover on left Alt | Project data. Move, Look, Boost, LowHover, Strike, SwitchTarget and Pause are used in Bootstrap and covered by PlayMode tests with virtual devices. Record AI assistance in jam disclosure. |
| RENDER-01 | Default settings files generated by URP 17.7.0: `UniversalRenderPipelineGlobalSettings.asset` and `DefaultVolumeProfile.asset`. Pipeline and renderer assets configured by Claude for Greg, F0, January 1: `FlyboyzUrp.asset` and `FlyboyzRenderer.asset`. All in `Unity/Assets/Flyboyz/Presentation/Rendering/` | Engine configuration. No textures or models. References URP package resources by GUID. |
| SCENE-01 | Claude for Greg, F0, January 1. Original `Unity/Assets/Flyboyz/Scenes/Bootstrap.unity`, built by one-off editor scripts. The capsule placeholder was replaced by the kid prefab (CHR-02, CHR-03) and the cube floor by the practice course (PLAY-01) | Temporary greybox. Uses Unity built-in meshes and the URP default material by reference. No imported assets. Record AI assistance in jam disclosure. |
| TEST-01 | Claude (Fable) for Greg, January 1, 2027. Original flight controller tests, `Unity/Assets/Flyboyz/Tests/PlayMode/Flight/`. They build their walls and tubes at run time from Unity cubes and generated meshes | Project code. No asset files or third-party input. AI-written, disclose. |
| PLAY-01 | Claude (Fable) for Greg, first playable build, January 1, 2027. Original code in `Unity/Assets/Flyboyz/Presentation/Flight/`, with `FlightClipSelectorTests.cs`, `LookFlightTests.cs`, `BootstrapFlightTests.cs`, `BootstrapLookFlightTests.cs` and `BootstrapMoveTests.cs`. Original practice course under `Course` in `Bootstrap.unity`, from a one-off editor script: checked floor, 4-unit tube of box pieces from z 12 to 52, open-topped hall 60 wide, 60 deep and 40 high, four platforms at heights 7 to 29, 8-unit landing ring and three marker spheres without colliders. Uses the kid (CHR-02, CHR-03) and the flight controller (P1-FLIGHT-01) | Project code and temporary greybox. Unity cube and sphere meshes, and seven plain-colour URP Lit materials stored in the scene. No textures or third-party input. AI-written, disclose. |
| UI-01 | Claude (Fable) for Greg, January 2, 2027. Original stamina bar: `Unity/Assets/Flyboyz/Presentation/Stamina/` and `BootstrapStaminaTests.cs`. Draws with the CAM-02 shader | Project code. Built at runtime from plain triangles, with no textures, fonts or models. AI-written, disclose. |
| CHR-01 | Procedural fly character generator and presets, `Art/Characters/generator/` and `presets/`. Written January 1, 2027 by Claude (Fable) for F1 under Greg's direction. Original Python, no external mesh, texture, rig or motion input. | Original project code. AI-written, disclose. Working default. |
| CHR-02 | Kid prototype model, rig and 65 clips, `Unity/Assets/Flyboyz/Presentation/Characters/Kid/Kid.fbx`, and review images in `Art/Characters/review/`. Output of CHR-01 with preset `kid`, no random seed. Geometry fingerprint and contents in `export/Kid.json`. Inputs: written brief, game design text, and the REF-03 squad concept, viewed privately as visual reference for costume and proportions. No image, texture or trace of it is in the repo. Shoulder patches are a simplified US flag. | Original project asset. AI-assisted, disclose. Prototype. Greg called the first version a good starting point on January 1. The concept-matched version awaits his look. Commander and heavy veteran appear only as proportion tests in a review image. |
| CHR-03 | Claude (Fable) for Greg, F1, January 1, 2027. Original import script and tests: `Unity/Assets/Flyboyz/Presentation/Characters/Editor/` and `KidPrefabTests.cs`. The script generates the kid's materials, animator controller and prefab beside `Kid.fbx`, from CHR-02 and the plain colours in `Kid.json` | Project code and generated Unity assets. No textures or third-party input. AI-written, disclose. |
| TOOL-02 | Blender 5.3.1 as the `bpy` Python module (GPL), and Pillow for contact sheets (MIT-CMU) | Build tools only. Not redistributed in the repo or game. |

REF-03 covers the greybox/moth encounter, military kid revision, sugar bowl squad, Mantis and Longlegs club scene, serum hangar, concealed entrance, six-room bunker and atrium/cistern revision. These are working descriptions of the concepts. No production assets have been imported by this PR.

## Tools and purchases

- **Unity and Blender:** start with original geometry. Record editor, package and generator versions. A package manifest can inventory dependencies alongside a rights and notices record. Check third-party add-ons and bundled content separately.
- **Unity Asset Store:** ownership alone is insufficient evidence for a public source commit. Check the specific asset and permitted users. Keep restricted source outside Git and provide a working fallback. At insect scale test close-up surfaces, collision, lighting and performance in one room before adapting a whole environment.
- **Meshy and ElevenLabs:** options only. Record plan, applicable terms at generation, job reference, tool or model, authorized inputs and permitted outputs. Verify voice consent separately. Keep account details private. Use temporary original sounds or silence if unresolved.
- **AI disclosure:** record actual tool usage by task, including code, writing, concept art and audio. Do not list optional tools as used until they are.

## P3 training approach

P3-TRAINING-01 · ATLAS with ChatGPT/Codex, January 1, 2027. Original procedural prototype for project use. See [recipe and output manifest](World/TrainingApproach.md). Tests/World/training.py and check_training.py author and check the deterministic TrainingLayout.json beside TrainingBlockout.cs under Unity/Assets/Flyboyz/Editor/Generation. Reuses the project P3-A hut and pipe proportions from #33. No imported artwork. Fixed dimensions and seven colours, no seed. Project Unity 6000.7.1f1 cube mesh, BoxCollider and URP Lit/Unlit shaders. GeneratedBlockout prefab and Training-{brass,coal,gold,ice,stone,timber,wood} materials under Generated, including associated metadata, pending Unity generation and verification. Disclose AI assistance.
