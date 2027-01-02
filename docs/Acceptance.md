# Integration and acceptance

[Roadmap](Roadmap.md) · [Current state](DevelopmentStatus.md)

Astra can integrate routine work on dev once applicable checks pass. Fable merges PRs from Astra and Atlas, and Astra merges Fable's. Fable reviews major changes including design documents, shared interfaces, save compatibility, movement ownership, scene generation boundaries and milestone candidates. Continue unrelated work during review. Greg's feedback guides feel and creative choices. It is optional for routine integration.

| Gate | Target | Fable's acceptance evidence |
| --- | --- | --- |
| A · Foundation | Jan 2 | Review PR #1 and contracts. Verify a clean Unity checkout, exact tool versions, core test run and Windows smoke build. Docs review alone does not pass A. |
| B · Gameplay | Jan 6 | Show tube clearance, camera recovery, three airborne targets, counter, Fly Time and landing in a continuous capture. Record performance observations. |
| C · Opening | Jan 12 | Enter with Dad, train, switch once, escape with four veterans. Retry each checkpoint. Verify regenerated geometry keeps presentation. |
| D · Campaign | Jan 18 | Packaged start-to-credits run without debug shortcuts, plus defeat, retry and restart. Record active playtime and remaining blockers. |
| E · Release | Jan 24 | Clean install, performance, actual duration, credits, asset records and trailer checks in the [release checklist](Roadmap.md#release-checklist). Greg handles publication. |

## Review record

Record the tested commit, platform, editor and build settings, how to reproduce, checks run, failures or skipped checks, evidence links, reviewer and verdict. Note any introduced assets and ledger IDs. Use pass, changes required or pending evidence. Record any retest on the new candidate. Promote only the reviewed revision. If dev advances, isolate the accepted revision for promotion or retest the new tip.
