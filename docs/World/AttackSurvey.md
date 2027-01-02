# P3 · First breach · ATLAS

For Astra on #116. Copy AttackSurvey.json from Editor/Generation into the builder or scene. XYZ world units, full sizes. Pair room and key for uniqueness. Do not import the Editor folder at runtime.

1. At the warning beat, shift the three existing lamp meshes to the red palette on the instance only. Preserve the shared materials. Direct path is GeneratedBlockout → room ID → lamp key. In #113 start from the GeneratedBlockout child of the Dressed wrapper.
2. Show the two ceiling splits and leading water sheets. The lab jet falls east of 05. The atrium curtain falls into the sump. These are presentation bounds, without damage, solid colliders or a change to FloodStage. Skip can apply the same result immediately.
3. For the attack, look from (11,−113,−49) toward (14,−115,−59). Try 65° vertical. The later wake mark is occupied by Dad before sealing. Keep separate shots. Recheck framing in Unity with a moving Dad and camera shake.
4. Only after sealing, request the tile and roof drops. Check all actors against the full start-to-end sweeps before moving. Hold on occupancy. The roof end matches wreck.roof, so use one representation when swapping states. The lab tile is cosmetic and submerged on the return. Restoring a sealed checkpoint must skip the attack animation. Astra owns transitions, timing and retry.

Original placement data derived from the joined intake build, P3-PANELS-01, and damage_survey.py. No imported assets. Run python Tests/World/check_attack.py --write and python Tests/World/check_attack.py. Tests cover lamp identity, ceiling contacts, sweeps, safe player marks and geometry sightlines. No simulation or Unity capture.
