# MEDISCRIBE_PORT.md — API-side scope of the Mediscribe → suhamai.com port

> Copy into the MedConnect repo's `docs/`. The full plan lives in the Mediscribe repo
> (`docs/PORT_PLAN.md`, `docs/API_CONTRACT.md`); this file is what the API agent needs.
> Whiteboard: https://claude.ai/artifact/1DiQ71rCjFiwf6geHX2pjH

## What the API gains

| Phase | Area | Endpoints |
|---|---|---|
| M3 | Assist (AI) | `POST /api/v1/assist/{analyze,chat,consensus,demographics,careplan,video-summary}` |
| M5 | Directory | `GET /api/v1/directory/{doctors,facilities,specialties}` + import tool |
| M6 | Accounts | `POST /api/v1/assist/claim` |
| M7 | Lens data | `/api/v1/lens/{patients,documents,feedback}` |

## Rules specific to this work

- Start only after the Railway deploy (MIGRATION_PLAN Phase 4) is green.
- Prompts from Mediscribe's `server.ts` are copied verbatim into `Prompts/Assist/*.md` resources.
- Response JSON matches the Express routes exactly (parity fixtures in the Mediscribe repo `docs/baseline/`).
- Assist endpoints are `[AllowAnonymous]` but capped per device + IP; caps come from config.
- New Mongo collections: `assist_analyses`, `analysis_feedback`. New Postgres: specialty taxonomy,
  directory import columns (`source`, `verification_status`, `last_verified_at`) — via EF migrations,
  plus production scripts under `DBScripts/<year>/<MMM-YY>/`.
- Model ids from config (`Gemini:AssistFlashModel`, `Gemini:AssistProModel`), allow-listed.
- The MedConnect Flutter app keeps working throughout — no breaking changes to existing endpoints.
