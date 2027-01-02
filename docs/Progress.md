# P9 · Campaign progress

Proposed next step for the whole story, with checkpoints and stats: [story progress](StoryProgress.md).

Use one `CampaignProgress` per local slot. The first pass grants one point for finishing training (Ceremony), one when the squad frees the kid (Rescued), and one for regrouping (Regrouped). The total comes from the furthest safe mission state. Retries cannot farm points. A rank costs one point. The provisional effect per rank is 10% of the base value, up to two ranks each.

| Talent | Apply once to the base value |
| --- | --- |
| Stealth | Multiply detection range by `DetectionScale` |
| Strength | Multiply hit impact by `ImpactScale` |
| Toughness | Multiply maximum health by `HealthScale` |

Keep basic and story-required controls available regardless of rank. Record a taught move as a permanent lesson event with `MarkOnce(id)`. Query `HasSeen(id)` to restore it. Spending points changes only the three multipliers. The mission supplies authored IDs and decides when to teach moves.

## Integration

1. Use `ProgressFile.Load(path)` from an existing writable local directory. With neither file present this gives a fresh arrival. Restore the opening script from `OpeningStep` and the consumed events. For example, during Training, use `MarkOnce("event.opening.briefing")` when the briefing finishes to resume after it.
2. Call `Advance((int)step, rescue.Checkpoint)` after each safe transition. A false result means the pair was inconsistent or would rewind progress. Steps 0–3 use BeforeSeal, 4 uses Protected, 5 uses Rescued through Regrouped. Restore `new RescueMission(progress.Checkpoint)` for the actor, door, water, squad and safe pocket. Transient actions roll back on retry.
3. Use `Spend(Talent.Strength)` or another talent and check the result. Save after successful purchases and committed story changes with `ProgressFile.Save(path, progress)`. Serialize writes through one owner. Keep the live state for retry if storage fails.

Version 1 stores a header, SHA-256 damage check, five digits (step, checkpoint, stealth, strength, toughness) and up to 256 sorted unique event IDs, one per line. IDs allow lowercase ASCII letters, digits, underscores and dots, up to 96 characters. The read limit is 32 KiB. Change the version and provide migration before changing saved ordinals, point budgets or layout.

Writes use a sibling temporary file and local filesystem replacement. A missing or damaged primary can recover from its previous `.bak` snapshot. A corrupt slot without a valid backup raises `InvalidDataException`. An unsupported version raises `NotSupportedException`. Surface these errors and storage failures without silently starting over. No Unity startup hook, UI, live stat consumption or assets are included here.

Run `dotnet run --project Tests/Progress -c Release`. Unity and packaged filesystem checks are pending.
