# Club finale

Generate Bootstrap, then use **Flyboyz → Make club finale**. Start ClubFinale in Play Mode, or choose **Flyboyz → Build Windows club finale**. This is an independent ending run with no campaign writes. The separate ClubEscape and Mantis trials still work.

In Story, Mom radios before the assault. Press Enter for Dad, then Enter to return to flight. Backspace skips the whole call. Both paths record `event.story.call` on dismissal. A return to the door after saving goes straight to the recruits. The standalone trial skips this DRAFT exchange.

Story supplies the needle and nunchucks after the reel lesson. Test saving and reloading on both sides of the slit. A visible opening alone must leave the kid outside. Crossing the slit records `event.club.entered` and puts him inside on reload. Both tanks reset on a full reload until the lookout. Reaching the lookout and turning back records `event.club.escaped`. Reload there to find the club burning and Mantis waiting. His retreat completes the chapter.

1. Outside the dance floor, right-click one of the six fruit fly recruits lined up between Smitty and Stiltz within 18 U. Hold Left Ctrl for 0.55 seconds of continuous focus or press E to have Commander Conquer call the squad on the locked recruit. The call must reach the target to distract the doormen. The recruits turn hostile when the gate opens.
2. Fly through the gold slit from the front. You can leave surviving enemies behind. Going around the sides will not trigger the mission. Follow the pin down the central aisle, over the baths and under the luggage strap. R returns you to the start until you cross the slit, then to the inside of the door.
3. Reach the ranks marker at the start of [Club escape](ClubEscape.md). The pebble equips automatically. Break the two red seals and fly through the vent before the flames spread. At the lookout turn back to see the burning club.
4. The camera turns toward [Mantis](Mantis.md) at the split rocks with fists equipped. R retries the duel from the lookout with the fire still visible. The encounter ends when he retreats.

## Checks

Run Tests/ClubEscape, Tests/MothEclipse and Tests/Mantis. The comparison uses the January floor, ranks and duel sockets, checks continuous flight clearance and verifies both handoffs. In Unity run ClubFinaleTests for the squad opening and live phase transitions. It injects the flight and escape samples to keep the test short. Manually verify both ways in, a missed slit, R at each checkpoint, HUD readability, camera clearance and the full final fight. The four veteran cubes and slit frame are temporary.
