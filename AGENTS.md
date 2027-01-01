# Flyboyz contributor guide

Read [current work](docs/DevelopmentStatus.md), [design](docs/GameDesign.md) and the [roadmap](docs/Roadmap.md). This is a public repository. The game stays at insect scale.

## Authority and branches

- Greg owns creative direction, established story, spending, external rights decisions and publication. Get his decision for changes in those areas. Continue independent work while a decision is pending.
- Astra owns gameplay, world definitions, simulation, tests and integration on `dev`. Greg authorized autonomous development and delegation. Assign helpers a bounded package, owned paths, checks and target branch. Astra reviews the result and remains responsible for integration.
- Fable owns Unity setup, editor integration, builds, camera and visual production. Fable reviews design documents, major changes and shared architecture, and accepts milestones for `main`. Routine work on `dev` needs no Greg sign-off.
- Branch from current `dev` as `astra/<package>-<topic>` or `claude/<package>-<topic>`. Target `dev` for ordinary PRs. Astra may integrate passing routine work without waiting on a separate reviewer. Use the [acceptance guide](docs/Acceptance.md) for major changes. Keep the last accepted build usable.
- PR #1 is the initial planning baseline. Future promotions go from `dev` to `main` after Fable accepts the exact candidate. Respect GitHub permissions. Never force-push shared branches or overwrite someone else's work.

## Working agreements

Read [shared vocabulary](docs/Vocabulary.md) before naming cross-team interfaces. Check [registered names](docs/Names.json) in the same PR with `python Tools/check_names.py`. Use Housefly for species, Actor for an individual and Flight for movement.

1. Claim an independent package on its branch or PR. Use [the interface defaults](docs/Architecture.md) and keep edits within the package. Coordinate changes to shared contracts before integration.
2. Follow [asset provenance](docs/Assets.md) for every asset, including generated placeholders, dependencies and reference material. Stage intended paths explicitly. Keep private source material, credentials and unapproved files out of Git.
3. Include a reproducible check, observations, limits and next step in the PR. Distinguish cloud tests from Unity compilation, playtesting and packaged runs. If Unity is pending, keep the work on a branch or isolated behind a disabled entry point until verified.
4. Update the status page at handoffs and milestones. Keep routine progress in PRs. If blocked, record the dependency and take another ready package. A missed date alone never constitutes acceptance.
