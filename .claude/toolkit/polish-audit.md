# polish-audit: Towards the Unknown

Read by `gamedev:polish-audit` after the `polishAudit` section of `.claude/toolkit.json`; these rules win over the
skill.

## The audit

- A big menu of ideas the user picks from, not a plan: about 270 on 2026-10-02. Each idea is grounded in a file, an
  asset or a screenshot, and **each says its Classic answer** (the `edition` field: `Les deux`, `Anniversary`,
  `Classic`; an idea adding a visual, an effect, an animation or a UX aid says how the Classic handles it). The game
  has no vision pillars: the edition takes their place on the cards. Gameplay ideas stay few and respect the original
  design.
- **Agents**: the six of [prompts.md](polish-audit/prompts.md), one message, in the background. Their preamble keeps
  them off the GitHub issues (fresh ideas, not the backlog): the session itself confronts the ideas with
  `$W/tickets.md` at the duplicates step.
- **Screenshots**: the editor is shared with other sessions: `EDITOR?` to the peer sessions first (the shared editor
  protocol). `bash .claude/toolkit/polish-audit/shots.sh $W` (about 3 minutes, through `room-inspect` and
  `unity-playtest`) fills `$W/shots` and `$W/shots.json`: the menu, the gallery rooms (`ROOMS="..."` changes them; two
  of them in the Classic too), a combat (deploy, player turn, skill tooltip, enemy turn), the inventory and the pause.
  To film something else, add a `shot` line to `shots.sh`.
- **Observations**: before writing one, check in the code that it is not already handled (e.g. the exit portals
  already have a treasure look).
- **Duplicates**: the agents overlap a lot (statuses, resolution, remapping, results screen, first launch, English
  texts).
- **Page**: `~/Downloads/TTU_Polish/TTU_Polish.html` (the Downloads folder of the machine, `D:/Downloads` on the
  Corsair), hero `BossRoom01.jpg`, unless the user names another place.

## The selection, back as issues

The user pastes `# Polish Towards the Unknown : N idées retenues…`. By default **one GitHub issue per idea**
(`gh issue create` on `TTUGames/TowardstheUnknown`); merge ideas only when the user's notes ask for it:

- title `[CBT-07] …` with the idea's identifier;
- body in French with the evidence and the user's `NOTE`;
- one area label of the backlog (`ennemis`, `audio`, `attaques`, `combat`, `menus`, `outils`, `textes`, `build`,
  `manuel`; `gh label create` for a new area).
