# Jackpot's first lesson

Run **Flyboyz → Make staff lesson scene** and press Play. This creates StaffLesson.unity from Bootstrap and the #140 survey without touching the build list. Use the following steps for manual assembly or verification.

1. Run **Flyboyz → P3 → Generate mitt study**. In a separate copy of Bootstrap remove Course, place the generated Mitt_proposal_mitt prefab at identity and put the kid pilot at socket.plan.2 (0, 6, 39). Keep the normal flight driver, camera and controls.
2. Add JackpotLesson to PlayerRoot. Assign the prefab child room.shiter.proposal_mitt to Mitt. Use this scene without OpeningDirector or PracticeMenu. The component uses the opening save slot. For isolated checks set OpeningDirector.TestSavePath before loading.
3. Follow the marker to Jackpot's capsule at socket.coach. Press E within 3 U to learn and equip the toothpick staff. After a reload press 2 to equip it again.
4. Fly to socket.staff. Face the three studs on the thumb seam. Aim at the middle one and click. A single sweep can turn all three cyan. A punch, a different weapon or a repeat hit cannot light another stud. The strike keeps its weapon even if the player switches before contact.
5. Clear five fruit flies in the practice lane. Losing or leaving mid-fight restarts that wave on return. The unlock, each lit stud and the final clear survive reload in the existing campaign ledger. The lesson grants no later weapon or extra talent point.

The target points sit 0.06 U in front of each solid stud so the camera and pilot still test cover. The swarm arena is centered 6 U forward from the coach. The normal Bandito encounter supplies movement, warnings and defeat callbacks. Jackpot's dialogue is draft text.

Run `dotnet run --project Tests/StaffLesson` and `python Tests/World/check_mitt.py` against the survey. In Unity run StaffLessonSweepsSolidStudsAndStartsSwarm and verify a reload after clearing the swarm. Check pause, R, and swapping to unarmed mid-swing.
