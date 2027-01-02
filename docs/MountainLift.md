# R2 · Stiltz at the lift

Generate Bootstrap, then use **Flyboyz → Make mountain lift scene**. Open MountainLift and play. This standalone prototype uses the six footprint sockets in Atlas's LiftStudy, without changing the F8 training walker or writing a campaign save.

In Story, dropping Stiltz to zero health records `event.lift.stiltz`. Reload or retry at the yard to see the second team leave. Stiltz stays beaten, so take the east lane and exit to finish the chapter. Launching the standalone trial still resets the entire fight.

1. Fly straight ahead from the entry at height 8 to the first cyan stud. Slot 4 is equipped. Click the yellow latch between his front legs. It is 14 U away here. After the line attaches, right-click the centre to lock on and strafe in either direction. The reel plays out freely.
2. Fly three complete laps at radius 16–30 and height 4–16. The cyan studs trace radius 22. Turning back, cutting through the feet or leaving the band costs the wrap. Click again to release. The amber edge lets you fly out at radius 40 and drops the line.
3. The reel lets go on lap three. Reach the east stud and stay east while Stiltz falls. If you drift into the landing strip the fall waits for you to clear it again. Switch to fists with 1, fly up to the yellow catch on his head and attack. Heavy hits deal double damage for five enemy seconds. If he gets up, his wounds stay. Reel again from the south side.
4. Follow the marker into the east lane and then north to the exit. Watch the two independent sling teams beside the human lift. Four fruit flies carry each green flask. The first leaves during the fight. The second leaves at zero HP. Look back as you reach the turn. Stiltz gets up and runs west once you clear him. Retry resets both teams and Stiltz. The squad's loss is DRAFT. Escaped fires once at extraction. R restarts from the approach.

Run Tests/Lift, Tests/LegWrap and Tests/World/check_lift.py. In Unity run MountainLiftTests after generation. Capture the two-coil approach, fall from the east stud and the clear exit. Check camera tracking, boost turns, the five-second attack window and retry manually. The legs and fallen body are visual stand-ins. The game checks the swept exclusion disk during laps and stages the fall away from the player. No solid actor colliders or perimeter walls are added.

**P5-LIFT-STILTZ-01 · ASTRA · January 2, 2027.** Original temporary Stiltz model, stride, fall, cyan reel coils and yellow latch made in MountainLift.cs from Unity primitives and the project's survey palette using ChatGPT/Codex. Reuses Atlas's P3-LIFT-01 study, existing fly paper and pilot. No external content, new dependencies or audio. Disclose AI assistance and review before release.
