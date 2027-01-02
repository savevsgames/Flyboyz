# Story run · ASTRA

## Play and verify

1. Use Unity's **Flyboyz → Make story scenes** or `Flyboyz.Editor.Build.StoryScenes.Generate`. It writes the menu and card scenes. It generates the playable scenes listed in the table only if missing, to preserve existing scene variants. Regenerate those individually after changes to their layouts. Run the story command twice and open `Assets/Flyboyz/Scenes/Story.unity`.
2. Press Play. Use Up and Down, then Enter. Only reached chapters appear. Continue defaults to the latest checkpoint. F10 returns to this menu. F9 retries storage or scene-load errors. A fresh run offers only Opening.
3. Finish the escape and reach daylight. Meet Jackpot with E, select the staff with 2, light the three studs and clear the swarm to start the curtain-rail flashback. Try Enter early and check that it cannot skip the conversation. Fly right to each marked fold and hover quietly to hear two lines per fold. Once all four lines are heard, press Enter to visit the lab. In the attic, check staff selection with 2, retry a missed dodge and beat two moths and a spider. Return to the safehouse after the attic and collect the pebble and reel before the crossing.
4. Pursue the fruit fly. Return to the menu after capture, reload, and confirm the basket stays down. Get the clue. Verify all four slots at Market Mill and stop the carts. Defeat Stiltz, spot the second team and leave. Answer the radio, cross the club threshold, escape the tanks and drive Mantis away. Finish the credits. Test a replay without sacrificing the saved run.
5. Run PlayMode `StorySceneTests.ContinueFromSurfaceAndReturnToStoryMenu` after generation. It uses a disposable slot and checks F10 and resume at the curtain rail, both crossings, the transition into the attic and F10. Verify standalone trials separately. For Windows use **Flyboyz → Build Windows story** or `Flyboyz.Editor.Build.WindowsBuild.BuildStory`. This sends the paths from the table directly to the build and leaves the project's default build list unchanged.

## Scope

The story starts from the menu only. It uses one `story-v1.save` in persistent data with the existing recovery backup. Direct Opening still uses its independent trial slot and launches the chase on reaching the surface. Direct Attic and MarketMill remain trials. The second safehouse visit, lab archive and credits are DRAFT cards. The first visit uses the playable staff lesson. The crossing reuses the existing surface chase in Opening as a temporary location.

During the flashback, F10 and Continue return to the first fold. Hearing line four saves the lab clue immediately. Saves already past the archive keep their place. The standalone CurtainRail scene still supports R to replay.

The next unlocked chapter follows saved mission facts, including the staff lesson, archive, attic departure, basket clue, return equipment and mill escape. The story shares opening checkpoints, ranks, equipment and the basket capture. Try F10 and Continue after the lab footage, Mom’s farewell, the mill switch, Stiltz falling, the radio call, crossing the gate and leaving the vent. Confirm the complaint, bed, switch, lift yard, club front, aisle and burning lookout respectively. These use existing scene marks pending Atlas’s socket checks. Earlier chapters play on a disposable ledger until they reach the latest checkpoint, then rejoin the saved campaign. Replaying the opening begins as Dad. Press N at the story menu and confirm with Enter to archive the save, statistics and both backups together. Escape cancels.

Cloud checks use `dotnet run --project Tests/Story -c Release`, plus RailSpy, MissionSession, Attic, Basket and MarketMill under Tests. The checks cover progression and restore. Unity, camera changes and Windows builds still need verification.

**P6-STORY-01.** ASTRA for Flyboyz with ChatGPT/Codex, January 2, 2027. Original provisional briefing text, menu and transition scripts using Unity 6000.7.1f1 built-in GUI, a solid camera background and the existing project scenes. StoryScenes.cs generates the temporary scenes and metadata deterministically without new assets or dependencies. No external content. Disclose AI assistance and review provisional copy before release.

## Movable scenes · ASTRA

Edit StoryTable.Rows in Core. The menu, replay, build paths and Continue read that order. Each ID is permanent. Keep retired IDs registered, move their rewards and gear to a surviving row, and review the notes on dialogue. Continue scans for the first unfinished row. The slot filename stays story-v1.save, with a version 2 header and version 1 migration. Missing points refund ranks during load. The last point is reserved for later content. The two remaining weapons are provisionally issued at the club. No rally scene is enabled.

For the pause page use StoryPlayer.Active.Ledger, its EnemiesNearby flag, Points, Rank and Spend. Save only after successful spending. Current.Id and Current.Title identify the scene. Replaying isolates story writes. NewGame is the confirmed action.
