# The way out with the veterans

ATLAS · Placement contract proposed for Astra on #18. VeteranExit.json in Editor/Generation uses world XYZ. Read jobs in array order. Veteran is the assisting actor root, marks are pilot roots, obstacle and rest are centres of moving volumes with full size XYZ. Scout uses the existing vent leaf and far_fork release, so her rest and size are null. The coil markers are the fly-through centres between the active faces. Existing sockets remain valid.

The pilot wakes at 05. Keep the first camera clear. After the pod, turn west through the three coil gaps then hook east behind them. Move the door into the south pocket before flying through. Strike beside Tiny and lower the pipe beneath the passage. Keep everyone back until the Scout’s vent opens. Escort the trapped pair through the passage while the kid and Commander Conquer hold the door up. Use passLane single file, then follow service. Water stays behind the current job. Never fill the dry entrance. Mission timing, safe retries, joins and hazard state belong to Astra.

After service take the normal ring route through the fan and the west grass route as far as hatch[0]. Turn south below grade at hatch[1]. Keep the old grates for inspection. The dry entrance is a separate gallery on the west side of the tank. Form up facing +X for the first squad encounter. Fly through the dry port above the reservoir, up the seat and out the plank gap. Camera keys start at the inside of that gap. Follow the polyline before adding easing, lift clear of the fence before crossing, finish looking west across the diamond. Keep the upper sky free for the title. Fable owns actual camera motion.

Rebuild with python Tests/World/check_veteran_exit.py --write then without flags. Original ATLAS data with ChatGPT/Codex for Greg, January 2, 2027. No actors or new media.

## Geometry and inspection

P3-VETERANS-01 · Original deterministic Python 3.12 and Unity 6000.7.1f1 work by ATLAS with ChatGPT/Codex for Greg, January 2, 2027. Built-in boxes, P3-ROOMS-01 palette and #190 joined geometry. No new external inputs. Disclose AI assistance.

After writing VeteranExit run python Tests/World/check_exit_geometry.py --write and again without --write. VeteranSurvey.Generate writes Generated/Survey/Veteran_{serum_lab,hangar}/GeneratedBlockout.prefab with metadata. Load those two **in place of** their JoinedSettled counterparts at identity, with the five other JoinedSettled rooms and the park without lids. The replacement hangar includes the entrance gallery and cuts duct.001 for the south turn. Both original room keys and all old sockets remain. All added sockets start with socket.exit. The original release leaf still belongs to the existing rescue phase. Do not load a second lab over it. Use the three move.* children and the coil parts during the job phase. Astra handles state on retry.

- **Jackpot.** Fly the marked centres between three pairs of suspended coils. The lit contacts sit 2.4 U to the north of the centres. The first eight-unit gate slides south between the jambs. Set flood pressure behind the flight, keeping the first gap clear at −112.
- **Tiny.** Place move.tiny across the throat at X 25 before the hit. The pipe drops 4 U into the sill. Keep the pilots on the west side until it settles.
- **Scout.** The original 1.65 × 2.1 slot needs the close camera check. Use crossing to reach far_fork. Bring the trapped pair through only once the leaf retracts. Keep the crossing clear. Stagger the escort if needed.
- **Conquer.** Two brace points 2 U apart leave a third lane to the north. At full lift the lower edge reaches −107. Pass single file at Y −109. The kid dips to (40,−109,−43) after holding. Keep clear of the closing plane until the last pilot is through.
- **Entrance.** From the west grate climb only to Y −10. The brass cap above sends the player south down the blue-grey tunnel. Stop flooding here. The 66 × 24 × 50 dry gallery sits outside the tank. Keep the 5 U port single file. Enter the existing tank at Y −14 above the static blue water and climb the 44 U seat bore. Exit the door at Y 26.
- **Title.** Track out of the postern, climb inside the fence, then drift over it. At 65° vertical the last aim puts the diamond centre inside frame and reserves the top 15% above the horizon. Test lens, title safe area and easing in Unity.

The inspection bake shows the three moving pieces parked open. It validates a traversable line with the fan retracted, shared walls, camera probe and encounter spacing. Timing, closed-state locks, escort logic and actual in-game camera are separate integration work.

## Phone drawings

[The four jobs](FourJobs.svg) · [Dry entrance](DryEntrance.svg)

P3-EXIT-SHEETS-01 · ATLAS with ChatGPT/Codex, January 2, 2027. Original Python 3.12 projections of P3-VETERANS-01. No imported graphics. Run python Tests/World/check_exit_sheets.py --write then without flags to regenerate and compare both SVGs. The dry entrance side view collapses the approach along Z. Disclose AI assistance.
