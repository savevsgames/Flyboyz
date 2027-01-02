# P3 · Fly the settled escape

ATLAS · #28 · Isolated inspection after release, with the fan open and the ring pool at Y −119. Use the seven Escape prefabs **instead of** the earlier inspection set. Room IDs repeat across states. The training shortcut has a different origin.

## Pod 05

Keep the kid at anchor.shiter.pod_05 facing +Z. Place the reveal camera at **(12.5, −117, −55)** facing −Z, five units out from his face at root height. The local socket.wake in EscapeLab marks this position. Use the same coordinates to inspect the earlier closed-leaf lab without regenerating it. The 0.2 U camera probe has clear line of sight. Check helmet, wings, near clip and veteran occlusion in Unity.

Use this fixed view only for the stationary wake-up. Cut away **before** he moves toward the lens. For a pull-out shot, track the camera forward with him, maintaining that five-unit lead. Once his root reaches Z −53.5 the full chase offset clears the lip. Cut to chase there. On Rescued restore go directly to staging. The opening holds this view for the kid's first line after the rescue, then cuts to the chase view at staging (`OpeningShots.Waking`). Fable owns the shots and Astra owns control transfer. No camera or spawn changes here.

## Flight card

1. Inspect the exposed pod fronts, dry west ledge and sealed return. Cross the already open leaf from (29, −108, −44). Rise at X 48 into Engineering. Use the earlier [rescue pair](RescueRooms.md) for the locked crack.
2. The torn feed cuts across Y −96. Dive to (54, −101, −29) and hold altitude until Z −20, or take X 50 at Y −91 over it. Turn west through the battery link. Climb to command and look for two overturned consoles at the dark signal.
3. Return to the atrium. Aim for the wait point (−15, −71, 5) before climbing to (−17, −68, 11). Climbing straight up at Z 11 hits the balcony. Dive under the dropped watch and hook up toward the star. Follow the practice link.
4. Pass north of the fallen rig at Z 58 and turn west through the ripped screen. Pass the face-up berths and dive south at X −55. Climb seven units at Z 32 into the hangar. Both intake and arrival are sealed. The quarters link remains open for exploration. This layout cannot enforce mission order.
5. Pass the retracted guard at X −65. Turn west at Z 52 and climb at X −94. Single amber floor bars mark the west dive under the root. Paired cyan bars mark the north detour. Surface at (−137, 4, 67) or (−128, 4, 81). The grates end in open air. Park dressing and the daylight transition come later.

The lower route from the near-side lineup measures about 698 U via the west dive or 693 U via the detour. At 10 U/s that is roughly 70 seconds before braking, rescue and interactions. Time both using the active build settings. The approach is a flight suggestion. Duct turns, strap gaps (2.77 high), pod mouths (2.4 wide), the flooded deck, speed and camera recovery need Unity checks. Cyan sheets mark water with no collision or simulation. No moving hazards, event bindings, lighting, actor gates or checkpoint transitions.

## Rebuild and verify

Edit rooms and passages in Tests/World/headquarters.py, settled translations in damage_survey.py and local damage in bake_escape.py. The bake derives fresh walls, openings and corridor skins from those definitions. Never move generated solids by hand.

    python Tests/World/bake_escape.py --write
    python -m unittest discover -s Tests/World -p "check*.py"
    python Tools/check_names.py --require-exports

Outside Play use **Flyboyz → P3 → Generate settled escape** twice or run Flyboyz.Editor.Generation.SurveyRoomGenerator.GenerateEscape in batch mode. Expect P3 ESCAPE PASS and a clean second generation. Recheck GenerateBranches for unchanged output. Run python Unity/BuildTools/check_meta.py. Fable adds the seven Survey folders below with GeneratedBlockout.prefab and metadata. Instantiate together at zero, identity rotation and unit scale in a disposable inspection scene.

| Folder under Unity/Assets/Flyboyz/Generated/Survey | Parts | World solids | Marks |
|---|---:|---:|---:|
| EscapeLab | 64 | 56 | 16 |
| EscapeEngineering | 49 | 43 | 3 |
| EscapeAtrium | 81 | 42 | 8 |
| EscapeI8 | 51 | 45 | 3 |
| EscapeTraining | 79 | 62 | 4 |
| EscapeBarracks | 100 | 81 | 5 |
| EscapeHangar | 313 | 293 | 8 |

P3-ESCAPE-01 reuses P3-ROOMS-01, P3-RESCUE-01, P3-BRANCHES-01 and P3-DEPTH-01. Deterministic Python 3.12 bake, no seed. Only the existing palette and basic Unity cubes. The hangar owns the long exterior tunnels. Profile their separate wall panels before production use.
