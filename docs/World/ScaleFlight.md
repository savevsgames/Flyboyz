# P3-A · Fly the scale references

ATLAS · Editor-only, optional. No change to builds. On this branch open Bootstrap, enter Play, stay at spawn and select **Flyboyz → P3-A → Start scale flight** on the Unity menu. Focus Game view. If you already moved, tap R first and wait for reset. Stop Play to return to the normal course. Do not save play-mode objects. Use normal scene reload.

## First lap

Use mouse look and W/S to climb or dive, A/D to slide, release to hover, Shift for speed. R returns to the start of this collection. Use the existing kid as your ruler.

1. Look left at the five adults, then right at the AA, red cap and straw. Land on the cap and look back at them. Each white ground dash marks one adult length, gold every five. The human props are simple silhouettes. The straw is a solid outer-size gauge.
2. Approach the five blue pods. Gold marks 05. Compare the open front to the helmet and wings. The 2.4 wide, 3.4 high recess is a camera test, not a required passage. Back out or fly over the tops.
3. Choose a brass gate. Left to right they are 4, 8 and 12 clear. Compare turning back through each. Far right at X 26 is a separate 1.65 × 2.1 slot centred at height 2. Fly through slowly to judge camera compression. It has no actor gate. The baseball is to the left. Skim the lane between grass blades, then climb above them.
4. Fly through the tall doorway. The facade marks every 10 U, gold every 50. Ascend between the cyan guides to just above the seat at 74. The gold edges outline a 44 U square drop. Look steeply down and dive slightly forward. Brake when the cyan mouth is ahead. Water is solid blue at −28. If you touch it, climb 14 to the opening.
5. Fly straight ahead through the 4 × 4 dry duct, slow at the last cyan pair, then descend to the gold 8 U landing disc behind the hut. Rise beyond the rear wall and orbit the 350 U roof. Use R whenever you want another lap.

The hut faces the runway. Its 200 × 220 footprint starts at Z 66. The tank spans X ±80, Z 134–218, Y −44 to −6. The simplified throat is central, with a straight 84 U pipe along +Z to the open cutaway. The empty space beneath the floor is intentional. This measures scale independently of the proposed off-centre seat and bent entrance. No final room placements, scanner, combat, AI, flood or mission triggers.

## What to record

- Greg: Which object first makes you feel fly-sized? Do the adults feel like Dad beside the kid? Is 05 too big, too small or convincing? Does crossing the hut feel exciting or slow?
- Fable: Check console on import, ordinary Play before opting in, input and R after switching, pod entry and backing out, gate corners, ceiling clearance, water stop and the full pipe. Inspect camera and helmet especially in the 2.4 U pod recess and between pods (1.5 U). Check that no practice lock survives. Stop and restart twice and confirm Course, targets and clean scene state return. No build required.
- Record commit, camera losses, collisions and rough lap time. Compare the visual adult estimates before changing physics or building a room.

## Data and checks

ScaleFlight.csv beside the editor command is the sole authored table. Each local key names a Unity primitive with palette key, centre XYZ, full XYZ extents in U and a solid flag. Axis aligned, invariant decimal point, no quoted fields. Layer 6 solids, visual markings have disabled colliders. These keys are not shared gameplay IDs. Paths and data contracts for later generated prefabs remain separate.

Run from the repository root:

    python Tests/World/check_scale.py
    python Tools/check_names.py --require-exports
    python Unity/BuildTools/check_meta.py

The segment test expands boxes by 0.39 horizontally and 0.66 vertically for Kid and 0.80 for an adult, using the current shared radius until Astra defines adult width, with another 0.25 on the sample lap. Curved shapes use conservative bounds. This checks spatial fit only. No physics, input timing, camera or Unity rendering is simulated.

For Fable, with the project closed, run a fresh Unity process from the repo root in PowerShell.

    & $env:UNITY_EDITOR -batchmode -nographics -quit -projectPath "$PWD/Unity" -executeMethod Flyboyz.Editor.Generation.ScaleFlight.CheckBatch -logFile "$PWD/ScaleFlight.log"

Require a successful process and `P3-A PASS` with 289 parts in the log. This constructs the same table in a disposable additive scene, checks the spawn, water and slot with Unity overlaps, and samples the pipe every U at 0.98 and 1.60 height with positive wall controls. It does not drive the camera or replace the interactive lap.

For slot tuning edit the four slot rows together. With width W and height H, each side is 4 − W/2 wide at X 26 ± (2 + W/4). The lower and upper bars span W, from Y 0 to 2 − H/2 and from 2 + H/2 to 6 respectively. Retest the expected dimensions and edge probe after tuning. Keep the future Training/I8 gap of 4 U free of thick shared walls until portal review.
