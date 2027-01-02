# Mantis at the lookout

Generate Bootstrap, then use **Flyboyz → Make Mantis scene**. Play the generated Mantis scene. It starts at the lookout where the club escape ends. This standalone first pass has four chances. Press R to retry from the lookout. No campaign save writes. The Retreated event fires when Mantis clears the rocks.

1. Fly toward Mantis and right click within 24 U to lock on. Wait 5–7 U away for the first blade to miss. Close to 2 U and tap left click while his guard is open. A careless hit draws a counter.
2. Follow him east around the reflector. Wait at 10–12 U for his long sweep or block outside his elbow at 4–9 U. Rush in and hit him in the 1.4 seconds before his other blade comes back. Camping under his guard draws a counter.
3. Catch him at the split rocks. Get within 2 U and keep the lock. Tap right click in the last quarter second of his windup to redirect the blade as Dad taught him. His arms swing clear and his right eye turns white. Hold Left Ctrl for Fly Time, flick the mouse up to aim high, hold left click for one second and release. The normal combat system pays the stamina cost. A light attack or wrong aim draws a counter. Only a high heavy after the redirect darkens the eye. He pauses, turns and escapes.

The countdown shows seconds on the player’s clock at the current Fly Time rate. The parry lasts 0.25 player seconds even when Fly Time stretches the windup and opening.

## How he looks

Run **Flyboyz → Import Evil Mantis** once after a new export. `MantisEncounter` then shows that character, and keeps its plain shapes only when he has not been imported. `MantisAnimator` picks a clip for each beat, and each clip lasts exactly as long as its beat, so change the clip in `mantis_poses.py` when a time in `MantisDuel.cs` changes. His own arms reach about 1.9 U. When a swing lands he darts forward to cover the rest of its 4 or 9 U and springs back. Only the picture moves. The target and its collider stay where the fight puts them.

## Verification

Run `dotnet run --project Tests/Mantis -c Release -p:NuGetAudit=false` for the JanuarySites flight corridor, failed reads and a clean fight using GuardWindow and StrikeSequence at 30, 60 and 144 Hz. Run MantisTests in Unity Play Mode after generating the scene for the first counter and R. Play all phases manually to check pursuit, blade timing, eye visibility and camera clearance. A separate story handoff and sound remain outstanding.

## Asset record P8-MANTIS-01

January 2, 2027. ASTRA with ChatGPT/Codex for Flyboyz. Original deterministic prototype v1 for Unity 6000.7.1f1. Editor/Build/MantisScene.cs reuses Bootstrap, the existing defense animator and Atlas's P3-JANUARY-01 survey at identity. Runtime/MantisEncounter.cs uses primitive cubes and spheres, procedural blade rotations, property block colors and the default GUI skin. No random seed, external art, sound or third-party models. Rebuild locally. The generated scene stays out of source control. Disclose AI assistance. Appearance and release review pending.
