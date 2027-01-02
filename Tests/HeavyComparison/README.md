# Practice combat comparison

Run from the repository root with the .NET 10 SDK.

```bash
dotnet run --project Tests/HeavyComparison -c Release -p:NuGetAudit=false
```

To repeat the baseline with the same harness and layout, extract the old Core to a temporary directory.

```bash
scratch=$(mktemp -d)
git archive 53950690d16695f810a17f1a5ec685c679017bd8 Unity/Assets/Flyboyz/Core | tar -x -C "$scratch"
dotnet run --project Tests/HeavyComparison -c Release -p:NuGetAudit=false -p:CoreDir="$scratch/Unity/Assets/Flyboyz/Core"
```

## Recorded results

Each cell gives seconds from entry through last damaging contact / hits. A staff swing that hits three actors counts as three hits. The console also prints swings, paid heavy attacks and automatic light fallbacks. Before uses 5395069. After uses cost 1/3, bonus 2, refill lockout 1.5 s, pebble bonus 0, recovery 0.55 s and sweep 1.25 U.

| Fight | Light before → after | Heavy before → after | Staff before → after | Pebble before → after |
|---|---|---|---|---|
| F2 partners | 3.68 / 9 → 3.68 / 9 | 8.50 / 11 → 4.57 / 7 | 4.62 / 9 → 4.62 / 9 | 3.67 / 6 → 10.05 / 12 |
| F3 swarm | 4.50 / 12 → 4.50 / 12 | 11.05 / 16 → 6.63 / 12 | 4.65 / 15 → 4.65 / 15 | 3.67 / 12 → 13.58 / 16 |
| F4 moths | 6.98 / 18 → 6.98 / 18 | 14.12 / 22 → 8.15 / 15 | 2.43 / 18 → 2.43 / 18 | 1.55 / 12 → 21.20 / 24 |
| F5 Banditos | 3.70 / 9 → 3.70 / 9 | 8.82 / 12 → 4.58 / 7 | 1.88 / 9 → 1.88 / 9 | 3.67 / 6 → 10.05 / 12 |

## What this measures

This deterministic 60 Hz Core simulation isolates weapon throughput on the practice formations. It cannot reproduce Unity fight durations. Compare changes within the table only.

- Entry and partner positions come from TrainingLayout.json. F3 uses the first 12 FruitSwarm anchors with per-slot health. F4 uses six rotated MothEclipse slots, with continuous focus and stamina drain until reveal. F5 takes the first three Bandito spawns from PracticeMenu. No lock after reveal, so no veteran attacks. Targets keep their spawn positions and have open guards. Target radii are 0.3 U for partners and 0.75 U for procedural actors.
- The pilot closes on the nearest live target at Precise cruise speed, moving during recovery. Melee stops at 1.5 U and pebble at maximum reach. Clear sight, level attack animation, instant turns and no assisted dash. Staff sweeps around the pilot and pebble around the target using WeaponRow.Sweeps.
- StrikeChain, StrikeButton and StrikeSequence run the actual attack cadence. Heavy holds until the charge commits then releases immediately. Every declined charge stays light. FlightStamina handles spend and recovery. The compatibility adapter reads the optional Core bonus and lockout and calls the matching TrySpend signature. PracticeHealth applies punch, kick and bonus damage. No strength upgrade.
- No Unity physics, enemy movement, knockback, knockdown, guarding, player damage or time waiting for bodies to land. Staff benefits from stationary clusters. The new pebble is slower on all four layouts. Its ability to hit from safety and the heavy's crowd control still need moving opponents in Unity to evaluate.
