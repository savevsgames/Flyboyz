# P3 · Training approach

ATLAS · [#28](https://github.com/savevsgames/Flyboyz/issues/28) · disposable placement study. The player starts above the apron. Fly +Z into the hut, climb between two cyan guides, crest the gold seat at Y 86 and dive slightly forward between the two shaft stripes. Look down for the big cyan arrow on the catch floor. Its point leads toward narrowing brackets on the forward wall. Brake at the cyan opening at Y −14. Fly straight through the brass pipe. It widens to a 12 × 12 closed link, then opens into a 52 × 32 × 22 room. The cyan floor grid marks 4 U squares for height judgement. Follow three gold floor stripes into the room. Hover at entry height above the last stripe to bring all three roots within 10 U. Three gold bars mark the sparring screen. There is a dry catch floor below the pipe. No tank, water, enemies, lighting system, mission state or scene change in this package.

## Generate and verify

Use **Flyboyz → P3 → Generate training approach** outside Play or launch a fresh Unity process with the project closed from the repository root.

    & $env:UNITY_EDITOR -batchmode -nographics -quit -projectPath "$PWD/Unity" -executeMethod Flyboyz.Editor.Generation.TrainingBlockout.Generate -logFile "$PWD/Training.log"

Require successful exit and “P3 TRAINING PASS 103 parts, 45 solids, 10 markers”. Generate twice. Compare the second output with the first, including GUIDs, transforms, materials and collision. Add Generated.meta (if new), Generated/GeneratedBlockout.prefab and the seven Generated/Training-*.mat files with their metadata under Unity/Assets/Flyboyz. Run python Unity/BuildTools/check_meta.py on the full checkout. Keep lights, enemy instances, player, camera and any hand-authored content outside the generated prefab. The editor regenerates only this prefab and its palette. A generated instance needs no editor scripts or external files in the player.

Fable places one instance in the Windows scene and verifies the start, the dive and braking with both bodies, tube camera, ceiling, door seams, reset, lighting, three target locks, strike chain and repeat after knockout. Check both characters together in the pipe. Keep Bootstrap unchanged here. No combat perches. The exit is also the return passage.

## Placement contract proposed to Astra

ATLAS owns these empty immediate children. Read world position and forward from the instance by exact child name. Positions below are prefab-local actor roots in U. No sole adjustment. Astra consumes positions for gameplay. Fable binds spawn, model and lighting. The screen is noncolliding trim flush against a solid wall.

| Name | XYZ | Faces |
|---|---|---|
| anchor.shiter.player_start | 0, 44, 42 | +Z |
| anchor.shiter.training_entry | 0, −14, 302 | +Z |
| anchor.shiter.training_enemy_01 | −3.5, −15, 315 | −Z |
| anchor.shiter.training_enemy_02 | 0, −12, 320 | −Z |
| anchor.shiter.training_enemy_03 | 3.5, −14, 315 | −Z |

The solid shell is grouped under room.shiter.training. The five additional light sockets are local dressing aids named light.hut, light.shaft, light.link, light.arena.0 and light.arena.1. The final room will move. Do not bake these positions into other systems.

## Scale iteration

Edit Dimensions in Tests/World/training.py. Keep the 200 × 350 × 220 hut, 44 throat, 74 seat and 84 long pipe with 4 clear from P3-A until play feedback. The changed link bypasses the rest of HQ. Refresh and check from repo root.

    python Tests/World/training.py --write
    python Tests/World/check_training.py
    python Tools/check_names.py --require-exports

TrainingLayout.json is a deterministic editor input. The cloud check detects stale data, walks the same portal IDs used to cut the openings, sweeps root-relative boxes on the sample route and checks target distances, sightlines, layer-independent enclosure samples and rejected changes. Negative cases include a 0.6 bore with an otherwise connected graph and a missing outlet. This proves geometric clearance for the sampled path. It cannot establish Unity collision response, flight timing or camera visibility.

The final three cross-lines viewed from the entrance now measure 0.10 U across. The earlier ones remain 0.06 U. Check for shimmer while flying low in both directions in the player. Spacing, gold strike cues, placement markers and colliders stay unchanged.
