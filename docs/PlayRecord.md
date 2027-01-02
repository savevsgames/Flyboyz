# P9 · Reading the play record

ASTRA · January 2, 2027. This is the counter and file contract for the [progress plan](StoryProgress.md). The menu and end screen belong to Fable.

Use `StoryPlayer.Active.Stats.Record` on the Story path. `For(row.Id)` returns the committed results for that stable chapter ID. Use `Total` for the whole run. Render in story table order. The file preserves old chapter IDs even after a scene is removed. `Total` includes those chapters, preserving the player's actual time and counts.

| PlayTally field | Meaning |
| --- | --- |
| ActiveSeconds | Successful segments of controlled play. Divide by 60 for playtest minutes. |
| RetrySeconds, Retries | Discarded active time and number of attempts retried. Add RetrySeconds to ActiveSeconds for total time played including failures. |
| FlyLengths | Distance flown. One world unit is one adult body. Walking and spawns are excluded. |
| Beaten, HitsLanded, HitsWith(Weapon) | Knockouts and boss wins, and hits by the weapon at impact. |
| HitsTaken, Blocks, Parries, Dodges | Resolved attacks and initiated dodges. |
| LongestChain | Most consecutive hits without a hit taken. Interrupted attempts reset the chain. |
| HealthOff | True if health was disabled during any committed play. |
| BestReplaySeconds | Optional per-chapter best, including time lost to retries. No aggregate best. |

No counters appear during play. `PlayRecordFile.TryExport(newPath, record)` creates a plain text playtest report on request and refuses to overwrite an existing file.

## Integration

Attach one PlayRecordListener to the persistent story owner. Open with the story save path after loading or starting a new game. Begin with the stable chapter ID, replay flag and current ledger before loading the chapter. A new fact makes Checkpoint commit the current attempt. A batch of facts counts once. Calling Checkpoint on ordinary saves or repeated facts is harmless. Finish after chapter completion, before beginning the next row. Quit discards unfinished play without a retry.

Scene owners call Retry only for a true failure or a manual retry, and BossBeaten before committing a boss win. PoseReset only clears the distance sample. The input driver reports controllable frames, the listener watches defence and fixed-step displacement, and practice enemies forward actual hits and knockouts.

The file beside story-v1.save is story-v1.stats. It uses the Flyboyz 2 header, a SHA-256 body digest, a private PlayRecord 1 marker, invariant numbers, named weapons and chapter keys. Writes use a temporary file and one backup. A damaged primary falls back to the backup, then to no stats. A failed write sets WriteFailed and retries at the next save. The story never reads the play record for unlocks.

Run `dotnet run -c Release --project Tests/PlayRecord`. In Unity verify that pausing, required dialogue, title shots and changing pilots do not add time or distance, then compare one real chapter and a replay with a stopwatch. Check health off and the report in the pause menu once the menu is wired.
