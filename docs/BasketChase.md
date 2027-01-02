# Captured fruit fly · prototype

The story places this encounter at the household crossing after the safehouse and lab archive. For a test before that scene exists, the default loop uses the grass rows by the surface reunion. The final question supplies a lead on the resources reaching the club. All seven lines are drafts.

OpeningDirector now launches the prototype on the first active frame at the surface, including on reload.

**Integration.** Attach `BasketChase` to the pilot. Once `run.Finished` is true, call `chase.Begin(run)` with the existing MissionSession on fresh entry and load. For a different location pass a world-space waypoint array on first launch. Start at the first point, finish 0.75 units above a flat surface, and keep the return leg clear. The scene owner renders `chase.Objective` and guides to `chase.Target`. Forward `chase.Tick(interact.WasPressedThisFrame())` once per active frame, including the first frame after dialogue ends. Keep normal dialogue advance and skip handling. `run.Retry()` restores the chase, then `chase.Refresh()` snaps the visuals. Use `chase.Complete` to move on.

**Unity check.** Approach within 7 U to start the chase. Let the 2.5-second basket window pass once, then stay within 6 U and press E on the next lap. Watch the basket drop. Press E again to question the captive. Advance with Enter and retry halfway. The basket should stay down and the interview should restart on interaction. Backspace skips the conversation and still records the clue. Reload to verify it stays complete. No separate save file is used. The captive is a noncombatant and the basket is visual only.

**Cloud checks.** Run `dotnet run --project Tests/Basket`, `Tests/MissionSession` and `Tests/Opening` in turn. The basket test samples both laps against Park.json, checks range, line of sight, the three draft questions and save recovery. Unity integration remains to verify.

**P6-BASKET-01.** ASTRA with ChatGPT/Codex for Flyboyz, January 2, 2027. Prototype. Original runtime geometry in `Unity/Assets/Flyboyz/Runtime/BasketChase.cs`, with Unity 6000.7.1f1 sphere and cube meshes by reference. Fruit Fly uses five tinted spheres for body, eyes and wings. Berry Basket uses four slatted sides and five crossbars. Deterministic, no seed or asset files. Uses the existing Atlas P3-PARK-01 layout for testing. No external art, text, audio or dependencies. Disclose AI assistance and check final visuals before release.
