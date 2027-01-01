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

## Starting register — January 1, 2027

| ID | Material and origin | Use and status |
| --- | --- | --- |
| REF-01 | Greg's earlier Flyboyz screenplay and Quarryton tabletop setting, described by Greg | Background for the new design. No manuscript, third-party rules text or artwork imported. Confirm jam treatment of existing material before submission. |
| REF-02 | Greg's outhouse cutaway sketch and design direction | Layout reference only. Private sketch excluded from Git. |
| REF-03 | Greg and Astra, OpenAI image generation, January 1 concept series listed below | Art direction only. No source images or textures in the build or repo. Check inputs and permissions again before any direct use. |
| CAM-01 | Fable (Claude Code) for Greg, F2, January 1. Original work: camera code under `Unity/Assets/Flyboyz/Presentation/FlightCamera/` and checks under `Tests/FlightCamera/` | Project code. The preview builds its course and marker at runtime from Unity cube and sphere primitives, so there are no asset files. Fixed layout in `FlightCameraCourse.cs`. No third-party code or packages. Record AI assistance in jam disclosure. |
| DOC-01 | Astra with Greg's direction, ChatGPT/Codex, PR #1 Markdown files | Original project planning and writing. Record AI assistance in jam disclosure. |
| CHR-01 | Procedural fly character generator and presets, `Art/Characters/generator/` and `presets/`. Written January 1, 2027 by Claude (Fable) for F1 under Greg's direction. Original Python, no external mesh, texture, rig or motion input. | Original project code. AI-written, disclose. Working default. |
| CHR-02 | Kid prototype model, rig and 51 clips, `Art/Characters/export/Kid.fbx`, and review images in `Art/Characters/review/`. Output of CHR-01 with preset `kid`, no random seed. Geometry fingerprint and contents in `export/Kid.json`. Inputs: written brief, game design text, and the REF-03 squad concept, viewed privately as visual reference for costume and proportions. No image, texture or trace of it is in the repo. Shoulder patches are a simplified US flag. | Original project asset. AI-assisted, disclose. Prototype. Greg called the first version a good starting point on January 1. The concept-matched version awaits his look. Commander and heavy veteran appear only as proportion tests in a review image. |
| TOOL-02 | Blender 5.3.1 as the `bpy` Python module (GPL), and Pillow for contact sheets (MIT-CMU) | Build tools only. Not redistributed in the repo or game. |

REF-03 covers the greybox/moth encounter, military kid revision, sugar bowl squad, Mantis and Longlegs club scene, serum hangar, concealed entrance, six-room bunker and atrium/cistern revision. These are working descriptions of the concepts. No production assets have been imported by this PR.

## Tools and purchases

- **Unity and Blender:** start with original geometry. Record editor, package and generator versions. A package manifest can inventory dependencies alongside a rights and notices record. Check third-party add-ons and bundled content separately.
- **Unity Asset Store:** ownership alone is insufficient evidence for a public source commit. Check the specific asset and permitted users. Keep restricted source outside Git and provide a working fallback. At insect scale test close-up surfaces, collision, lighting and performance in one room before adapting a whole environment.
- **Meshy and ElevenLabs:** options only. Record plan, applicable terms at generation, job reference, tool or model, authorized inputs and permitted outputs. Verify voice consent separately. Keep account details private. Use temporary original sounds or silence if unresolved.
- **AI disclosure:** record actual tool usage by task, including code, writing, concept art and audio. Do not list optional tools as used until they are.
