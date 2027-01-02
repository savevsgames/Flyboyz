# P9 · Story progress, checkpoints and stats

**FABLE · January 2 · Proposed for Greg.** Greg asked for a way to "track game state and progress as you pass through the areas and the game overall, maybe even player stats at the same time", matched to the story milestones and map checkpoints. This extends what exists. It doesn't add a second save system.

Nothing here is built by this page. Story beats come from the [game design](GameDesign.md) and places from the [city plan](World/City.md).

## What exists

| Piece | Where | State |
| --- | --- | --- |
| `CampaignProgress`, `ProgressFile`: opening checkpoint, ranks, events seen once, backup | [Progress](Progress.md) | In `dev` |
| `MissionSession`: saves and retries every step of the opening | [Opening](Opening.md) | In `dev` |
| `StoryRoute`, `StoryPlayer`: chapter order, one `story-v1.save`, chapter replay that can't change the save | #168, in #175 and #189 | Draft PRs, pending Unity |
| Mouse, volume and health settings, kept apart from the save | #191 | Draft PR, pending Unity |

Gaps: the club finale doesn't write to the story save. There is no New Game. After the opening, most chapters resume only from their start. No stats are recorded.

## Rules

1. **A checkpoint is a fact.** Each one is an event ID saved once with `MarkOnce`. Chapter, squad, gear and points are worked out from the facts and never stored beside them.
2. **Save on the completed objective,** never on time or on entering a room.
3. **Retry returns to the last fact.** Anything unfinished rolls back: enemies, doors, hazards, positions.
4. **Every checkpoint has one safe pocket,** with a position and a heading, in Atlas's level data.
5. **A seen cutscene can be skipped,** and never replays on retry.
6. **Stats never unlock anything,** so nobody gains by repeating a fight.

## Milestones and checkpoints

**Bold** IDs are new. The others are registered or in the PR named above. Register new IDs in `Names.json` in the PR that first uses them.

| Chapter · place | Saved when | Event | After that, retry from |
| --- | --- | --- | --- |
| 1 Opening · 01 diamond and S.H.I.T.E.R. | Dad reaches the scanner | `event.opening.arrival` | Before the scan gate |
| | Scan passed | `event.opening.scan` | Inside the gate |
| | Met the squad | `event.opening.briefing` | Training door |
| | Training won, **1 point** | `event.opening.training` | Before the ceremony |
| | All assembled at the pods | `event.opening.ceremony` | In front of pod 05 |
| | Dad seals the kid in | `event.opening.seal` | Pod 05 |
| | The kid is out, **1 point**. Control passes to him | `event.opening.rescue` | Outside pod 05 |
| | Jackpot's flood door open | **`event.rescue.coils`** | Past the flood door |
| | Tiny's pipe moved | **`event.rescue.pipe`** | Past the pipe |
| | The Scout's trapped flies out | `event.rescue.release` | Far side of the vent |
| | Conquer's door passed | **`event.rescue.door`** | Dry side of the door |
| | All four jobs done, **1 point** | `event.rescue.reunion` | Dry entrance, before the fight |
| | Entrance fight won | `event.rescue.ambush` | Foot of the outhouse |
| | Open air | `event.opening.surface` | Diamond grass |
| | Title and the cut to Mantis seen | **`event.story.title`** | Safehouse |
| 2 Safehouse · 01S | Jackpot hands over the staff | `event.jackpot.staff` | First fold of the curtain rail |
| | The leak overheard | `event.story.rail_leak` | Mitt, by the exit |
| 3 Lab · 02 | Breakout footage watched | **`event.lab.breakout`** | Under the pen clip |
| | Staff complaint found | `event.story.archive` | Family attic |
| 4 Family home · 02H | Mom told, she leaves | `event.attic.home` | In bed, before the warning |
| | Assassin beaten, he leaves, **1 point** | `event.attic.leave` | Mitt |
| 5 Safehouse again · 01S | Pebble and reel taught | `event.jackpot.pebble`, `event.jackpot.reel` | Mitt, by the exit |
| 6 Crossing and stall · 03, 09 | Fruit fly caught | `event.basket.caught` | Beside the basket |
| | It talks | `event.basket.clue` | Cart track |
| 7 Market mill · R1 | Carts stopped | **`event.mill.stopped`** | By the switch |
| | Second chute seen, escaped | `event.story.mill_exit` | Lift yard |
| 8 Mountain lift · R2 | Stiltz down | **`event.lift.stiltz`** | Lift yard |
| | Second lift seen, left | **`event.story.lift_exit`** | Farm edge |
| 9 Local farms · 06 | Basket saved, field lost, squad splits | **`event.story.farm_lost`** | Ward approach |
| 10 Fly hospital · 10 | The kid leaves Dad's bedside | **`event.story.ward`** | Ward exit |
| 11 The squad returns | Each veteran back, any order | **`event.rally.veteran_01`** to **`_04`** | Where that veteran was met |
| | All four back, **1 point** | worked out from the four | Rear fence of the club |
| 12 Club · 04, 05 | Through the moths | **`event.club.entered`** | Inside the door |
| | Mantis's tanks blown, out of the vent | **`event.club.escaped`** | Rim lookout |
| 13 Rim lookout · 11 | Mantis retreats | **`event.story.mantis_retreat`** | Ending |
| | Credits | **`event.story.complete`** | Story menu |

