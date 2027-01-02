# Pilot health prototype

The generated opening enables health on the shared pilot for Dad's drill and for the kid after rescue. The standalone training scene starts with health off. An explicit choice in M → Tab overrides these defaults on this device. Toggling pilot health in the menu preserves wounds and the checkpoint callback. F6 remains a temporary training override. Independent hazards and encounter timers still apply. Toggle **Health Enabled** on Sparring Defense in Play Mode to compare taking damage with unlimited practice. Strength still applies in either mode.

- A landed enemy hit costs one of four hit units. A guard, dodge, parry or interruption costs none. Watch the bottom right readout.
- After four seconds without a hit, recover half a hit per second. Pausing the game stops recovery. Tune Hit Capacity, Recovery Delay and Recovery Rate before play.
- A knockout requests the existing checkpoint retry after combat callbacks finish. Standalone practice returns to the last pilot spawn. Pose reset clears injuries and fractional attack bonuses.
- Each toughness rank increases capacity by 10%. Each strength rank adds 10% to landed damage including aimed bonuses. Enemy health counts whole units, so fractional strength carries between successful hits across opponents. Upgrades use the live campaign ledger. Injuries are temporary.
- Water and the fan retain their existing retry rules.

Run `dotnet run --project Tests/PilotHealth`. In Unity take four uninterrupted hits during the drill and check that the same objective and wave restart. Try blocking, then fly out of reach and watch recovery. After rescue confirm the kid inherits the purchases and starts at full health.
