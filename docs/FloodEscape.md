# P7 flood rules

Use the Atlas survey in #89. Deserialize FloodSurvey with JsonUtility from a player-accessible copy supplied by the level builder. The authoring file itself is editor-only. Use a shared RescueMission, one FloodEscape per controlled pilot and survey-space coordinates. No scene is enabled here.

- Call Step once per simulation step on the travelled segment, passing OpeningDialogue.HazardsPaused. Do not advance gameplay input or enemy clocks during a required conversation. Apply Drift as displacement through normal motor collision handling. A continuous 0.35 s submerged catches the pilot. Leaving water resets exposure.
- Dry is inert. Live surge rises from the basin floor to its survey cap. The sealed party is protected. The crew controls extraction. On extraction drop to the Rescue level immediately, then rise to the DoorOpen cap on release. Do not change flood stage on a timer.
- Fan clearance is half open. The full swept pilot radius must clear during one window. Use Phase and FanClear for presentation. Check Hit before granting an exit.
- On failure call Retry and reset the motor and team with the level adapter. Pocket is the controlled root, never a shared spawn. Restore the other actors using the corresponding survey actors. Clear transient crossing, fan phase and exposure together, using the saved stage level. Protected always restores inside 05. No forward progress from failure.

The collision approximation uses a tunable 0.54 U sphere. The rules return fatal contact and current displacement. Unity motor, respawn, visual water and fan animation remain integration work. Run dotnet run --project Tests/Flood -c Release.
