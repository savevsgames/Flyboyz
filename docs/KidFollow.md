# Opening escort

Attach `KidFollow` to Dad. Call `Configure(kidRoot)` after spawning both independent roots. Only this component moves the kid until the pod seal. It trails Dad by 2.5 adult lengths along his measured route, including dives, and uses squad guidance to close the gap after boosts. Supply `Permission` for mission gates and hazards. Every probe uses `actor.kid` and the runtime sweeps the kid capsule against World.

Call `WaitAt(mark)` once on entering a conversation, demonstration or ceremony. The mark is a snapshot of the desired root position. If he gets no closer to the mark for `StuckSeconds` (2 s), he flies straight to it and passes whatever holds him up, because the story can't go on without him. Don't put a mark behind a gate that must keep him out. Wait for `AtMark` before starting a beat requiring arrival. Call `Follow()` once to resume. Dad's pose reset clears a wait, so restore the appropriate mark after a checkpoint reset.

On a successful seal call `Release()` before pod staging. Rescue owns the transfer of control. Neither a pose reset nor a stale follow order can reclaim the kid after release. Call `Configure` again for a pre-seal retry or after disabling the component.

Run `dotnet run --project Tests/KidFollow`. In Unity check a dive into a bend, a closed gate then reopening, departure from a flush floor, waiting while Dad spars and transfer at pod 05. Local detours cannot solve an arbitrary maze. Use intermediate marks at blind turns if the kid gets stranded. Provide actor separation through Permission when needed.
