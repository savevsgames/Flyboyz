# P5 · Optional veteran support

After the rescue, add `SquadSupport` to the pilot with `SparringDefense`. Call `Begin(team)` with four independent visual roots in pod order. This configures the pilot's existing SquadFollow. Do not bind it during a scripted hold or the five-person rescue. No scene enables this automatically.

Use `Leave(who)` for a missing veteran, `Rally(who)` when the kid brings that veteran back, and `Fight(who, target)` to give an order. Retry cancels orders and timers while retaining the roster. Disabling support hands all four roots back to normal follow. Use the `Acted` event and `Marked` for presentation. No new buttons, art or equipment assets.

| Actor | Veteran enum | Prototype rule |
| --- | --- | --- |
| actor.veteran_01 | Second | Commander Conquer marks one target and calls the present squad to attack it. |
| actor.veteran_02 | Tiny | Lt. Tiny holds an enemy and can take a nearby hit every three seconds. This registers as a block before the pilot takes damage. |
| actor.veteran_03 | Jackpot | A ranged gadget traps one enemy, stopping movement and warnings. |
| actor.veteran_04 | Scout | The Scout approaches unseen and must reach the rear cone to kick. She is exposed during recovery. |

World geometry blocks actions. SquadFormation still handles movement and clearance. `ScoutConcealed` supplies visibility to perception code. Cooldowns and ranges live in SquadRoles. Run `dotnet run --project Tests/SquadRoles` and `dotnet run --project Tests/Squad`. In Unity, call Fight on Second, verify the others converge, send Tiny away and verify the next unguarded hit counts. Test wall cover and a pose reset. These runtime checks are pending.
