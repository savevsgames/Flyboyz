# R1 · Stop the line

An isolated trial built over [Atlas's mill](World/MillStudy.md). All lines in this trial are DRAFT. The ants run the mill. Mantis’s fruit flies are stealing their grain. Both guards use the same fruit fly body, with different reel strengths. Conquer wants the carts stopped. The kid succeeds, then sees the second chute still feeding the supply line. Escaping counts as finishing the mission. The plan has failed.

## Play in Unity

1. Run **Flyboyz → Make market mill scene**. It builds MarketMill.unity from Bootstrap and the #143 survey. Run twice and check the scene still has a single PlayerRoot and one mill. It leaves the campaign and build settings alone.
2. Run **SwitchRaisesAlarmAndRetryReturnsToEntry** in PlayMode. Check the game view at 1920 × 1080. The first marker points to the red switch. Use the left side of the brass screen to avoid notice or linger in front of the guard for a warning. Test a noisy boost too.
3. Hover near the red switch and press E. It calls the mill guard. Defend within 6 U for five seconds. Leaving range or losing sight of the switch pauses progress and an incoming hit costs one second. Watch the middle trolley divert and the line stop. Use 2 for the staff, 3 for the pebble or 1 for fists. Select 4 and left click on the first guard to snare him and drag him down. Try the same on the stronger yard guard and he can tow the kid. Click again toward a wall to hook the other end and reload. The handle and ring are flight landmarks. R and defeat reset the whole trial.
4. Follow the marker west above the rail. Fly above the handle. Fly over the funnel, then face the amber stream. A look away or through a solid must not trigger the line. The amber loads continue to fall even with every cart stopped.
5. Fly under the overhead ring. Dive to the blue side of the yard for cover or take the red route and challenge the second guard. Clear the end of the screen before turning right. Exit through the high gate. Check the DRAFT retreat line and replay with R.

This standalone trial uses an in-memory loadout with all three Jackpot lessons. It consumes the standard Gameplay actions through FlightInputDriver while play is active. Connecting the next story scene to MarketMill.Escaped and choosing campaign checkpoints remain separate decisions.

## Cloud checks

Run `python Tests/World/check_mill.py` and `dotnet run --project Tests/MarketMill -c Release -p:NuGetAudit=false`. The console fixture reads the survey, compares cover and direct sight at both guards, checks the alarm and hit penalty, unlocks the gear, tests the reel against both guard weights, traverses the high route and both yard lanes, checks the sight requirement and crosses the exit at three frame rates. It uses Core rules and sampled boxes. Unity still needs to verify the camera, collision with moving carts, combat feel and the PlayMode test.

## Asset record P8-MILL-01

January 2, 2027 · ASTRA with ChatGPT/Codex. Project prototype using Unity 6000.7.1f1. Original integration and DRAFT writing. MarketMillScene.cs v1 in Unity/Assets/Flyboyz/Editor/Build reuses the Bootstrap pilot, lighting, controls and camera, the P3-MILL-01 survey and the project's SparringPartner prefab as two temporary guards. Output is Assets/Flyboyz/Scenes/MarketMill.unity and the existing MillSurvey generator outputs. Runtime/MarketMill.cs moves the three surveyed carts and lever, adds five collider-free 2 × 1 × 1.5 built-in cubes with Atlas's existing amber material at the bypass, and uses the default GUI skin. Gear uses P2-GEAR-01. Deterministic geometry, no seed or imported material. Disclose AI assistance. Appearance and release review pending.
