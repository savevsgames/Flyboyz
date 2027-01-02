# P9 · Story progress, checkpoints and stats

**FABLE · January 2 · Greg approved this for building on January 2,** with three changes: six points "for now", stats in the menu when the game is paused and locked in combat, and scenes that can move. In his words, "anything we build should be able to shift around so we can have more scenes or take one out if needed later".

Story beats come from the [game design](GameDesign.md) and places from the [city plan](World/City.md). This extends the save system that exists. It doesn't add a second one.

## What exists

| Piece | Where | State |
| --- | --- | --- |
| `CampaignProgress`, `ProgressFile`: opening checkpoint, ranks, events seen once, backup | [Progress](Progress.md) | In `dev` |
| `MissionSession`: saves and retries every step of the opening | [Opening](Opening.md) | In `dev` |
| `StoryRoute`, `StoryPlayer`: chapter order, one `story-v1.save`, chapter replay that can't change the save | [Story](Story.md) | In `dev` |
| Mouse, volume and health settings, kept apart from the save | `PilotPreferences` | In `dev` |

Gaps: the club finale doesn't write to the story save. There is no New Game. After the opening, most chapters resume only from their start. No stats are recorded.

## Rules

1. **A checkpoint is a fact.** Each one is an event ID saved once with `MarkOnce`. Chapter, squad, gear and points are worked out from the facts and never stored beside them.
2. **Save on the completed objective,** never on time or on entering a room.
3. **Retry returns to the last fact.** Anything unfinished rolls back: enemies, doors, hazards, positions.
4. **Every checkpoint has one safe pocket,** with a position and a heading, in Atlas's level data.
5. **A seen cutscene can be skipped,** and never replays on retry.
6. **The play record never unlocks anything,** so nobody gains by repeating a fight.
7. **The order is data.** Adding, removing or moving a scene changes rows in one table, and no code elsewhere. See [moving scenes](#moving-scenes).

## Milestones and checkpoints

This is the order from Greg's story answers of January 2, 19:12 UTC, and he expects it to change again. **Bold** IDs are new, the others are registered. Register new IDs in `Names.json` in the PR that first uses them.

| Chapter · place | Saved when | Event | After that, retry from |
| --- | --- | --- | --- |
| 1 Opening · 01 diamond and S.H.I.T.E.R. | Dad reaches the scanner | `event.opening.arrival` | Before the scan gate |
| | Scan passed | `event.opening.scan` | Inside the gate |
| | Met the squad | `event.opening.briefing` | Training door |
| | Training won, **1 point** | `event.opening.training` | Before the ceremony |
| | All assembled at the pods | `event.opening.ceremony` | In front of pod 05 |
| | Dad seals the kid in | `event.opening.seal` | Pod 05 |
| | The kid is out, **1 point**. Control passes to him | `event.opening.rescue` | Outside pod 05 |
| | Jackpot's flood door open | `event.rescue.coils` | Past the flood door |
| | Tiny's pipe moved | `event.rescue.pipe` | Past the pipe |
| | The Scout's trapped flies out | `event.rescue.release` | Far side of the vent |
| | Conquer's door passed | `event.rescue.door` | Dry side of the door |
| | All four jobs done, **1 point** | `event.rescue.reunion` | Dry entrance, before the fight |
| | Entrance fight won | `event.rescue.ambush` | Foot of the outhouse |
| | Open air | `event.opening.surface` | Diamond grass |
| | Title and the cut to Mantis seen | **`event.story.title`** | Stump entrance |
| 2 I8 stump | News told, memorial for the General over | **`event.stump.news`** | Floor of the hall |
| | Jackpot hands over the staff | `event.jackpot.staff` | First fold of the curtain rail |
| | The leak overheard | `event.story.rail_leak` | Stump, by the exit |
| 3 Lab · 02 | Breakout footage watched | **`event.lab.breakout`** | Under the pen clip |
| | Staff complaint found | `event.story.archive` | Family attic |
| 4 Family home · 02H | Mom told, she leaves | `event.attic.home` | In bed, before the warning |
| | Moths and spiders beaten, he leaves, **1 point** | `event.attic.leave` | Stump entrance |
| 5 I8 stump again | The squad was attacked too, all alive, they thank him | **`event.stump.warned`** | Floor of the hall |
| | Pebble and reel taught | `event.jackpot.pebble`, `event.jackpot.reel` | Stump, by the exit |
| 6 Crossing and stall · 03, 09 | Fruit fly caught | `event.basket.caught` | Beside the basket |
| | It talks | `event.basket.clue` | Cart track |
| 7 Market mill · R1 | Carts stopped | **`event.mill.stopped`** | By the switch |
| | Second chute seen, escaped, **1 point** | `event.story.mill_exit` | Lift yard |
| 8 Mountain lift · R2 | Stiltz down | **`event.lift.stiltz`** | Lift yard |
| | Second team seen, left | **`event.story.lift_exit`** | Farm edge |
| 9 Local farms · 06 | Basket saved, field lost. The squad stays together | **`event.story.farm_lost`** | Approach to the stump |
| 10 The stump falls | He reaches the stump under the moths | **`event.stump.reached`** | Edge of the stump |
| | A few leaders out. Conquer gives up, the squad comes apart | **`event.stump.fallen`** | Ward approach |
| 11 Fly hospital · 10 | The kid leaves Dad's bedside | **`event.story.ward`** | Ward exit |
| 12 The squad returns | Each veteran back after a short talk | **`event.rally.veteran_01`** to **`_04`** | Where that veteran was met |
| | All four back, **1 point** | worked out from the four | Club front |
| 13 Club · 04 | Through the line and past the doormen | **`event.club.entered`** | Inside the door |
| | Mom and Dad's call heard, midway through the push | **`event.club.call`** | Lab entrance |
| 14 Longlegs's lab · 05 | Dr. Longlegs beaten | **`event.club.longlegs`** | In front of the tanks |
| | Tanks blown, out of the vent | **`event.club.escaped`** | Rim lookout |
| 15 Rim lookout · 11 | Mantis retreats | **`event.story.mantis_retreat`** | Ending |
| 16 Ending | The club burns, credits, last flash of Mantis | **`event.story.complete`** | Story menu |

Notes:

- **The stump replaces the catcher's mitt.** The mitt scenes stay playable until the stump exists. Event IDs don't change with the place.
- **The squad returns because he earned it.** Greg: "he earns their trust over time", and "when hes the first one to rush into danger" they are reminded of his dad. Chapter 12 is four short talks, which are Fable's proposal, and no new rescues.
- **Fable's reading:** the farms draw the squad away while the stump falls. The Mantis fight stays at the lookout, with the lab burning below, and the rest of the club burns in the ending.
- **The tanks have no checkpoint between them.** Escape retries stay as `ClubEscape` has them, inside the scene.

## Chapter order needs one change

`StoryRoute` sends the kid from the attic to the crossing and then to the safehouse. The game design and Atlas's map in #184 send him from the attic **back to the stump first**, then to the crossing. Use the second order. Jackpot then teaches the pebble and the reel before the first swarm and the first harvest site, as the weapons table says.

Change the card text with it: the captive hasn't been caught yet on that visit, so it can't mention what he confirmed.

## Code changes

### Moving scenes

**One table in Core replaces the `StoryChapter` enum and the switch statements in `StoryRoute`.** One row per scene:

| Field | Example |
| --- | --- |
| Stable ID | `chapter.mill` |
| Title and scene | Market mill, `MarketMill.unity` |
| Finished when | `event.story.mill_exit` |
| Checkpoints inside | `event.mill.stopped` |
| Gives | Gear, points, who joins or leaves |
| Kind | Playing, flashback, cutscene or ladybug cutscene |

The menu, Continue, replay, points, squad and stats all read these rows. Order is the order of the rows.

- **Number nothing.** No save, scene or test may use a chapter's position. Refer to it by ID.
- **Never rename or reuse an event ID,** even after its scene is gone. Old saves may hold it.
- **Continue goes to the first row that isn't finished.** After a scene, ask the same question again. Don't require the next row in line, or a save made before a reorder gets stuck.
- **Adding a scene behind a player's save** sends them through it once, then back to where they were.
- **Removing a scene** means moving what it gives to another row. Cloud checks fail if any gear is taught nowhere or any row refers to an unknown ID.
- **Ranks without enough points** are refunded and never make the save invalid. This can happen when a scene that gave a point is removed.
- **A scene knows only its own start and end.** It reports "finished" and never names the next scene, place or chapter.
- Dialogue that mentions an earlier scene belongs to the row order, so list it in the row's notes and check it when rows move.
- A replay starts from a fresh ledger holding every fact from the rows before it, as now.

**Who is with him.** Work it out from the facts and pass it to `SquadSupport.Leave` and `Rally`. Each job adds its veteran. He is alone in the attic and the ward. `event.stump.fallen` sends all four away and each rally fact returns one. `event.story.farm_lost` sends nobody away.

**Points: six for now.** Three exist. Add one each for `event.attic.leave`, `event.story.mill_exit` and all four rally facts. Which rows give points is data, and so are the total and the ranks per talent, because Greg may raise them. Six points fill all six ranks by the end of the story.

- `ProgressFile.Read` spends ranks before it loads the events. Points that come from events would then fail as "Overspent points". Load the events first. `StoryRoute.Select` has the same order and needs the same fix.
- Following [Progress](Progress.md), a changed points budget means save version 2. Version 2 must read version 1.

**New Game.** Ask once, then move the old save, its backup and its stats to an archive name, as `OpeningDirector.Recover` does. One slot is enough for January.

**Club finale.** Let `StoryPlayer` load it and record its facts. `EntranceRevealed` fires before the kid goes in, so save `event.club.entered` when `ApproachStep.Aisle` is reached. The front changes with item 8 in #18, so connect it after that.

## Stats page

Greg: "Stats are in the menu when you pause the game. They cant be changed while in combat (enemies nearby)".

- One page shows stealth, strength and toughness, the points left and the play record. Open it from the pause menu (Escape). M keeps gear and settings, and links to the same page, which then pauses fully.
- **Spending is locked in combat.** The page stays readable and says why: "Enemies nearby". Ranks unlock when the fight is over.
- Fable's definition of combat, easy to change: a fight is running, an enemy has noticed him, or a live enemy is within 30 U with a clear line.
- The rule sits in Core beside `Spend`, so no menu can skip it.

## Play record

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
- Show it on the stats page and as a summary after the credits. No counters during play, no grades.
- Write a plain text copy on request for [playtests](Playtests.md). The roadmap needs active play minutes and retries from fresh players, and needs at least 30 minutes of gameplay confirmed.

## Work split

| Step | Who | What | Target |
| --- | --- | --- | --- |
| A | Astra | Chapter table, order change, six points, save version 2, combat lock, New Game | January 6 |
| B | Atlas | One `checkpoint` socket with a heading per row above, and a check that every row has one and that it's clear of walls and hazards | With each place |
| C | Astra | Play record rules and file in Core, one listener in Runtime | January 10 |
| D | Fable | Continue card, New Game prompt, stats page, ending summary | January 12 |
| E | Astra | Lab, attic, mill, lift, farm, ward, rally and club facts, as each place lands | January 18 |

If time runs short, cut in this order: replay best times, hits per weapon, the text copy. Keep active time and retries.

## Checks

- **Core:** from each row, save, load and retry. Same chapter, pilot, squad, gear, points and pocket every time.
- **Core:** load version 1 saves from every chapter that exists. None loses progress or gets stuck, including one with `event.basket.clue` and no pebble.
- **Core:** repeat each checkpoint and replay each chapter. Points and run totals don't change.
- **Core:** add a row, remove a row and swap two rows in a test table. Saves from before each change still load, continue and replay.
- **Core:** points can't be spent with an enemy nearby, and can once it is gone.
- **Atlas:** every row has a pocket.
- **Unity:** quit and continue once in each chapter. Play from the fence to the credits in one session and compare the total time with a stopwatch.
