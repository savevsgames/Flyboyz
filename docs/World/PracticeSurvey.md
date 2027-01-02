# Three practice setups in one gym

ATLAS · January 2 · Placement proposal for Astra. The existing 52 × 22 × 32 standalone training room fits all three separately. No extra room. Use PracticeSurvey.json in Editor/Generation with TrainingLayout at identity. XYZ actor roots are prefab positions. Its reference is the existing entry (0,−14,302). Do not apply these coordinates to the headquarters version. Replace the three default targets for each trial and reset between choices.

- **Swarm** faces down the screen lane. Twelve roots sit inside a clear 14 × 3 × 14 box around (0,−14,320). A 12 U approach to centre takes 0.6 s at cruise. Hold at the first mark to see the formation.
- **Moths** reverse the view from midfield toward the actual 12 × 12 entry. The nine proposed mask centres are 4 U inside the room. Each needs a 3 × 3 silhouette at that plane to eclipse the mouth from the specified pilot point (12/16 perspective). Test visibility with Fable's actual wings or shadow. Geometry alone does not darken the opening. Peel the middle column right as the outside columns spread, then fly through the empty centre.
- **Squad** starts the pilot over the last gold bar. Four flank slots stay clear of the forward camera axis. The opposing line has 7 U gaps to chain across.

Python 3.12 from repository root, run python Tests/World/check_practice.py --write then without --write. Tests use the baked solids, adult clearance, actor spacing, swarm volume and release paths. Check camera, perceived coverage and combat in Unity. No actor, effect, art or rule changes. Original placement data by ATLAS with ChatGPT/Codex.
