---
name: handoff
description: Make the Jarvis repository ready for another agent or model to pick up. Updates context/JARVIS_HANDOFF.md, the short context/JARVIS.md and, by kind, ROADMAP.md, ARCHIVE.md or RELEASING.md, trims the handoff log to about ten entries, checks the docs against git, and commits them on the current dev branch, pushing only when the push builds no beta. Use when the user says "handoff", "/handoff", "update the handoff", or is switching chats, tools or models.
---

# Handoff

Leave the Jarvis repository so a different agent or model (Claude Code, Codex, claude.ai, a cloud session) can continue with no access to this conversation. Work in the Jarvis repository root.

This file has two copies that must stay identical: `.claude/skills/handoff/SKILL.md` in the repo (Claude Code) and `%USERPROFILE%/.codex/skills/handoff/SKILL.md` (Codex). When you change one, copy it over the other.

## Ground rules

- Never delete, reset, restore, stash, clean, check out or discard anything in the folder, including files you don't recognise, `backup/` folders and other people's uncommitted changes. Record them instead.
- Commit only the handoff docs, on the current local branch. Never tag, merge, rebase, amend or switch branches. Push only as step 6 allows.
- Never write credentials, tokens, keys, personal data or profile contents into the docs.
- Record only what this session or the repository shows. Don't call anything verified, tested or seen in the running app unless a check in this session confirmed it.
- Skills and context docs never ship: the installer takes only `app/`, `assets/`, `dependencies/`, `plugins/` and root `.bat`, `.vbs` and `.md` files other than `AGENTS.md` and `CLAUDE.md`, and pushes that only touch `context/`, `.claude/`, `.codex/`, `.agents/`, `AGENTS.md`, `CLAUDE.md`, `tests/` or `tools/` build no beta (`beta.yml` `paths-ignore`, `installer/beta_notes.py` `DEV_ONLY`). Don't put handoff notes in any other place.

## 1. Read the real state

Run and keep the output for step 4:

- `git branch --show-current`
- `git status --short` and `git status -sb` (ahead/behind origin)
- `git log --oneline -10`
- `git describe --tags --abbrev=0` (latest release tag)
- `git stash list` and `git worktree list` (mention them; never touch them)

Then read the newest entry in `context/JARVIS_HANDOFF.md` and the "Current state" section of `context/JARVIS.md`.

## 2. Update `context/JARVIS_HANDOFF.md`

Add one entry directly below the template, above every older entry, in the template's shape:

```markdown
### YYYY-MM-DD · Agent · Task

- Branch/worktree and status (complete, in progress, or blocked)
- Changes and key files
- Decisions and context needed to resume
- Verification commands and results, including checks still pending
- Next action or blocker
```

- Date in Toronto time. Agent is who you are and where (Claude (PC), Claude (cloud), Codex).
- If this session already wrote an entry, update that one instead of adding another.
- Cover what the next agent can't get from git: what Hamza asked for and decided (his words where they matter), what's in flight with the exact file and spot to resume, uncommitted or unpushed work and whose it is, which checks ran and which are still pending, and gotchas (known failing tests that also fail on the base, Windows-only pieces, branches that must not be pushed).
- End with one concrete next step, or the question Hamza must answer first.
- Keep it short; feature details belong in ARCHIVE.md (step 3). Leave older entries unchanged.
- Keep about ten entries in the log. Move older ones verbatim (oldest of the kept ones last) to the top of the "Session log (older entries)" section in `context/HANDOFF_ARCHIVE.md`, above the entries already there. Never drop an entry.

## 3. Update the context docs, routed by kind

`context/JARVIS.md` loads into every chat, so it stays short (under about 12,000 characters). Route each update:

- `context/JARVIS.md`: only the "Current state" lines (date, latest stable release, active branch and what it holds, branches that must not be pushed, next step) and, when a feature ships, a one-line change to "Current app". No feature detail.
- `context/ARCHIVE.md`: for each feature or fix touched this session, its bullet under the right version heading: intended outcome, what changed (key files and names), verification and results, and what's still pending. Keep planned, local, beta and released states separate, and move a bullet when its state changes.
- `context/ROADMAP.md`: roadmap, milestone or future-plan changes Hamza made. Keep done/cancelled marks as written (the Jarvis mod's Roadmap page reads this file).
- `context/RELEASING.md`: after a release or beta: version, commit, assets and links, and change the previous "latest stable" line to past tense so only one release is called latest.
- `context/JARVIS_CONTEXT.md`: if ARCHIVE.md grows long with history the next agent won't need, move the oldest sections there and leave a one-line pointer.
- Follow `AGENTS.md`: record the intended outcome, what changed, verification and remaining work.

## 4. Release notes

If a user-facing change was committed on a `dev/` branch, make sure `release-notes/<next version>.md` lists it in Hamza's Discord format (`# Jarvis <tag>`, one `## - ` line per change, a closing verification line, at most 120 characters a line and 1,200 in total) and run `python installer/check_release_notes.py <tag>`.

## 5. Check the docs against git

Before committing, confirm each of these and fix the docs where they disagree:

- The branch named as active in JARVIS.md and the new handoff entry is `git branch --show-current`.
- Every commit sha the new text cites exists (`git cat-file -e <sha>^{commit}`).
- "Pushed" / "not pushed" / "local commit" claims match `git status -sb` (ahead count) and `git log origin/<branch>..HEAD`.
- The latest stable release named matches `git describe --tags --abbrev=0`.
- Every uncommitted file in `git status --short` is either committed in step 6 or named in the entry with who it belongs to.
- The newest JARVIS_HANDOFF.md entry and JARVIS.md's "Current state" agree on branch, latest release and next step.
- JARVIS.md is still under about 12,000 characters (`wc -c context/JARVIS.md`); if not, move detail to ARCHIVE.md.

## 6. Commit

- Stage only the docs you changed, by path: `git add context/JARVIS_HANDOFF.md context/JARVIS.md` (plus whichever of `context/ARCHIVE.md`, `context/ROADMAP.md`, `context/RELEASING.md`, `context/HANDOFF_ARCHIVE.md`, `context/JARVIS_CONTEXT.md` and the release-notes file changed). Never `git add -A` or `git add .`.
- Commit on the current branch with a subject like `Handoff: <what this session did>` and the attribution trailer your instructions ask for. Add `[skip ci]` to the subject when the commit only touches docs.
- If there is nothing to change, say so and don't make an empty commit.
- Push if it builds no beta (Hamza, December 17, 2026): on the active `dev/vX.Y.Z` branch, if every file in `git diff --name-only origin/<branch>...HEAD` matches `paths-ignore` in `.github/workflows/beta.yml` (the source of truth), run `git push origin <branch>` (never force). If any other file is in that diff (an unpushed app commit), don't push; say a beta would be built and leave it for Hamza or `/sleep`. Never push `main`, `release/` or an already-shipped `dev/` branch.
- Run `git status -sb` and report whether it pushed or how many commits are ahead of origin.

## 7. Reply

Two or three short lines: the commit sha and what was recorded, anything left uncommitted and whose it is, and a line to paste into the next chat:

"Read the newest entry in context/JARVIS_HANDOFF.md and continue from its next step."
