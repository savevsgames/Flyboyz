# Serum rescue and first service door

Use one RescueMission per run. Persist its checkpoint on each successful transition. The state describes the slice from the ceremony through the reunion. It needs no generated scene. A fresh object with the saved checkpoint restores state without firing story events. Retry clears incomplete crossing and presence records. The level adapter must also reposition the squad and apply the corresponding water and collision variants before accepting input.

| Checkpoint | Input | Restore group | Water |
|---|---|---|---|
| BeforeSeal | Dad | Ceremony marks | Dry |
| Protected | Disabled | Veterans in 01–04 and kid in 05 | Initial surge |
| Rescued | Kid | Dry near side, veterans holding | Rescue |
| Released | Kid | Beyond open door | Door open |
| Regrouped | Kid | Reunion marks beyond open door | Door open |

1. Only a successful Seal by Dad at pod 05 starts the sacrifice. Save Protected immediately. Resume there inside the pod, without replaying the shove.
2. Call Rescue when the wave drains and the squad opens 05. On success route input and camera to the kid’s separate root. On load read ControlledActor directly.
3. Check CanUseCrack before admitting an actor. While Rescued, only the controlled kid may use the crack. Call Cross on completed directional passage. Backing out cancels far-side eligibility. A successful UseFarFork from the far interaction volume permanently opens the main door. Neither reach nor capsule fit grants access.
4. Send SetPresent at the reunion volume for both entry and exit. Re-sample overlaps after restoring. The kid and all four distinct veterans must be there together. Regrouped stays complete.

Run `dotnet run --project Tests/Rescue -c Release`. The fixture reads actor IDs from the registry. Anchor placement, trigger detection, persistence I/O and camera wiring belong to integration.

## Level adapter trial

Bind RescueLevel once to the closed SerumLab prefab at identity rotation and unit scale, the kid's active FlightController, four dedicated independent veteran roots in pod order and a unique PlayerPrefs key per campaign slot. Register Applied(checkpoint, restoring) first. Use Mission.ControlledActor to switch input and camera, Mission.Water to select the water variant, and ExtraClearance for water and other route permissions. Keep the kid controller active for RequestSpawn even while player input is disabled. The ceremony scene owns Dad and the BeforeSeal marks. No scene is modified automatically.

Send Seal and Rescue from their respective ceremony and rescue cues. The adapter positions the five roots on seal, then the kid at socket.staging and the veterans at the four distinct hold sockets. Only the kid crossing the aperture completely can enable UseFork, which requires interaction within 1.25 U of the far fork. The sweep checks both faces even at boost speed. SquadFollow rejects closed-leaf travel independently of capsule size. Opening releases all four panels together. No teleport on live release.

A retry of Released places the group at the far fork. Regrouped uses the reunion centre. The provisional reunion half-extents are 2.4, 2 and 2.4 U. The kid counts anywhere in the lift bay (`KidAtLift`), also against a wall or the closed exit. Once he has stayed there for `RescuePassage.GatherSeconds` (2 s), `RescueLevel` counts the veterans as present, so that one of them who is held up can't block the story. Simultaneous exits precede entries. Only the five stable checkpoint values persist. No partial crossing, transient presence or P3 survey anchor records are reused. Only the runtime placement uses the four hold sockets. The settled EscapeLab is a later state without the four leaf panels.

Run the cloud Rescue suite and RescueRestoresWithoutReplayingTheSeal in Bootstrap. In a disposable lab verify both crossing directions, collision and camera, real veteran movement around the opening and fresh loads of all five checkpoints. Bindings for presentation, input and environmental hazards are separate.
