# Heavy strikes

A tap under .15 s stays light. Hold to hover and charge on the player clock, measured from button down. Fists, kicks and needle need 1 s, staff and nunchucks 1.2 s, pebble 1.5 s. The reel fires directly. Tune WeaponRow.HoldSeconds. TargetLock.ChargeProgress drives the meter in #171.

A funded release at full charge pays once (one third for fists). Releasing early gives a half-second miss without contact or payment. A hit still hurts, and like a block or dodge it cancels the charge without spending. If Fly Time spends the remaining stamina before release, the attempt misses. An unfunded press remains a normal light. The same bar powers boost and Fly Time. Holding after a declined charge cannot retry payment. Tune HeavyStrike in Core.

Heavy fists do four base damage. A paid release delays refill for 1.5 seconds. Boost and Fly Time retain their own delay and cannot shorten it. An unguarded heavy launches a partner up to 9 U at 26 U per enemy second. A swept body knocks down every exposed opponent within 2.5 U of the close strike and the moving body for 0.85 enemy seconds. World geometry stops movement, including thin walls. Arena limits also stop flight. A knockout removes the lock immediately. The same enemy root completes the throw at zero health. Training keeps the downed partner until reset. Encounter owners count the knockout immediately and call PracticeEnemy.HideWhenLanded to defer retirement until travel ends. A parry or guard break consumes the strike without a launch.

Run Tests/Targeting in the cloud. In Unity run HeavyKnocksDownOnTheNearSideOnly, KnockoutMovesTheOriginalRootAndResetCancelsTravel and BanditoWaveWaitsForTheFinishingThrow. Verify actual charge and impact in the aimed build with the held strike input connected. Try an empty bar, a guarded hit and a throw across two actors in Fly Time. Unity verification is pending.

## Test geometry

HeavyStrikeTests.cs reuses the existing Creature sphere and the thin test wall from SparringRingTests.cs. Both use Unity 6000.7.1f1 built-in primitives. The runtime throw uses the original actor and creates no artwork or additional scene object.
