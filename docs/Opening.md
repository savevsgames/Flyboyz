# Opening mission

Use a single OpeningMission and pass its Passage to rescue logic (or inject a restored RescueMission at the same checkpoint). Save Step and Checkpoint plus the two successful event flags for briefing and ceremony. Retry drops an incomplete crossing and partial reunion. Never award on load. Only successful Complete calls or the final SetPresent transition count.

| Event suffix | Source | Retry location |
| --- | --- | --- |
| arrival | Dad crosses the entrance | player_start |
| scan | Interact at scanner | arrival |
| briefing | Dad stands and talks to the General | scan |
| training | drill reports completion | training_entry |
| ceremony | Dad assembles at ceremony | ceremony |
| seal | Dad confirms pod_05 with kid at kid_wait | seal |
| rescue | crew opens 05 after the surge | Protected pocket |
| release | kid operates far_fork after crossing | Rescued pocket |
| reunion | all five present | Released pocket |

The first seven IDs use event.opening and the last two event.rescue. Use anchor.shiter for marks. Atlas supplies OpeningRooms.json. Start the escort on Dad, switch to WaitMark when non-null, resume following on the trip to ceremony and release on seal. Reapply after pose reset. Protected has no active pilot. Resume as the kid only on extraction. No new scene or prefab.

Run dotnet run --project Tests/Opening and python Tools/check_names.py --require-exports.
