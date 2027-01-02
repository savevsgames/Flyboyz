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

## Interaction

Deserialize the triggers subset of OpeningRooms.json with JsonUtility, then create OpeningTriggers and OpeningInput with the enabled Gameplay map (Interact is E). Sample in survey coordinates once per active frame. Reset previous to current on teleport. Drive the scanner barrier from GateOpen. Supply standing from the motor, latch drill completion until accepted and pass KidFollow.AtMark at seal. Only arrival sweeps the segment. Other triggers require current occupancy. Only successful transitions emit Fired.

With #88 share RescueLevel.Mission, pass RescueLevel.UseFork and a delegate calling RescueLevel.Seal with Dad and pod_05. These callbacks enforce physical reach and apply stage changes. Extraction comes separately from the squad. Never also call Complete on a transition handled by the level.

Run dotnet run --project Tests/Opening -- path/to/OpeningRooms.json to check Atlas placements.

## DRAFT dialogue

All lines are provisional for Greg. The Scout (actor.veteran_04) looks out for the kid like a big sister. No audio or new art. Subscribe OpeningDialogue.Begin to Fired, and send the extraction and regroup events on successful transitions only. Display Current, call Advance for a line or Skip for the current exchange. Suppress gameplay triggers and suspend hazard simulation for HazardsPaused, including the water clock and fan. Optional radio lines can be interrupted. Pause at the simulation boundary without modifying global time scale. Restoring a completed objective does not dispatch its dialogue.
