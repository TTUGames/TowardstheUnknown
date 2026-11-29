---
name: docs-sync
description: "Brings docs/ and CLAUDE.md back in step with the code: maps the changed files to the docs describing them, finds the names and paths the docs mention that no longer exist, and updates those docs from the real code. Use before committing a change to the architecture, a feature, a data asset type, the tooling or the workflow, when the commit hook reports docs to review, or when the user says « mets à jour la doc », « synchronise la doc », « la doc est à jour ? », « update the docs »."
---

# docs-sync

`docs/` describes how the game works (`docs/README.md` is the index) and `CLAUDE.md` holds the rules and points to it. A change to what they describe updates them in the same commit.

## Steps

1. List the docs concerned:
   ```bash
   D=.claude/skills/docs-sync/scripts/doc_check.py
   python3 $D impacted          # working tree; python3 $D impacted <base> for commits since <base>; python3 $D staged for the index
   python3 $D stale             # names and paths between backticks that exist nowhere in the project
   ```
2. For each doc `TO REVIEW`, read the diff of the listed files (`git diff`) and the doc, then update the doc where it no longer matches: renamed or removed classes, fields and events, new components or assets, changed flow, new rules. Describe the behavior of the code as it is now, never as planned.
3. A new feature or subsystem gets its section, or a new doc listed in `docs/README.md` and in the table of `CLAUDE.md`. A new rule that applies everywhere (a pitfall, a convention) goes in `docs/tech/conventions.md`, and in the Rules of `CLAUDE.md` if breaking it breaks the game.
4. `python3 $D stale` reports nothing. An external name reported by mistake (a Unity or package API) goes in `.claude/skills/docs-sync/known-names.txt`.
5. Nothing to change in a listed doc (a pure bug fix, a value tweak): say so, and move on.
6. The backlog, in the GitHub issues: close the issues the change does (`gh issue close <n> --comment` with the commit, once it is made), and open one (`gh issue create`, in French, with its area label) for each thing the work spotted and left for later: a path compiled but never played, a bug seen on the way, a follow-up, a value to tune by ear or eye. No script finds these: go over the work done and what was reported to the user.

## Writing rules

- English, in the style of the existing docs: short paragraphs, tables for lists of fields, events or commands, names between backticks, links between docs.
- Check every name, path and value against the code or the assets before writing it.
- Document the non-obvious (why, pitfalls, order of events), not what reading the code gives at once.
- Keep `CLAUDE.md` short: rules and links, the details go to `docs/`.

`doc_check.py stale` knows the code and shaders (`.cs`, `.py`, `.hlsl`, `.shader`), the files, the Wwise objects of the work units, the string table keys, the UXML's names, classes and keys, and the objects named inside the assets (the GameObjects of prefabs and scenes and their name overrides, animator states, material properties, model clips); `known-names.txt` lists the others (Unity's names, main's), and placeholders (`Assets/X`, `<folder>`, `…`, `$VAR/…`, `../` outside the repo) are skipped.
