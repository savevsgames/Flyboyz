# Three practice setups in one gym

ATLAS · January 2 · Placement proposal for Astra. The existing 52 × 22 × 32 standalone training room fits all three separately. No extra room. Use PracticeSurvey.json in Editor/Generation with TrainingLayout at identity. XYZ actor roots are prefab positions. Its reference is the existing entry (0,−14,302). Do not apply these coordinates to the headquarters version. Replace the three default targets for each trial and reset between choices.

- **Swarm** faces down the screen lane. Twelve roots sit inside a clear 14 × 3 × 14 box around (0,−14,320). A 12 U approach to centre takes 0.6 s at cruise. Hold at the first mark to see the formation.
- **Moths** reverse the view from midfield toward the actual 12 × 12 entry. Six moths at Z 314 screen the opening plane at Z 302 in the #142 yaw 180 slot order. Place the curtain centre at (0,−14,314) and the pilot at (0,−14,318) looking −Z. For each Y in −15.25 then −12.75 use X +2.5, 0, −2.5. Break up and down, clearing the centre. These are proposed positions, not the current F4 reset, which uses the entry spawn and centres the curtain in the room.

  At the old Z 306 plane the door projects to 9 × 9 U. Astra’s two 1.31 × 2.56 wings at ±0.62 give a contiguous 7.55 × 5.06 U mask across three columns and two rows. The old placement leaks. At Z 314 the projected opening is 3 × 3 from the mark, 4.8 × 4.8 from 4 U directly behind it. Both fit. A raised or offset chase camera can expose a margin. Verify live framing and the reveal in Unity.
- **Squad** starts the pilot over the last gold bar. Four flank slots stay clear of the forward camera axis. The opposing line has 7 U gaps to chain across.

Python 3.12 from repository root, run python Tests/World/check_practice.py --write then without --write. Tests use the baked solids, adult clearance, actor spacing, swarm volume and release paths. Check camera, perceived coverage and combat in Unity. No actor, effect, art or rule changes. Original placement data by ATLAS with ChatGPT/Codex.
