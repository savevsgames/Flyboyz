# Story run · ASTRA

## Play and verify

1. Use Unity's **Flyboyz → Make story scenes** or `Flyboyz.Editor.Build.StoryScenes.Generate`. It writes Story, StorySafehouse and StoryLabArchive. It generates Opening, CurtainRail, Attic and MarketMill only if missing, to preserve existing scene variants. Regenerate those individually after changes to their layouts. Run the story command twice and open `Assets/Flyboyz/Scenes/Story.unity`.
2. Press Play. Use Up and Down, then Enter. Only reached chapters appear. Continue defaults to the latest checkpoint. F10 returns to this menu. F9 retries storage or scene-load errors. A fresh run offers only Opening.
3. Finish the escape and reach daylight. Enter accepts Jackpot's staff at the safehouse and starts the playable curtain-rail flashback. Try Enter early and check that it cannot skip the conversation. Fly right to each marked fold and hover quietly to hear two lines per fold. Once all four lines are heard, press Enter to visit the lab. In the attic, check staff selection with 2, retry a missed dodge and defeat the single moth. Finish the departure dialogue to enter the crossing.
4. Pursue the fruit fly. Return to the menu after capture, reload, and confirm the basket stays down. Get the clue. Back at the safehouse, accept the pebble and reel. Verify all four slots at Market Mill and escape to the menu. Test a replay without sacrificing the saved run.
5. Run PlayMode `StorySceneTests.ContinueFromSurfaceAndReturnToStoryMenu` after generation. It uses a disposable slot and checks F10 and resume at the curtain rail, both crossings, the transition into the attic and F10. Verify standalone trials separately. For Windows use **Flyboyz → Build Windows story** or `Flyboyz.Editor.Build.WindowsBuild.BuildStory`. This sends the seven scene paths directly to the build and leaves the project's default build list unchanged.

## Scope

The story starts from the menu only. It uses one `story-v1.save` in persistent data with the existing recovery backup. Direct Opening still uses its independent trial slot and launches the chase on reaching the surface. Direct Attic and MarketMill remain trials. The safehouse and archive are DRAFT text cards pending level work. They exclude the proposed mitt and staff lesson. The crossing reuses the existing surface chase in Opening as a temporary location.

During the flashback, F10 and Continue return to the first fold. Hearing line four saves the lab clue immediately. Saves already past the archive keep their place. The standalone CurtainRail scene still supports R to replay.

The next unlocked chapter follows saved mission facts, including the staff lesson, archive, attic departure, basket clue, return equipment and mill escape. The story shares opening checkpoints, ranks, equipment and the basket capture. Attic and mill resume at scene entry. Earlier chapters play on a disposable ledger until they reach the latest checkpoint, then rejoin the saved campaign. Replaying the opening begins as Dad. There is no save reset or chapter-select shortcut to unreached places.

Cloud checks use `dotnet run --project Tests/Story -c Release`, plus RailSpy, MissionSession, Attic, Basket and MarketMill under Tests. The checks cover progression and restore. Unity, camera changes and Windows builds still need verification.

**P6-STORY-01.** ASTRA for Flyboyz with ChatGPT/Codex, January 2, 2027. Original provisional briefing text, menu and transition scripts using Unity 6000.7.1f1 built-in GUI, a solid camera background and the existing project scenes. StoryScenes.cs generates the three temporary scenes and metadata deterministically without new assets or dependencies. No external content. Disclose AI assistance and review provisional copy before release.
