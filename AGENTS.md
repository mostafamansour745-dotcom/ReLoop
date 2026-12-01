# AGENTS.md — ReLoop Engineering & Agent Instructions

This file defines mandatory rules for AI coding agents working in the ReLoop repository.

**Authoritative documents:**
- `docs/ReLoop_PRD_Final.md` (v1.3 — approved product behavior & MVP scope)
- `docs/TECHNICAL_DECISIONS.md` (approved engineering decisions)
- `docs/architecture.md` (approved architecture & domain model)

Do not invent requirements, expand MVP scope, or alter approved architecture.

---

## 1. Project Overview & Approved Technology Stack

ReLoop is a coding-problem review web application where users save problems they struggled with and revisit them on a performance-based spaced schedule.

- **Backend:** C#, ASP.NET Core Web API (single monolith), Entity Framework Core, ASP.NET Core Identity
- **Database:** PostgreSQL (`Neon`)
- **Frontend:** React + Vite + **TypeScript** (SPA, currently hosted on Cloudflare Workers for demo)
- **API Docs & Ops:** OpenAPI (`/openapi/v1.json` in Development), `GET /health`, Git & GitHub; temporary demo backend via Cloudflare Quick Tunnel (permanent free backend hosting undecided; Render/Railway and UptimeRobot are not used)

**Explicitly Out of Scope (Do Not Implement):**
Notes/explanations, tags/categories, analytics/dashboards, streaks/gamification, AI features, notifications/reminders, social features, mobile apps, platform auto-importing, adaptive scheduling algorithms, dedicated user-facing Review History or Snooze History screens, hard/permanent problem deletion, and multi-step/chained Undo.

---

## 2. Architecture Rules & Boundaries

- **System Topology:** Single ASP.NET Core Web API monolith + single React (Vite + TypeScript) SPA. No microservices and no separate BFF.
- **Backend Layered Architecture:**
  - `Controllers/`: HTTP ↔ DTO mapping only. **Never put business logic in controllers.**
  - `Services/`: All business logic (scheduling, validation, ownership verification).
  - `Data/`: EF Core `DbContext` and Migrations. **Do not add a Repository pattern on top of EF Core**, and **do not split into Clean Architecture projects**.
  - `Identity/`: ASP.NET Core Identity user store and JWT issuance.
- **Centralized State Authority:** `ReviewSchedulingService` is the **only** component allowed to mutate `Problem.Status`, `Problem.NextReviewDate`, `Problem.ReviewLevel`, `Problem.IsArchived`, and `ReviewHistory.IsUndone` / `ReviewHistory.UndoLocked`. Never bypass it from controllers or other services.
- **Shared Ownership Check:** Enforce user ownership (`ProblemId -> Problem.UserId`) through one shared service helper used across all service methods—never duplicate ownership checks per endpoint.
- **Frontend Structure:** Organize under:
  - `src/auth/` (login/register forms, in-memory token state, request interceptor)
  - `src/problems/` (Problems list, Add/Edit, Archive, Archived list)
  - `src/review/` (Review Queue, submit result, snooze, undo)
  - `src/shared/` (API client, route guards, shared types)

---

## 3. Coding Conventions

- Keep implementations minimal, readable, and strictly scoped to the MVP.
- Define domain constants in a single shared place—never duplicate magic numbers:
  - Progression intervals: `[14, 30, 60, 90]` (days, clamped at `90`)
  - Initial review offset: `7` days
  - Snooze options: `7`, `14`, `30` days
  - Field limits: `Name` (required, max 200), `Source` (required free text, max 100), `Url` (optional, max 500)
