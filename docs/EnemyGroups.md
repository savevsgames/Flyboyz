# P8 · Mosquito Banditos

Opt in after the pilot, its input driver and room are ready. This example runs two waves in an empty room around the pilot. Bootstrap stays unchanged.

```csharp
var fight = pilot.gameObject.AddComponent<BanditoEncounter>();
var at = pilot.transform.position;
var anchors = new[] {
    at + new Vector3(-6, 1, 10), at + new Vector3(6, 1, 10),
    at + new Vector3(0, 4, 12), at + new Vector3(0, -2, 12)
};
fight.FightCleared += OnFightCleared;
fight.Begin(new Bounds(at, Vector3.one * 40), anchors, 2, 3);
```

Use one component per pilot. Supply world-space open bounds and static spawn positions at least 2.5 units apart. Include one more position than the largest wave so the pilot can occupy any one. Provide clear flight paths between spawns and combat space. The ring checks walls and other enemies during movement and has no route search around closed partitions. Keep unrelated targetables away from the fight. The ordinary lock still sees them.

- The pilot's enabled SparringDefense with pressure on owns one AttackWindow. EnemyGroup reserves the lead for a healthy fighter, sends the next around to the rear of the pilot's view heading and keeps the rest orbiting. Damaged actors yield their turn and withdraw after stagger until the retreat timer expires. Tune retreat seconds on BanditoEncounter and speed and radius on SparringDefense. Both use enemy time.
- Wave is one-based. Remaining includes the incoming fighters if the pilot has yet to enter. A knockout immediately removes the target. LateUpdate waits for the last thrown body to land, then starts the next wave or restores the prior arena and raises FightCleared once. Cleared stays true until StopFight, disable or a new Begin.
- A pilot pose reset during combat retries wave one. Use StopFight when abandoning a room. A pose reset after completion leaves the fight cleared.

Run `dotnet run --project Tests/EnemyGroup -c Release` and `dotnet run --project Tests/Targeting -c Release`. In Unity run BanditosRetryAndClearOnce and existing SparringRing tests. The new fixture injects kicks at the hit boundary to test the wave lifecycle. Also manually check focus, guard cues, appearance, attack handoff, corner movement and clear from real inputs. Unity checks are pending. Asset P8-BANDITO-01.
