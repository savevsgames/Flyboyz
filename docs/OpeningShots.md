# Opening camera and fan checks

ASTRA reuses the Flyboyz kid rig for the Commander and the General. The cap, peak, moustache, pod rim, signal and moving blades are original Unity cube blockouts. The glass is a translucent screen overlay. No imported art or audio.

- On the command deck the General stands in the gap ahead of the briefing marker. The camera cuts to him during his briefing line.
- Interact at 05. Dad remains outside while the kid enters facing the viewer. A cyan bar descends with the tinted pane. The two-second shot uses unscaled time, pauses with the menu and skips with Backspace. The sealed save restores directly to rescue.
- The fan crosses spin on red, retract on green and share the collision clock. Look for the STOP or GO text within 19 units. A fan strike returns the whole group 12 units before it and restarts the clock on green, so that flying on always gets through, facing the crossing. Manual retry and water still use the saved checkpoint.
- At 1920 × 1080 the objective is at (16,16) in a 950 × 120 panel, dialogue at (16,920) in a 950 × 144 panel, both 24 px. Capture the window after GUI rendering to check actual type, actor visibility and tint. A camera-only capture misses the overlays.

Run python Tests/World/check_opening_shots.py for the sight lines, retry space and panel arithmetic. Run Tests/MissionSession for reset behaviour. Unity visual checks pending.