- **Backend (C#):** Follow standard C#/.NET conventions (`PascalCase` for types/methods/properties, `camelCase` for locals/parameters, `*Async` for async methods). Keep `ReviewSchedulingService` logic decoupled from HTTP types (`HttpContext`, `IActionResult`, etc.).
- **Frontend (TypeScript + React):** Use strict TypeScript types/interfaces for API DTOs and domain enums (`Status`, `Result`) rather than `any`; use standard functional components and hooks.

---

## 4. Database & Entity Framework Core Rules

- Use **PostgreSQL via EF Core Migrations** (`DbContext` directly).
- Map C# enums (`Status`, `Result`) to **`int` columns**—do not use database-level enum types.
- Store `Problem.NextReviewDate`, `ReviewHistory.ReviewedAt`, and `SnoozeHistory.SnoozedAt` as **`date` columns** (date-only, no time component). Do not add a per-user timezone column.
- **Denormalized State (`Problems`):** `Status`, `NextReviewDate`, and `ReviewLevel` are stored directly on `Problems` for fast Review Queue queries. Add a composite index on `Problems(UserId, IsArchived, NextReviewDate)`.
- **Preserve History (`ReviewHistory`):**
  - **Never delete `ReviewHistory` rows.** Undone attempts remain stored with `IsUndone = true`.
  - Every query determining valid review state must filter `IsUndone = false` in one centralized place.
  - Store `PreviousStatus`, `PreviousReviewLevel`, and `PreviousNextReviewDate` snapshots on every `ReviewHistory` row to support exact Undo restoration.
  - Store `UndoLocked` (`bool`) on `ReviewHistory` as the **single unified Undo-lock flag**: set it permanently to `true` on the latest eligible review (`IsUndone = false`, `UndoLocked = false`) whenever either **`Archive`** or **`Snooze`** occurs; **never reset on `Restore`**.
- **Separate Snooze Storage (`SnoozeHistory`):** Record every snooze in `SnoozeHistory` (`SnoozedAt`, `PostponeDays`, `NewNextReviewDate`). Never mix snooze records into `ReviewHistory`, and do not query `SnoozeHistory` to evaluate Undo eligibility (use `UndoLocked` instead).
- **No Hard Delete:** Archive and Restore replace permanent deletion.

---

## 5. API Development Rules

- Expose `GET /health` as an unauthenticated endpoint for uptime monitoring.
- **Do not implement** `DELETE /api/problems/{id}` or `POST /api/auth/logout`.
- Document all endpoints with Swagger / OpenAPI.
- **Client Local Date:** Date-producing and due-filtering operations (problem creation, Review Queue, review submission, snooze) must use the client-supplied local date as-is, without server timezone conversion.
- **Enforce Core Domain Rules in `ReviewSchedulingService`:**
  - **Create:** `Status = NotReviewed`, `ReviewLevel = 0`, `NextReviewDate = localDate + 7 days`.
  - **Edit:** Update `Name`, `Source`, `Url` only; do not create history or alter schedule/progression.
  - **Archived Problems:** Reject `Edit`, `Review`, `Snooze`, and `Undo` while `IsArchived = true` (must be restored first). Exclude archived problems from active lists and the Review Queue.
  - **Review Queue:** Active problems (`IsArchived = false`) with `NextReviewDate <= clientLocalDate`, sorted by `NextReviewDate` ASC, then status priority: `NotReviewed` → `Couldn't solve` → `Solved with help` → `Solved independently`.
  - **Review Outcomes & Early/Same-Day Review:**
    - `SolvedIndependently`: schedule `localDate + intervals[ReviewLevel]` and increment `ReviewLevel` (clamped after reaching the 90-day tier).
    - `SolvedWithHelp`: schedule `localDate + max(currentInterval / 2, 7)` days (7→7, 14→7, 30→15, 60→30, 90→45); keep `ReviewLevel` unchanged.
    - `CouldntSolve`: schedule `localDate + 3` days on first failure, or `localDate + 7` days on repeated consecutive failure (`Status == CouldntSolve`); reset `ReviewLevel` to `0`.
    - Early reviews (`Review Now`) and multiple attempts on the same day are allowed; each attempt creates a `ReviewHistory` row and recalculates from the actual review date.
  - **Snooze:** Allowed **only for active, due problems** (`7`, `14`, or `30` days from `localDate`). Sets `UndoLocked = true` on the latest undoable `ReviewHistory` row (if any), writes to `SnoozeHistory`, and updates `NextReviewDate` without changing `Status` or `ReviewLevel`.
  - **Undo:** Single-step only on the latest `ReviewHistory` row. Restore `Status`, `ReviewLevel`, and `NextReviewDate` from `Previous*` snapshot and set `IsUndone = true`. Reject Undo if the problem is archived or if the latest review row has `IsUndone = true` or `UndoLocked = true`.

---

## 6. Authentication & Security Requirements

- Use ASP.NET Core Identity for password hashing (never store plain-text passwords).
- Use **JWT Bearer authentication** with a **single access token** and **no refresh token**.
- **Frontend Token Storage:** Store the JWT access token in **React in-memory state only**. **Never** store it in `localStorage`, `sessionStorage`, or cookies.
- On token expiration or any `401` response, redirect to Login (no silent renewal). Logout clears frontend memory state.
- Apply `[Authorize]` to all protected endpoints and enforce owner isolation in the service layer for active problems, archived problems, and all review/snooze data.
- Validate `Problem.Url` on the backend to permit **`http` and `https` schemes only** (never fetch URLs server-side). Render external problem links in React with `rel="noopener noreferrer"`.
- Validate all incoming payloads, avoid exposing sensitive internals in API error responses, store secrets in environment variables / user secrets (never commit secrets), and enforce HTTPS + configured CORS in production.

---

## 7. Testing Requirements

- **Unit Tests (Primary Focus — `ReviewSchedulingService`):**
  - Initial problem state and `+7` day scheduling.
  - Progression math (`14 → 30 → 60 → 90` cap), `SolvedWithHelp` level preservation, `CouldntSolve` reset to `0`.
  - Early reviews and multiple same-day review attempts.
  - Snooze calculation (`7 / 14 / 30` from `localDate`), due-only restriction, `UndoLocked = true` on latest review, and no effect on `ReviewLevel` or `ReviewHistory`.
  - Undo eligibility, snapshot restoration, `IsUndone` marking, `UndoLocked` permanence across Archive/Restore and Snooze, and rejection of chained Undo or Undo after a newer review.
- **Integration Tests:**
  - User data isolation / ownership enforcement (users cannot read or mutate another user's active, archived, or review/snooze data).
  - Unauthenticated requests rejected (`401`).
  - Review Queue filtering (`!IsArchived`, `NextReviewDate <= date`) and exact tie-break ordering.
- **UI Verification:** No automated E2E/UI test suite is required in the MVP; verify UI behavior manually against `docs/ReLoop_PRD_Final.md` Section 10.
- Do not consider any task complete without running the relevant test suite and verifying it passes.

---

## 8. Git & Change Management Rules

- Commit directly to `main` using **Conventional Commits** (`feat:`, `fix:`, `chore:`, `test:`, `docs:`, `refactor:`), keeping commits small and scoped to one logical task.
- Use a separate branch only for major or experimental changes (e.g., changing the auth mechanism) until the work stabilizes.
- Never commit secrets, connection strings, JWT signing keys, `.env` files, or build artifacts.
- Do not edit `docs/ReLoop_PRD_Final.md`, `docs/TECHNICAL_DECISIONS.md`, or `docs/architecture.md` without explicit Product Owner approval.
- Verify `git status` and `git diff` before committing to avoid unintended or out-of-scope changes.

---

## 9. Handling Unclear Requirements & Unresolved Decisions

If a task touches any `TBD` item or unspecified behavior, **stop and ask the Project Owner before implementing**. Never guess or silently finalize an open contract.

Known unresolved items from the approved docs that must be confirmed before implementing the affected feature:
1. Exact API route names, HTTP methods (where unfixed), and full request/response schemas (including Archive, Restore, Review Queue, Review Submit, Snooze, and Undo).
2. Exact transport format and parameter/property name for the client's local date (`YYYY-MM-DD`).
3. JWT access-token expiration duration and detailed password policy.
4. Tie-breaker order in Review Queue when both `NextReviewDate` and `Status` priority are equal.
5. Archived Problems default sort order, layout details, and exact Undo UI placement/presentation.
6. Permanent free backend hosting provider and final always-on CORS origin topology (current demo uses Cloudflare Workers `https://reloop.mostafamansour745.workers.dev` + Neon PostgreSQL + local API via Cloudflare Quick Tunnel; Render/Railway cancelled).
