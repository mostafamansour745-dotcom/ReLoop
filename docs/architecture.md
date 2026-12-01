# ReLoop — Architecture

**Status:** Approved direction (per Technical Decision Report + Architecture Review discussion)
**Scope:** Guides implementation. Does not define detailed API request/response schemas or code.
**Based on:** `ReLoop_PRD_Final.md` (v1.3) and `TECHNICAL_DECISIONS.md`.

---

## 1. High-Level System Architecture

```
React (Vite) SPA  ──JWT Bearer (Authorization header)──▶  ASP.NET Core Web API
                                                                │
                                                                ▼
                                                           PostgreSQL
```

Single backend service (monolith), single frontend SPA. No microservices, no separate BFF — not justified by the size or team of this project.

`GET /health` is a separate, unauthenticated endpoint for uptime monitoring.

---

## 2. Backend Architecture & Layer Responsibilities

**Pattern: Layered Architecture. No Repository pattern on top of EF Core, no Clean Architecture project split.**

Reasoning: `DbContext` already functions as EF Core's Repository + Unit of Work; an additional repository layer would be an abstraction over an abstraction with no practical benefit at this scale. Clean Architecture's multi-project separation is justified by multiple consumption surfaces or a large team — neither applies here. If the project grows enough to need that separation later, refactoring from a well-organized Layered structure (business logic already isolated in Services, not leaked into Controllers) is a reasonable future step, not a cost paid twice.

```
Controllers   → HTTP ↔ DTO mapping only; no business logic
Services      → All business logic (scheduling, ownership, validation)
Data (EF Core)→ DbContext + Migrations; no repository abstraction
Identity      → ASP.NET Core Identity (user store) + JWT issuance
```

**Central component:** `ReviewSchedulingService` — the only component allowed to mutate `Problem.Status / NextReviewDate / ReviewLevel`. Responsible for:
- Review result processing and schedule calculation.
- Undo eligibility checks and snapshot-based state restoration.
- Snooze processing.
- Setting the permanent `UndoLocked` flag on Archive.

---

## 3. Frontend Structure (High-Level)

```
src/
 ├── auth/        (login/register forms, in-memory token state, request interceptor)
 ├── problems/    (Problems list, Add/Edit, Archive, Archived list)
 ├── review/      (Review Queue, submit result, snooze, undo)
 └── shared/      (API client, route guards)
```

- Access token lives in React state only (no localStorage/sessionStorage).
- A 401 response redirects to Login; no silent token renewal (no refresh token in MVP).

---

## 4. Domain Model

### `Problem`
| Attribute | Notes |
|---|---|
| Id (PK) | |
| UserId (FK) | Ownership boundary |
| Name | required, max 200 chars |
| Source | free text, max 100 chars |
| Url | nullable; `http`/`https` only, max 500 chars |
| Status | enum: NotReviewed / CouldntSolve / SolvedWithHelp / SolvedIndependently |
| NextReviewDate | date-only |
| ReviewLevel | int (`0..4`); `0` = initial 7-day state, `1..4` = completed independent-success tiers `[14, 30, 60, 90]` clamped at `4` (no extra interval or fail-counter columns needed) |
| IsArchived | bool |
| CreatedAt | datetime |

### `ReviewHistory`
| Attribute | Notes |
|---|---|
| Id (PK) | |
| ProblemId (FK) | |
| Result | enum (same 3 outcomes) |
| ReviewedAt | date-only (client-supplied local date) |
| IsUndone | bool — set true when this attempt is undone; row is never deleted |
| UndoLocked | bool — set permanently true if an Archive occurs while this attempt is still the undoable one; never reset by Restore |
| PreviousStatus | snapshot of `Problem.Status` immediately before this attempt |
| PreviousReviewLevel | snapshot of `Problem.ReviewLevel` immediately before this attempt |
| PreviousNextReviewDate | snapshot of `Problem.NextReviewDate` immediately before this attempt |
| CreatedAt | datetime |

### `SnoozeHistory`
| Attribute | Notes |
|---|---|
| Id (PK) | |
| ProblemId (FK) | |
| SnoozedAt | date-only |
| PostponeDays | 7 / 14 / 30 |
| NewNextReviewDate | |
| CreatedAt | datetime |

