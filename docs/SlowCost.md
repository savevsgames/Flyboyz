# Slow time after the heavy cost · ASTRA

**Low taps still beat all three partners untouched in all six trials.** Each aimed punch does two damage against four health. The second hit drops the partner before pressure can force a reply. Aim adds one damage, the warning leaves low open, and no light tap pays the 20% heavy cost. These wins had 51–58% stamina left.

Run `dotnet run --project Tests/SlowCost -c Release -p:NuGetAudit=false` on the #145 integration at ba556bf. Each row covers 30, 60 and 144 Hz with 0.15 and 0.40 seconds to reacquire between opponents. Times run to victory or pilot defeat.

| Rule and inputs | Seconds | Hits taken | Untouched wins |
| --- | ---: | ---: | ---: |
| Normal light taps | 6.20–7.10 | 3 | 0/6 |
| Fly Time, aimed low taps | 2.15–2.57 | 0 | 6/6 |
| Fly Time, low charge attempts | 11.07–13.93 | 1–4 | 0/6 |
| Proposed cover, repeat low | 8.95–12.10 | 2–3 | 0/6 |
| Proposed cover, change aim after a hit | 2.77–3.13 | 0 | 6/6 |

**One proposal for a Unity trial.** After an aimed hit, let that partner cover the last zone hit for one enemy second. Show that zone with the existing guard cross. The last two rows apply the rule only inside the experiment. The final row selects high after a landed low and low otherwise. Already queued strikes keep their aim. This rewards reading the guard while preserving a strong Fly Time.

**Method.** Start locked on the first of three 4-HP partners in the open ring from PressureChecks. Use unarmed attacks, no boost, ranks, guard, dodge or parry. Tap every 0.18 s or hold for 0.24 s every 0.90 s. Hold Fly Time while locked for all but the plain trial. Use the real strike queue, charge payment, fallback, focus drain, enemy clock, approach, warning, pressure, recovery and health rules. A failed charge stays light. The four-hit pilot with recovery lost two charged trials after two KOs.

**Limits.** This is a deterministic timing model. It assumes clean sight, level strikes and accurate retargeting. It approximates movement at frame rate, includes direct throw displacement and knockdown, and omits body collisions, secondary throw victims, camera input and scene geometry. It does not reproduce the earlier Unity stopwatch run. Recheck all three live strategies in Unity before tuning.
