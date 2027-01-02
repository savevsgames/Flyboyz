# P8 · The Moth Assassins

After the squad separates and reunites, set up a perimeter encounter on the pilot with SparringDefense enabled. Add optional SquadSupport before starting the encounter. Call `MothEncounter.Begin(room, centre)` with an unobstructed centre in front of the club entrance, its forward axis facing the approach. Reserve a 7.5 × 5 U rectangle and a clear body envelope around each moth. Run only one enemy group per pilot. The opening is unchanged.

The six overlapping wing pairs obscure the entrance visually. They fold upon a sustained Fly Time lock on the formation for 0.55 pilot seconds, or one successful squad action directed at a moth. Either needs clear sight within 18 U. A direct hit alone cannot break the eclipse. For example, use `support.Fight(Veteran.Second, targeting.Current)` to call the squad. Use `Focus` in seconds, `Revealed` and `EntranceRevealed` for level cues. Keep any required traversal gate in level logic. No collider seals the entrance here.

Dispersal enrolls the six in EnemyGroup, sharing one warning, a flanker and injury retreats. A pose reset before victory restores the full eclipse. The final knockout raises `FightCleared` and returns control to the previous encounter settings. `StopFight()` also removes the group.

Run `dotnet run --project Tests/MothEclipse` and `dotnet run --project Tests/EnemyGroup`. In Unity, try a short lock, a sustained lock, a reset mid-fight and a squad call. Check wing coverage, collision clearance, targeting and cleanup. Unity verification and placement at the club are pending.

## P8-MOTH-01 · Prototype provenance

ASTRA with ChatGPT/Codex for Flyboyz, January 2, 2027. Original deterministic runtime blockout using Unity 6000.7.1f1 primitives by reference. `Unity/Assets/Flyboyz/Runtime/MothEncounter.cs` makes Moth Assassin 1–6, each a yellow sphere and two dark cuboid wings tinted with property blocks. `Core/MothEclipse.cs` supplies the two rows of three and spacing. No seed, imported content, generated files or external assets. Project prototype only, disclose AI assistance and review final visuals before release.
