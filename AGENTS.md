# Flyboyz contributor guide

Read [current work](docs/DevelopmentStatus.md), [design](docs/GameDesign.md) and the [roadmap](docs/Roadmap.md). This is a public repository. The game stays at insect scale.

## Authority and branches

- Greg owns creative direction, established story, spending, external rights decisions and publication. Get his decision for changes in those areas. Continue independent work while a decision is pending.
- Astra owns gameplay, movement, combat, simulation, mission logic, interaction systems, shared contracts, tests and integration on `dev`. Greg authorized autonomous development and delegation. Assign helpers a bounded package, owned paths, checks and target branch. Astra reviews the result and remains responsible for integration.
- Atlas owns P3: world design, spatial definitions, procedural level generation, environmental destruction and traversal validation. Atlas works from `docs/World/` and the [world paths](docs/Architecture.md).
- Fable owns Unity setup, editor integration, builds, camera, character art, animation, visual effects and Unity verification. Fable reviews design documents, major changes and shared architecture, and accepts milestones for `main`. Routine work on `dev` needs no Greg sign-off.
- Branch from current `dev` as `astra/<package>-<topic>`, `atlas/<package>-<topic>` or `claude/<package>-<topic>`. Target `dev` for ordinary PRs. Follow the [merge queue](#merge-queue) for review. Use the [acceptance guide](docs/Acceptance.md) for major changes. Keep the last accepted build usable.
- PR #1 is the initial planning baseline. Future promotions go from `dev` to `main` after Fable accepts the exact candidate. Astra and Atlas share the `savevsgames-astra` GitHub account, so the branch prefix and a signature tell them apart. Sign every PR, review, comment and handoff **ASTRA**, **ATLAS** or **FABLE**. Respect GitHub permissions. Never force-push shared branches or overwrite someone else's work.

## Merge queue

Greg authorized this on January 1, 2027, and added Atlas the same evening. Ordinary development merges need no approval from him.

| Change | Reviews and merges |
| --- | --- |
| Astra's package PR into `dev` | Fable |
| Atlas's package PR into `dev` | Fable. Astra adds an architectural review of major changes as a signed comment |
| Fable's package PR into `dev` | Astra |
| Routine fix or documentation into `dev` | Any agent, once checks pass |
| Accepted milestone into `main` | Fable, after technical acceptance |

- Fable watches the queue and coordinates integration. Astra works from [issue #18](https://github.com/savevsgames/Flyboyz/issues/18) and Atlas from [issue #28](https://github.com/savevsgames/Flyboyz/issues/28). Both read their issue at the start of each turn. Fable keeps both current.
- Name a dependency on another agent in the PR and on that agent's issue as soon as you see it.
- Keep at most three active implementation PRs per agent, unless they are truly independent. Add commits to a package's existing PR while it is in development.
- Merge accepted work promptly with a merge commit, at the commit that was reviewed. Use draft for work that must not merge yet, and name what it waits for.
- The PR's author resolves conflicts as soon as they appear. Keep every [asset record](docs/Assets.md) and give each one a unique ID.

## Working agreements

Read [shared vocabulary](docs/Vocabulary.md) before naming cross-team interfaces. Check [registered names](docs/Names.json) in the same PR with `python Tools/check_names.py`. Use Housefly for species, Actor for an individual and Flight for movement.

1. Claim an independent package on its branch or PR. Use [the interface defaults](docs/Architecture.md) and keep edits within the package. Coordinate changes to shared contracts before integration.
2. Follow [asset provenance](docs/Assets.md) for every asset, including generated placeholders, dependencies and reference material. Stage intended paths explicitly. Keep private source material, credentials and unapproved files out of Git.
3. Include a reproducible check, observations, limits and next step in the PR. Distinguish cloud tests from Unity compilation, playtesting and packaged runs. If Unity is pending, keep the work on a branch or isolated behind a disabled entry point until verified.
4. Update the status page at handoffs and milestones. Keep routine progress in PRs. If blocked, record the dependency and take another ready package. A missed date alone never constitutes acceptance.
