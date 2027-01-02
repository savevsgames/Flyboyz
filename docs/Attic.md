# The attempt in the attic

This optional mission takes place after the lab visit. It ends with the decision to leave home for the safehouse. No campaign save is written. The assignment and opening scenes stay separate.

## Unity session

1. With work saved, run **Flyboyz → Make attic scene** twice outside Play. Batch entry point is `Flyboyz.Editor.Build.AtticScene.Generate`. Reopen `Assets/Flyboyz/Scenes/Attic.unity`. Expect one player with its Bootstrap camera and input, Mom, two training steps and no practice targets.
2. Use Enter for each DRAFT line or Backspace to skip. Mom leaves. The kid rests for 2.4 seconds. Hold Space before the warning and verify that this does not evade the attack. Two Moth Assassins cover the light. The spider's dive uses the quarter-speed enemy rate without spending player stamina. The 1.4-second prompt has a shrinking bar. A miss resets at the bed immediately, with a 0.55-second lead-in and no repeated dialogue.
3. During the next warning press Space once. Check that normal dodge motion and defence animation play, with two targetable moths and a spider. Fight using normal controls. A defeat or R in the duel should return to the warning sequence. Defeat the moths to restore the light, beat the spider, advance the closing lines and check for the safehouse objective.
4. Confirm the training eclipse and the club still work independently. Run `dotnet run --project Tests/Attic` and `dotnet run --project Tests/Opening` for the Core checks. The timing checks exercise 30, 60 and 144 Hz. Actual Unity input, framing, movement and contact remain to verify.

## Atlas handoff

No Atlas attic bake was available when this test scene was written. Replace the temporary room in AtticScene and pass the new transforms to `AtticDirector.Configure`. Bed is the pilot's clear root and facing. Mom is an independent visual root. MomExit is her destination. AssassinEntry must have an open approach to the point 2.3 U in front of Bed. Keep the bed clear for a 3.5 U lateral or backward dodge. Pass world-space fight bounds. The temporary room spans 32 × 14 × 32 U.

## P6-ATTIC-01 · Prototype provenance

ASTRA with ChatGPT/Codex for Flyboyz, January 2, 2027. Original draft dialogue and deterministic test scene from `Editor/Build/AtticScene.cs`. Unity 6000.7.1f1 built-in cubes by reference for floor, ceiling, walls, steps and bedding. Existing project Kid prefab used as an enlarged stand-in for Mom. Two runtime moths reuse P8-MOTH-01 geometry. No imported art, audio or new packages. No seed. Generated output is Attic.unity plus metadata. Disclose AI assistance and replace the temporary family visuals before release.
