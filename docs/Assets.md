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
| P3-A-01 | ATLAS (ChatGPT/Codex) for Greg, January 1, 2027. Original scale references in `Unity/Assets/Flyboyz/Editor/Generation/ScaleFlight.csv` and `ScaleFlight.cs`, associated metadata, `Tests/World/check_scale.py` and `docs/World/ScaleFlight.md`. One row per temporary part, deterministic with no seed. Use the project Unity editor, built-in primitive meshes and project URP Lit/Unlit shaders. Existing Bootstrap kid CHR-02 and REF-03 visual direction, no source art copied. | Project prototype, AI-assisted. No external asset import or saved scene output. |
| P3-ROOMS-01 | ATLAS with ChatGPT/Codex, January 1, 2027. Original hangar and atrium. Tests/World/{headquarters,bake_rooms,check_room_bake}.py, SurveyRooms.json and SurveyRoomGenerator.cs under Unity/Assets/Flyboyz/Editor/Generation. Deterministic, no seed. [Recipe and prefab manifest](World/Survey.md). | Prototype. Unity 6000.7.1f1 cube and URP Lit/Unlit by reference. Generated/Survey palette amber, brass, deck, ice, red and steel (.mat), two room prefabs and associated metadata, generated in Unity 6000.7.1f1 (#57). No imported assets. Disclose AI assistance. |
| P3-RESCUE-01 | ATLAS with ChatGPT/Codex for Greg. Original deterministic rescue-room geometry in Tests/World/bake_rescue.py and check_rescue_rooms.py. Uses headquarters.py and the P3-ROOMS-01 generator extended for RescueRooms.json. [Recipe and output manifest](World/RescueRooms.md). | Prototype. Reuses Unity cubes and existing Survey palette. No imported content. Two prefabs and metadata generated in Unity 6000.7.1f1. Disclose AI assistance. |
| REF-01 | Greg's earlier Flyboyz screenplay and Quarryton tabletop setting, described by Greg | Background for the new design. No manuscript, third-party rules text or artwork imported. Confirm jam treatment of existing material before submission. |
| REF-02 | Greg's outhouse cutaway sketch and design direction | Layout reference only. Private sketch excluded from Git. |
| REF-03 | Greg and Astra, OpenAI image generation, January 1 concept series listed below | Art direction only. No source images or textures in the build or repo. Check inputs and permissions again before any direct use. |
| CAM-01 | Fable (Claude Code) for Greg, F2, January 1. Original work: camera code under `Unity/Assets/Flyboyz/Presentation/FlightCamera/` and checks under `Tests/FlightCamera/` | Project code. The preview builds its course and creatures at runtime from Unity cube and sphere primitives, so there are no asset files. Fixed layout in `FlightCameraCourse.cs`. No third-party code or packages. Record AI assistance in jam disclosure. |
| CAM-02 | Fable (Claude Code) for Greg, F2, January 2, 2027. Original target marker: code and `TargetMarker.shader` under `Unity/Assets/Flyboyz/Presentation/Targeting/` | Project code. Brackets, reticle, pointer, arrow and attack warning are built at runtime from plain triangles, with no textures, fonts or models. The shader includes URP's `Core.hlsl` by reference. AI-written, disclose. |
| DOC-01 | Astra with Greg's direction, ChatGPT/Codex, PR #1 Markdown files | Original project planning and writing. Record AI assistance in jam disclosure. |
| TOOL-01 | Fable (Claude Code) for Greg, F0, January 1. Original work: assembly definitions, smoke tests and Windows build script under `Unity/Assets/Flyboyz/`, plus `Unity/BuildTools/` | Project code and tooling. No third-party code or assets. `.meta` GUIDs are random, from `check_meta.py --fix`. Record AI assistance in jam disclosure. |
| P3-BRANCHES-01 | ATLAS with ChatGPT/Codex. Original deterministic geometry in Tests/World/{bake_branches,bake_rooms,check_branches}.py. BranchRooms.json and SurveyRoomGenerator.cs under Unity/Assets/Flyboyz/Editor/Generation. [Recipe and output manifest](World/BranchRooms.md). | Reuse Survey palette and Unity cube references. No imported assets. Three new room prefabs and associated metadata, generated in Unity 6000.7.1f1. Disclose AI assistance. |
| P3-ESCAPE-01 | ATLAS with ChatGPT/Codex for Greg. Original settled geometry via Tests/World/bake_escape.py, check_escape.py, EscapeRooms.json and SurveyRoomGenerator.cs under Unity/Assets/Flyboyz/Editor/Generation. [Recipe, inputs and seven prefab outputs](World/EscapeRing.md). | Prototype inspection. Existing Survey palette and Unity cubes by reference, no imported assets. Unity outputs and associated metadata pending verification. Disclose AI assistance. |
| PKG-01 | Unity Technologies packages for Unity 6000.7.1f1, pinned in `Unity/Packages/manifest.json` and `packages-lock.json`: URP 17.7.0, Input System 6.7.0, Test Framework 1.9.0 and their dependencies | Referenced by version only. No package source, samples or fonts are in the repo. License notices still need checking before release. |
| P2-TARGET-01 | Astra, ChatGPT/Codex, January 1. Original selection and chain logic in Core/TargetSelection.cs, Runtime/TargetLock.cs, Runtime/Targetable.cs, the driver adapter, Tests/Targeting and BootstrapTargetTests.cs. Extends INPUT-01 and reuses PLAY-01 marker spheres at runtime | No new art, audio, packages or external assets. Record AI coding assistance. |
| INPUT-01 | Claude for Greg, F0, January 1. Original `Unity/Assets/Flyboyz/Runtime/Input/FlyboyzControls.inputactions`, from the proposed first bindings in the game design, plus pause on Escape and LowHover on left Alt | Project data. Move, Look, Boost, LowHover, Strike, LockTarget, SwitchTarget and Pause are used in Bootstrap and covered by PlayMode tests with virtual devices. Record AI assistance in jam disclosure. |
| RENDER-01 | Default settings files generated by URP 17.7.0: `UniversalRenderPipelineGlobalSettings.asset` and `DefaultVolumeProfile.asset`. Pipeline and renderer assets configured by Claude for Greg, F0, January 1: `FlyboyzUrp.asset` and `FlyboyzRenderer.asset`. All in `Unity/Assets/Flyboyz/Presentation/Rendering/` | Engine configuration. No textures or models. References URP package resources by GUID. |
| SCENE-01 | Claude for Greg, F0, January 1. Original `Unity/Assets/Flyboyz/Scenes/Bootstrap.unity`, built by one-off editor scripts. The capsule placeholder was replaced by the kid prefab (CHR-02, CHR-03) and the cube floor by the practice course (PLAY-01) | Temporary greybox. Uses Unity built-in meshes and the URP default material by reference. No imported assets. Record AI assistance in jam disclosure. |
| TEST-01 | Claude (Fable) for Greg, January 1, 2027. Original flight controller tests, `Unity/Assets/Flyboyz/Tests/PlayMode/Flight/`. They build their walls and tubes at run time from Unity cubes and generated meshes | Project code. No asset files or third-party input. AI-written, disclose. |
| P3-CUES-01 | ATLAS with ChatGPT/Codex, January 1, 2027. Additional original, noncolliding markings for P3-TRAINING-01. Tests/World/training.py emits dive.* and grid.* records in the existing TrainingLayout.json. | Same Unity cubes and ice material. Six arrow pieces, eight brackets and nineteen floor lines. Deterministic. No imports. Prefab refresh pending. |
| P3-DEPTH-01 | ATLAS with ChatGPT/Codex. Original geometry adjustments to P3-ROOMS-01 and P3-CUES-01 via Tests/World/{bake_rooms,training,check_distance_cues}.py. SurveyRooms.json landmark.* and TrainingLayout.json grid.cross.5–7. See survey and training guides. | Reuse existing Unity cubes and palette. No imported assets or seed. Refresh atrium and training prefabs in Unity. Disclose AI assistance. |
| PLAY-01 | Claude (Fable) for Greg, first playable build, January 1, 2027. Original code in `Unity/Assets/Flyboyz/Presentation/Flight/`, with `FlightClipSelectorTests.cs`, `LookFlightTests.cs`, `BootstrapFlightTests.cs`, `BootstrapLookFlightTests.cs` and `BootstrapMoveTests.cs`. Original practice course under `Course` in `Bootstrap.unity`, from a one-off editor script: checked floor, 4-unit tube of box pieces from z 12 to 52, open-topped hall 60 wide, 60 deep and 40 high, four platforms at heights 7 to 29, 8-unit landing ring and three marker spheres without colliders. Uses the kid (CHR-02, CHR-03) and the flight controller (P1-FLIGHT-01) | Project code and temporary greybox. Unity cube and sphere meshes, and seven plain-colour URP Lit materials stored in the scene. No textures or third-party input. AI-written, disclose. |
| UI-01 | Claude (Fable) for Greg, January 2, 2027. Original stamina bar: `Unity/Assets/Flyboyz/Presentation/Stamina/` and `BootstrapStaminaTests.cs`. Draws with the CAM-02 shader | Project code. Built at runtime from plain triangles, with no textures, fonts or models. AI-written, disclose. |
| UI-02 | Claude (Fable) for Greg, January 2, 2027. Original slow-time marks and game menu: `ZoneAim.cs`, `GameMenu.cs`, `NearWings.cs` and additions to `TargetMarker.cs`. Extends INPUT-01 with SlowTime on left Ctrl and Menu on M, and moves LowHover from left Alt to C | Original code. No art, fonts or sounds added. Record AI assistance in jam disclosure. |
| SCENE-02 | Claude (Fable) for Greg, January 2, 2027. Training scene script `TrainingScene.cs`, `TrainingRoom.cs` and the `Training.unity` it writes, from SCENE-01, P3-TRAINING-01 and the sparring partner prefab | Project code and generated scene. Adds five point lights. No imported assets. AI-written, disclose. |
| CHR-01 | Procedural fly character generator and presets, `Art/Characters/generator/` and `presets/`. Written January 1, 2027 by Claude (Fable) for F1 under Greg's direction. Original Python, no external mesh, texture, rig or motion input. | Original project code. AI-written, disclose. Working default. |
| CHR-02 | Kid prototype model, rig and 114 clips, `Unity/Assets/Flyboyz/Presentation/Characters/Kid/Kid.fbx`, and review images in `Art/Characters/review/`. Output of CHR-01 with preset `kid`, no random seed. Geometry fingerprint and contents in `export/Kid.json`. Inputs: written brief, game design text, and the REF-03 squad concept, viewed privately as visual reference for costume and proportions. No image, texture or trace of it is in the repo. Shoulder patches are a simplified US flag. | Original project asset. AI-assisted, disclose. Prototype. Greg called the first version a good starting point on January 1. The concept-matched version awaits his look. |
| CHR-03 | Claude (Fable) for Greg, F1, January 1, 2027. Original import script and tests: `Unity/Assets/Flyboyz/Presentation/Characters/Editor/` and `KidPrefabTests.cs`. The script generates the kid's materials, animator controller and prefab beside `Kid.fbx`, from CHR-02 and the plain colours in `Kid.json` | Project code and generated Unity assets. No textures or third-party input. AI-written, disclose. |
| CHR-05 | Squad and sparring partner models from CHR-01: presets `commander` (Dad), `veteran_*` and `sparring_partner`, and `review/squad.jpg`. Claude (Fable) for Greg, January 2, 2027. Inputs: Greg's written direction, the game design text and REF-03, viewed privately for costume and proportions. No image, texture or trace of it is in the repo | Original project assets. AI-assisted, disclose. Greg approved them as a starting point on January 1. The Scout was redesigned twice on his notes, as a woman of about 18. |
| CHR-06 | Claude (Fable) for Greg, January 2, 2027. Sparring partner for the training room: `Unity/Assets/Flyboyz/Presentation/Characters/SparringPartner/` from CHR-05, `HitReactions.cs`, `SparringPartnerImport.cs`, `CharacterImport.cs`, `SparringPartnerTests.cs` and `BootstrapSparringTests.cs` | Project code and generated assets. No textures or third-party input. AI-written, disclose. |
| CHR-07 | Claude (Fable) for Greg, January 2, 2027. Block, parry, dodge and attack playback: `DefenseAnimator.cs`, its part of `HitReactions.cs` and `FlightAnimator.cs`, `DefenseAnimatorTests.cs` and `BootstrapDefenseAnimationTests.cs` | Project code, no third-party input. AI-written, disclose. |
| CHR-08 | Claude (Fable) for Greg, January 2, 2027. Found weapons for the kid and the redrawn Lt. Tiny, Jackpot and Commander Conquer: `Art/Characters/generator/weapons.py`, the three `veteran_*` presets, `review/weapons.jpg` and `review/veterans.jpg`. Inputs: Greg's written list and descriptions. No external mesh, texture or reference image | Original project code and output. AI-assisted, disclose. Drafts awaiting Greg's approval, not in Unity. |
| CHR-09 | Claude (Fable) for Greg, January 2, 2027. The kid's mom, the fly paper reel that replaces the grapple launcher, and 26 draft weapon clips: `Art/Characters/presets/mom.json`, `generator/weapons.py`, `generator/poses.py`, and `review/family.jpg`, `weapon_moves.jpg`, `fly_paper.jpg` and `tripwire.jpg`. Inputs: Greg's written descriptions. No external mesh, texture, motion or reference image | Original project code and output. AI-written, disclose. The mom is a draft, not exported for Unity |
| CHR-10 | Claude (Fable) for Greg, January 2, 2027. Weapons in Unity: the weapon meshes and 25 weapon clips in `Kid.fbx`, the fly paper wrap and `Snared` in `SparringPartner.fbx`, both from CHR-08 and CHR-09, and the code that shows them: `WeaponAnimator.cs`, `LooseTrack.cs`, the generated `LooseTracks.cs`, its parts of `StrikeAnimator.cs` and `HitReactions.cs`, and `ChargeEffect.cs` and its part of `SpeedEffectDriver.cs`, and `BootstrapWeaponTests.cs`. Also seven charge and miss clips. Replaces the plain shapes of P2-GEAR-01 and P2-REEL-01 on screen | Original project assets and code. No textures or third-party input. AI-written, disclose. Prototype awaiting Greg's look and a Unity run |
| FX-01 | Claude (Fable) for Greg, speed effect, January 1, 2027. Original shader and code in `Unity/Assets/Flyboyz/Presentation/SpeedEffect/`, with `SpeedEffectAmountTests.cs`, `SpeedEffectTests.cs` and `BootstrapSpeedEffectTests.cs`. Blur and comic speed lines are computed in the shader | Project code. No textures, meshes or third-party input. Uses URP 17.7.0 shader includes by reference. AI-written, disclose. |
| CHR-04 | Claude (Fable) for Greg, F1, January 2, 2027. Original strike playback code: `Unity/Assets/Flyboyz/Presentation/Combat/`, `StrikeClipTests.cs` and `BootstrapStrikeTests.cs`. Plays CHR-02 clips | Project code. No assets or third-party input. AI-written, disclose. |
| TOOL-02 | Blender 5.3.1 as the `bpy` Python module (GPL), and Pillow for contact sheets (MIT-CMU) | Build tools only. Not redistributed in the repo or game. |

REF-03 covers the greybox/moth encounter, military kid revision, sugar bowl squad, Mantis and Longlegs club scene, serum hangar, concealed entrance, six-room bunker and atrium/cistern revision. These are working descriptions of the concepts. No production assets have been imported by this PR.

## Tools and purchases

- **Unity and Blender:** start with original geometry. Record editor, package and generator versions. A package manifest can inventory dependencies alongside a rights and notices record. Check third-party add-ons and bundled content separately.
- **Unity Asset Store:** ownership alone is insufficient evidence for a public source commit. Check the specific asset and permitted users. Keep restricted source outside Git and provide a working fallback. At insect scale test close-up surfaces, collision, lighting and performance in one room before adapting a whole environment.
- **Meshy and ElevenLabs:** options only. Record plan, applicable terms at generation, job reference, tool or model, authorized inputs and permitted outputs. Verify voice consent separately. Keep account details private. Use temporary original sounds or silence if unresolved.
- **AI disclosure:** record actual tool usage by task, including code, writing, concept art and audio. Do not list optional tools as used until they are.

## P3 training approach

P3-TRAINING-01 · ATLAS with ChatGPT/Codex, January 1, 2027. Original procedural prototype for project use. See [recipe and output manifest](World/TrainingApproach.md). Tests/World/training.py and check_training.py author and check the deterministic TrainingLayout.json beside TrainingBlockout.cs under Unity/Assets/Flyboyz/Editor/Generation. Reuses the project P3-A hut and pipe proportions from #33. No imported artwork. Fixed dimensions and seven colours, no seed. Project Unity 6000.7.1f1 cube mesh, BoxCollider and URP Lit/Unlit shaders. GeneratedBlockout prefab and Training-{brass,coal,gold,ice,stone,timber,wood} materials under Generated, including associated metadata, were generated in Unity 6000.7.1f1 on January 1, 2027. Two runs gave identical files. Disclose AI assistance.

## P8 Mosquito Banditos

P8-BANDITO-01 · ASTRA with ChatGPT/Codex, January 2, 2027. Original procedural placeholders for project prototype use. Unity 6000.7.1f1 runtime recipe v1 in Unity/Assets/Flyboyz/Runtime/BanditoEncounter.cs, Body method. Five scaled built-in spheres with the default material form the head, abdomen, proboscis and paired wings. Fixed transforms, no seed, imported inputs or saved model. Only original generator code is committed. Disclose AI assistance. Unity appearance and release review pending.

### P6-OPENING-SCENE-01 · ASTRA · January 2, 2027

Original Unity editor assembly and runtime blockout by ASTRA with ChatGPT/Codex. OpeningScene.Generate reuses the internal Bootstrap pilot and Kid prefab as stand-ins for Dad, his son and four veterans. It instantiates existing survey shapes from Atlas's opening, panels, park, rescue, beacons and settled recipes. Runtime uses built-in Unity cubes for gate, ring guard, water and fan sweep, plain GUI text, and the P8-BANDITO-01 shapes. OpeningGuide coordinates come from the repository's check_park, check_opening and check_escape survey routes. DRAFT dialogue is original placeholder text based on Greg's Flyboyz story. Generated outputs are Opening.unity, survey prefab and palette folders, selected opening and flood JSON copies and their Unity metadata. No external assets, audio, new dependencies or fees.

P6-BREACH-01 · ASTRA · Original runtime Unity cube overlays, blue jet, red point light and damped camera motion. Uses #120 AttackSurvey.json by Atlas, copied into Generated/Survey. No external art or audio. Rebuild Opening before Play.

### P9-MITT-LESSON-01 · ASTRA · January 2, 2027

Original opt-in prototype by ASTRA with ChatGPT/Codex for Flyboyz. Unity 6000.7.1f1 runtime recipe in Unity/Assets/Flyboyz/Runtime/JackpotLesson.cs. A built-in capsule scaled (0.8, 0.7, 0.8) with the project pipeline material stands in for Jackpot. Cyan property blocks mark the three original P3-MITT-01 studs. Plain Unity GUI displays original DRAFT guidance. The PlayMode fixture recreates those studs with three 1.1 U cubes. Reuses the internal PilotWeaponry toothpick cylinder and BanditoEncounter fruit fly primitives. Deterministic, no saved geometry, third-party assets, audio or fees. Prototype use only pending Unity and release review. Disclose AI assistance.
### P2-REEL-01 · ASTRA · January 2, 2027

Original temporary fly paper reel and line by ASTRA with ChatGPT/Codex. Unity 6000.7.1f1 runtime primitives in PilotWeaponry.Display and FlyPaperLine.Draw. A flat tip and spool use one cube and one cylinder. Each yellow strip is a collider-disabled cube with a property block and the project render pipeline's default material. Deterministic geometry, no external inputs, saved meshes, audio or fees. Reuses temporary project clips GrabReach and HeavyPunch. Replace with the kid team's launcher when available. Prototype only, pending Unity and release review. Disclose AI assistance.

### P2-PRIMITIVE-01 · ASTRA · January 2, 2027

Runtime/Resources/FlyboyzPrimitive.mat is an opaque white variation of our Generated/Survey/deck.mat, using the existing Unity URP Lit shader. Original project setup by ASTRA with Codex for Unity 6000.7.1f1. FlightPrimitive.Make shares this resource and uses per-renderer tint. No new package, imported artwork or shader source. Keep the material in Resources for player builds. Project, game and trailer use under existing Unity terms. Disclose AI assistance.
### P6-RAIL-SPY-01 · ASTRA · January 2, 2027

Original temporary curtain rail study by ASTRA with ChatGPT/Codex. Unity 6000.7.1f1 menu generator CurtainRailScene copies the internal Bootstrap setup, adds the project's Kid prefab at adult scale for Dad and places a point light. Output is Assets/Flyboyz/Scenes/CurtainRail.unity and associated metadata. CurtainRailSpy.BuildStudy uses built-in Unity cubes, spheres, capsules, a cylinder, project pipeline default material and property blocks to stand in for the rail, three curtain folds, wallpaper, table, paper and the two people. Dimensions and sightlines are fixed by RailSpy and BuildStudy. No seed or imported media. Original DRAFT subtitles in the project GUI, no recording or score. Prototype only, pending Unity review and Atlas's home. Disclose AI assistance.

**Practice needle and nunchucks · ASTRA · 2027-01-02.** Original Flyboyz stand-ins assembled with Unity primitives in PilotWeaponry.Display using ChatGPT/Codex and the project's own weapon descriptions. No new external art, animation files or dependencies.

### P2-SFX-01 · ASTRA · 2027-01-02 · Original prototype pending listening review

Flight and combat cues for Flyboyz. ASTRA authored the procedural C# generator with ChatGPT/Codex for this project. The generator revision is the source in this commit. Unity 6000.7.1f1 creates 24 kHz mono clips in memory only. Source paths relative to Unity/Assets/Flyboyz are Core/FlightSoundBank.cs and Runtime/FlightSounds.cs.

- Wings uses a half-second periodic 196 Hz fundamental with harmonics and flutter. Pitch follows speed relative to cruise.
- Light and Heavy are descending impacts. Block and Parry use damped noise and ringing partials. Warning and Alert use swept pulses. SlowIn, SlowOut and Throw combine filtered noise with sweeps or swells. Reel uses a pulsed ratchet. The noise generator starts at 1701 plus the cue index.
- No recordings, imported samples, external assets, music or new dependencies. Original project material for source, game and trailer. Disclose AI assistance and Unity as part of project credits. Verify levels and the sound of the loop in Unity and on Windows before release.

Run `dotnet run --project Tests/FlightSounds -c Release` for deterministic render, signal level, seam and speed checks. In Play Mode run `WingPitchContactAndMuteShareOneMix`, then use F2 practice to check the warnings, impacts and throws, F7 to test alerts, 4 for the reel, and left Ctrl on a lock for both Fly Time transitions. F11 toggles persistent mute independent of the linear `Flyboyz.Volume` preference.
### P8-FINALE-01 · ASTRA · January 2, 2027

Original AI-assisted club approach for Flyboyz. ClubFinaleScene.cs and ClubFinale.cs generate an amber slit, dark shutter and four squad markers from Unity 6000.7.1f1 primitive cubes and default pipeline material. Version 1 uses deterministic JanuarySites sockets and the existing moth formation, club and Mantis trials. No external assets, new dependencies or audio. Generate locally with Make club finale after Bootstrap. The generated scene stays out of source control. Unity and release review pending.

### P3-JOBS-01 and P3-TITLE-01 · ASTRA · January 2, 2027

Original Flyboyz prototypes by ASTRA with Codex in Unity 6000.7.1f1. Built for Greg’s opening. No external media, no random seed. Source, game and trailer use. Disclose AI assistance. Dialogue is DRAFT.

- P3-JOBS-01. OpeningDirector.MakeJobs and ShowJobs create the relay, strike mark and evacuation cubes. OpeningScene.Build places the ATLAS P3-VETERANS-01 rooms and coil parts. The runtime moves the three surveyed door and pipe boxes. The earlier standalone placeholder boxes are superseded.
- P3-TITLE-01. OpeningShots.BeginEnding, FrameEnding and DrawEnding create the Flyboyz title, Mantis and Longlegs stand-ins, trial flies, wings and serum drops using primitive cubes, solid colours, a point light and Unity’s default GUI. Uses ATLAS VeteranExit.json flight keys and CutawayStudy.json sockets. No music.

Rebuild with Flyboyz → Make opening scene. Output is the generated Opening.unity scene and its temporary runtime objects. Remove or replace the proxies before final art approval.

### P2-PRIMITIVE-01 · ASTRA · January 2, 2027

Runtime/Resources/FlyboyzPrimitive.mat is an opaque white variation of our Generated/Survey/deck.mat, using the existing Unity URP Lit shader. Original project setup by ASTRA with Codex for Unity 6000.7.1f1. FlightPrimitive.Make shares this resource and uses per-renderer tint. No new package, imported artwork or shader source. Keep the material in Resources for player builds. Project, game and trailer use under existing Unity terms. Disclose AI assistance.

### P6-ATTIC-02 · ASTRA · January 2, 2027

Original attic ambush by ASTRA with Codex. AtticDirector.Eclipse reuses the P8-MOTH-01 wings and P2-PRIMITIVE-01 shapes in Unity 6000.7.1f1. A procedural spider uses spheres and eight cube legs. Temporary lamp dimming and a GUI tint suggest the eclipse. Generated in Attic at runtime, deterministic, no imported assets. Game and trailer use, disclose AI assistance.
### P8-QUEUE-01 · ASTRA · January 2, 2027

RecruitmentLine reuses BanditoEncounter fruit fly geometry for the six soldiers and P2-PRIMITIVE-01 cubes and spheres for the beetle and stick insect. Original deterministic geometry by ASTRA with Codex in Unity 6000.7.1f1. Spawned in ClubFinale at runtime. No external work. Game and trailer use, disclose AI assistance.

### R1-MILL-02 · ASTRA · January 2, 2027

MarketMill uses the existing BanditoEncounter procedural fruit fly for both thieves. ASTRA with Codex in Unity 6000.7.1f1. Original project primitives, no imports. Game and trailer use, disclose AI assistance.

### P5-LIFT-02 · ASTRA · January 2, 2027

MountainLift.Delivery reuses BanditoEncounter’s original procedural fruit flies with new flask and sling cubes. MountainLift.Pose adds a procedural recovery and exit to P5-LIFT-STILTZ-01. ASTRA with Codex in Unity 6000.7.1f1. No changes to human lift assets or outside imports. Game and trailer use, disclose AI assistance.
