# docs-sync: Towards the Unknown

Read by `workflow:docs-sync` after the `docs` section of `.claude/toolkit.json`; these rules win over the skill.

- The docs are in English (`docs.lang`); tickets and issue comments are in French.
- A new rule that applies everywhere (a pitfall, a convention) goes in `docs/tech/conventions.md`, and in the Rules of
  `CLAUDE.md` if breaking it breaks the game.
- A new feature or subsystem gets its section or doc, listed in `docs/README.md`, in the table of `CLAUDE.md` and in
  `docs.map` of `.claude/toolkit.json` (a new folder too, so that its changes point to its doc).
- An external name `stale` reports by mistake (a Unity or package API, a name of `main`) goes in
  `.claude/toolkit/known-names.txt`.
- The `docs-keeper` agent (`.claude/agents/docs-keeper.md`) does this procedure without touching the code: delegate to
  it when the change is large.

## Backlog (`docs.backlog`)

The backlog is the GitHub issues of `TTUGames/TowardstheUnknown`. Work lands on `anniversary-edition`, not the default
branch, so `Closes #n` in a message closes nothing: close each issue the change does with
`gh issue close <n> --comment "…<sha>"` once the commit is made. Open one (`gh issue create`, in French, with one area
label: `ennemis`, `audio`, `attaques`, `combat`, `menus`, `outils`, `textes`, `build`, `manuel`) for each thing the work
spotted and left for later: a path compiled but never played, a bug seen on the way, a follow-up, a value to tune by
ear or eye.

## Commit hooks

Two hooks guard a `git commit` run by Claude:

- the workflow plugin's docs gate (`"gate": true`): blocks a commit whose changes concern docs it does not update;
  bypass with the command prefixed by `DOCS_REVIEWED=1` once the docs are checked and need nothing;
- the project's `.claude/hooks/editions_gate.py`: blocks a commit with an asset change that leaves an edition reference
  broken (`coverage.py --broken` of `classic-restore`), without bypass.
