# Detection prototype

Each active opponent has an independent warning. The generated opening enables **Detection Enabled** on Sparring Defense. Toggle it on the standalone sparring pilot to compare with instant pressure.

- Sight reaches 14 adult lengths in a 120° forward cone. Solid World geometry blocks the ray to the pilot.
- Hearing works in every direction. It reaches 9 lengths at 20 U/s and caps at 18 at 40 U/s. Cover cuts the range to 35%. Stop behind cover to lose pursuit.
- Each stealth rank cuts both ranges by 10% of their original values. A landed blow gets the victim's attention for 1.5 seconds even from behind.
- The HUD reports how many enemies are noticing or pursuing the pilot. It names the most advanced warning, the cue and the percentage elapsed. After 0.8 seconds of uninterrupted cues the opponent may enter rotation. Fly Time slows this countdown. Attacking still needs the separate combat warning, reach and a clear line.
- Losing all cues immediately ends pursuit. Quiet opponents still occupy space. Retry clears each warning.

Tune the constants in EnemyAwareness. Run `dotnet run --project Tests/Detection`. In Unity enter the drill, stop behind cover during the warning, then boost past the same enemy. Confirm that hearing through cover never lets the attack hit through a wall. Check the warning again in Fly Time.

For Atlas’s #131 watch points, enable Lookout on PracticeEnemy and align Targetable.Aim to the survey eye and the actor to its forward vector. LookoutSight is 44 units so the three exposed samples (about 22–40 units away) are visible at base stealth. Hearing, cover, warning and speed rules stay the same. This is an optional setting for guards when those levels are populated. It does not place enemies in the opening.
