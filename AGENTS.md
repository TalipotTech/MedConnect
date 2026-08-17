# AGENTS.md — MedConnect / Suham.AI

> Agent-agnostic instructions. Works with GitHub Copilot, Cursor, Windsurf, Aider, Gemini CLI, etc.
> **Single source of truth: `CLAUDE.md` at the repo root.** This file exists so non-Claude agents
> pick up the same rules; if the two ever disagree, `CLAUDE.md` wins.

## For any AI coding agent working in this repo

1. **Read `CLAUDE.md` first.** It contains the project map, the phased mission, and the hard rules.
2. **Then read `docs/MIGRATION_PLAN.md`** for the currently active phase. Never work ahead of the active phase.
3. **Log every decision** that changes architecture, config shape, or dependencies in `docs/DECISIONS.md` (append-only, dated). This is the shared memory between Claude Code, Copilot, and any future agent — do not rely on chat history surviving.
4. **Preservation rules are absolute** (summary — full version in `CLAUDE.md` §3):
   - GCP deploy artifacts move to `deploy/gcp/`, never deleted
   - SQL Server migrations archive to `Migrations_SqlServer_Archive/`, never deleted
   - Provider choices (DB / AI / storage) are config flags, not code rewrites
   - No secrets in git; env-var overrides (`Section__Key`) drive all environments
5. **Verification gate**: `dotnet build` clean + API starts + login works for all 5 test roles before a phase is marked done in `docs/MIGRATION_PLAN.md`.

## Memory files (keep them current — they ARE the agent memory)

| File | Purpose | Update when |
|---|---|---|
| `CLAUDE.md` | Project context + rules | Architecture/rules change |
| `docs/MIGRATION_PLAN.md` | Phase checklist with ✅/⬜ status | A step completes |
| `docs/DECISIONS.md` | Append-only decision log (ADR-lite) | Any non-trivial choice is made |
| `docs/RUNBOOK.md` | How to run locally + deploy (created in Phase 0) | Commands change |

## Copilot-specific note

`.github/copilot-instructions.md` predates the restart (written Jan 21, 2026). It remains useful for
architecture detail, but where it conflicts with `CLAUDE.md` (e.g., SQL Server, Vertex AI, App Engine
deployment), `CLAUDE.md` reflects the current direction.