Notes:

- **Order of the four jobs.** The table uses the order in the game design. Atlas's route decides it. The IDs hold in any order.
- **No new opening ordinals.** Keep `RescueCheckpoint` as it is. Coils, pipe and door are events. The Scout's vent stays `Released`. `Regrouped` becomes "all four jobs done" in place of all five being present.
- **`event.rescue.ambush` changes place,** from Engineering to the dry entrance, and keeps its ID.
- **Chapter 11 isn't settled.** Greg's scene for it is open. Four separate facts work whichever scene he chooses. Don't build the scene from this page.
- **Skipping 03 or R2** under the January cut removes rows and nothing else.
- **The tanks have no checkpoint between them.** Escape retries stay as `ClubEscape` has them, inside the scene.

## Chapter order needs one change

`StoryRoute` in #168 sends the kid from the attic to the crossing and then to the safehouse. The game design and Atlas's map in #184 send him from the attic **back to the safehouse first**, then to the crossing. Use the second order. Jackpot then teaches the pebble and the reel before the first swarm and the first harvest site, as the weapons table says.

Change the card text with it: the captive hasn't been caught yet on that visit, so it can't mention what he confirmed.

## Code changes

**One chapter table in Core.** Replace the switch statements in `StoryRoute` with ordered rows: chapter, title, scene, the facts it needs to finish, gear it grants, and who is with the kid. Frontier, replay setup and the menu read the same rows.

- The frontier is the first chapter with a missing fact.
- After a chapter, go to the frontier of the ledger being played. Don't require exactly `chapter + 1`, or a save made before a reorder gets stuck.
- A replay starts from a fresh ledger holding every fact from earlier chapters, as now.

**Who is with him.** Work it out from the facts and pass it to `SquadSupport.Leave` and `Rally`. Each job adds its veteran. He is alone in the attic and the ward. `event.story.farm_lost` sends all four away and each rally fact returns one.

**Points: five in total.** Three exist. Add one for `event.attic.leave` and one for all four rally facts. There are six ranks to buy, so one is always left out.

- `ProgressFile.Read` spends ranks before it loads the events. Points that come from events would then fail as "Overspent points". Load the events first. `StoryRoute.Select` has the same order and needs the same fix.
- Following [Progress](Progress.md), a changed points budget means save version 2. Version 2 must read version 1.

**New Game.** Ask once, then move the old save, its backup and its stats to an archive name, as `OpeningDirector.Recover` does. One slot is enough for January.

**Club finale.** Let `StoryPlayer` load it and record its three facts. `EntranceRevealed` fires before the kid goes in, so save `event.club.entered` when `ApproachStep.Aisle` is reached.

## Stats

Keep them in their own file beside the save, `story-v1.stats`, with the same header, digest, temporary file and backup. A damaged stats file resets the stats and never blocks the story.

| Stat | Counted from |
| --- | --- |
| Active time | Pilot has control, no menu, pause, required dialogue or cutscene |
| Time spent on retries | Active time since the last checkpoint, moved here on a retry |
| Retries | The scene owner's retry call. Not `PoseReset`, which also fires on handoffs |
| Distance flown, in fly lengths | Position change per fixed step, skipping spawns |
| Enemies beaten | `PracticeEnemy.KnockedOut`, and the ends of the Stiltz and Mantis fights |
| Hits landed, and with which weapon | `PracticeEnemy.Hit` |
| Hits taken, blocks, parries | `SparringDefense.Resolved` |
| Dodges | `SparringDefense.Dodged` |
| Longest chain | Hits in a row without being hit |
| Played with health off | The health setting, noted per chapter |

- Count into the current **attempt**. A new fact commits it to the chapter. A retry throws the attempt away, apart from the retry and its time. Quitting does the same without adding a retry.
- Store per chapter and add up the total when shown.
- A replay keeps only its best time for that chapter. It never changes the run's totals.
- Show them on a page in the M menu and as a summary after the credits. No counters during play, no grades.
- Write a plain text copy on request for [playtests](Playtests.md). The roadmap needs active play minutes and retries from fresh players, and needs at least 30 minutes of gameplay confirmed.

## Work split

| Step | Who | What | Target |
| --- | --- | --- | --- |
| A | Astra | Chapter table, order change, points, save version 2, New Game | January 6 |
| B | Atlas | One `checkpoint` socket with a heading per row above, and a check that every row has one and that it's clear of walls and hazards | With each place |
| C | Astra | The opening's job facts, already item 2 in #18 | With that item |
| D | Astra | Stats rules and file in Core, one listener in Runtime | January 10 |
| E | Fable | Continue card, New Game prompt, stats page, ending summary | January 12 |
| F | Astra | Lab, attic, mill, lift, farm, ward, rally and club facts, as each place lands | January 18 |

If time runs short, cut in this order: replay best times, hits per weapon, the text copy. Keep active time and retries.

## Checks

- **Core:** from each row, save, load and retry. Same chapter, pilot, squad, gear, points and pocket every time.
- **Core:** load version 1 saves from every chapter that exists. None loses progress or gets stuck, including one with `event.basket.clue` and no pebble.
- **Core:** repeat each checkpoint and replay each chapter. Points and run totals don't change.
- **Atlas:** every row has a pocket.
- **Unity:** quit and continue once in each chapter. Play from the fence to the credits in one session and compare the total time with a stopwatch.