**Constraints:**
- Every child row is reachable only through `ProblemId → Problem.UserId`; ownership is checked via one shared helper used by every service method, not re-implemented per endpoint.
- Recommended index: `Problems(UserId, IsArchived, NextReviewDate)` for the Review Queue query.

---

## 5. Database Design Considerations

- PostgreSQL via EF Core Migrations.
- `Status` / `Result`: represented as C# enums mapped to `int` columns — avoids database-level enum type migrations.
- `NextReviewDate`, `ReviewedAt`, `SnoozedAt`: `date` columns, not `timestamp`.
- No per-user timezone column; client-supplied local date is used as-is.

---

## 6. Main API Endpoints

Route names and full request/response schemas remain formally TBD per the PRD; the table below is a planning guide, not an approved contract.

| Endpoint | Responsibility |
|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | Identity + JWT issuance |
| `GET /api/problems` | Active problems for the current user |
| `GET /api/problems/archived` | Archived problems for the current user |
| `POST /api/problems` | Create a problem (accepts client local date) |
| `PUT /api/problems/{id}` | Edit Name/Source/Url only |
| `POST /api/problems/{id}/archive` | Archive; locks Undo if currently eligible |
| `POST /api/problems/{id}/restore` | Restore |
| `GET /api/review` | Review Queue, filtered by client-supplied local date |
| `POST /api/review/{id}/result` | Submit a review result |
| `POST /api/review/{id}/snooze` | Snooze an eligible due problem |
| `POST /api/review/{id}/undo` | Undo the latest eligible review |
| `GET /health` | Health check |

No logout endpoint — the token is discarded client-side only.

---

## 7. Authentication & Authorization Flow

1. Register/Login → ASP.NET Core Identity validates credentials → issues one JWT access token (no refresh token).
2. The frontend holds the token in memory only and sends it via `Authorization: Bearer`.
3. Every protected endpoint requires `[Authorize]` plus an explicit ownership check performed in the service layer.
4. Token expiry or any 401 response redirects the user to Login; there is no silent renewal.
5. Logout is purely a frontend action (clearing in-memory state); no backend endpoint is needed.

---

## 8. Important Request/Data Flows

**Submit Review**
```
Client → POST /api/review/{id}/result { result, localDate }
ReviewSchedulingService:
  1. Verify ownership and that the problem is not archived.
  2. Write a new ReviewHistory row, capturing Previous* snapshot from current Problem state.
  3. Compute new Status / ReviewLevel / NextReviewDate per the scheduling rules.
  4. Update Problem with the new values.
  5. Return canUndo: true in the response.
```

**Undo**
```
Client → POST /api/review/{id}/undo
ReviewSchedulingService:
  1. Load the latest ReviewHistory row for the problem.
  2. Reject if IsUndone = true or UndoLocked = true.
  3. Restore Problem.Status / ReviewLevel / NextReviewDate from the row's Previous* snapshot.
  4. Mark the row IsUndone = true.
```

**Archive**
```
Client → POST /api/problems/{id}/archive
ReviewSchedulingService:
  1. Set Problem.IsArchived = true.
  2. If the latest ReviewHistory row is still undoable (IsUndone = false, UndoLocked = false),
     set UndoLocked = true permanently (Restore does not reverse this).
```

---

## 9. Testing Strategy (High-Level)

- **Unit tests** concentrated on `ReviewSchedulingService`: progression math, Undo eligibility (including the UndoLocked/Archive/Restore interaction), Snooze date calculation.
- **Integration tests** for ownership isolation (a user cannot read or mutate another user's data).
- **Integration tests** for Review Queue filtering and the same-day status tie-break order.
- No automated E2E/UI testing in the MVP; manual verification of the small UI surface is sufficient at this scale.

---

## Open Items Not Covered Here (per PRD Section 11)

Exact API request/response schemas, local-date transport format, JWT expiration duration, password policy, deployment provider, and CORS topology remain to be decided at their respective implementation stages. None of them block this architecture.
