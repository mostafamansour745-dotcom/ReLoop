# ReLoop — Implementation Tasks

**Status:** Draft for Product Owner Review  
**Version:** Revised after dependency review  
**Purpose:** Practical implementation roadmap for the approved ReLoop MVP.

## Source of truth

- `docs/ReLoop_PRD_Final.md` — approved product behavior and MVP scope.
- `docs/TECHNICAL_DECISIONS.md` — approved technical decisions.
- `docs/architecture.md` — approved architecture and domain model.
- `AGENTS.md` — mandatory engineering and agent instructions.

If documents conflict, do not silently choose one. Stop and obtain Product Owner clarification before implementing the affected behavior.

## Implementation rules

- Build the approved MVP only. Do not add features.
- Keep the backend as one ASP.NET Core Web API monolith and the frontend as one React + Vite + TypeScript SPA.
- Use the approved Layered Architecture: Controllers, Services, Data, and Identity.
- Do not add a Repository layer, Clean Architecture project split, microservices, BFF, or unnecessary state-management framework.
- Controllers perform HTTP/DTO mapping only. Business logic belongs in Services.
- `ReviewSchedulingService` is the single authority for approved problem/review state transitions.
- Use EF Core `DbContext` directly.
- Use strict TypeScript types; avoid `any`.
- Every task must satisfy its acceptance criteria and relevant tests before it is marked complete.
- Any unresolved TBD blocks only the task or feature that depends on it, not unrelated local development.
- Use focused Conventional Commits. Review `git diff` and `git status` before committing.
- Do not edit approved source documents without explicit Product Owner approval.

---

# Milestone 0 — Implementation Readiness

**Goal:** Prepare the repository and resolve only the decisions needed at each implementation stage, without making deployment or UI details block local development.

### Task 0.1a — Resolve Early Implementation Contracts

**Goal:** Resolve decisions required before implementing the affected backend foundations and API operations.

**Expected outcome:** An approved implementation-contract note covering:
- Exact API routes, HTTP methods, and request/response DTOs for MVP operations.
- Client local-date transport format and parameter/property naming.
- JWT access-token expiration.
- ASP.NET Core Identity password policy.

**Dependencies:** None.

**Acceptance criteria:**
- Each item above has an explicit Product Owner-approved value.
- API contracts cover registration/login, problem operations, Review Queue, review result, Snooze, Undo, Archive, Restore, and health check.
- The local-date contract is consistent across problem creation, Review Queue, review submission, and Snooze.
- JWT expiration and password policy are explicit before implementing Identity/JWT.
- No route, schema, expiration, or password rule is silently invented by an agent.
- Decisions are recorded in the appropriate implementation contract; approved source documents are changed only with owner approval.

**Relevant documents:**
- `ReLoop_PRD_Final.md` (especially Sections 7, 10, and 11)
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 0.1b — Resolve Deployment Decisions

**Goal:** Resolve production-only hosting and cross-origin configuration when deployment work is approaching.

**Expected outcome:** Approved deployment provider and production frontend/backend origin topology.

**Dependencies:** None. This task is intentionally independent of local development.

**Acceptance criteria:**
- **Original plan (cancelled):** Render or Railway (Render required credit-card verification; Railway lacks a permanent free tier).
- **Current demo setup:** `Neon` PostgreSQL (database), `Cloudflare Workers` (`https://reloop.mostafamansour745.workers.dev`, frontend), and local ASP.NET Core API exposed via `Cloudflare Quick Tunnel`.
- **Unresolved future decision:** Permanent free backend hosting provider (deferred; does not block local development or demo).
- Production frontend origin(s) and allowed CORS origins are documented.
- Unresolved deployment choices do not block Milestones 0–4 or local development.

**Relevant documents:**
- `ReLoop_PRD_Final.md` (Section 7)
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 0.2 — Reconcile Implementation-Critical Document Details

**Goal:** Verify that approved documents describe the same implementation behavior before coding begins.

**Expected outcome:** A concise discrepancy log with any required owner-approved clarification.

**Dependencies:** None for the review itself; implementation of affected behavior is blocked until discrepancies are resolved.

**Acceptance criteria:**
- Review `UndoLocked` behavior across Snooze, Archive, and Restore is explicitly consistent.
- The `ReviewSchedulingService` responsibilities and fields it may mutate are consistent across architecture and agent instructions.
- The review-history snapshot fields and `UndoLocked` field are represented consistently.
- Any discrepancy in approved documents is raised to the Product Owner; no document is silently rewritten.
- This task does not wait for deployment-only decisions in Task 0.1b.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`
- `ReLoop_PRD_Final.md`

### Task 0.3 — Initialize Repository Structure

**Goal:** Create the minimum repository structure for the approved system.

**Expected outcome:**
- ASP.NET Core Web API project.
- React + Vite + TypeScript project.
- Clear separation between backend and frontend.
- Approved project documents stored in the agreed documentation location.

**Dependencies:** Task 0.2.

**Acceptance criteria:**
- Both projects can be started locally.
- Frontend and backend build successfully.
- No unnecessary projects, services, or architectural layers are introduced.
- `.gitignore` excludes build artifacts, local secrets, and environment files.
- The repository structure follows `architecture.md` and `AGENTS.md`.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

---

# Milestone 1 — Backend Foundation & Database

**Goal:** Establish the backend structure, local development configuration, and persistent data model.

### Task 1.1 — Configure ASP.NET Core Backend

**Goal:** Prepare the Web API application and its basic configuration.

**Expected outcome:**
- Layered folder structure: Controllers, Services, Data, Identity.
- Dependency Injection configuration.
- Environment-based configuration.
- Swagger/OpenAPI setup.
- Local development CORS policy for the React development origin.

**Dependencies:** Task 0.3.

**Acceptance criteria:**
- Backend starts successfully.
- Swagger is accessible in development.
- Local frontend origin can call the backend during development.
- CORS is restricted to the configured local development origin; production CORS remains separate.
- No business logic exists in Controllers.
- No Repository abstraction or Clean Architecture project split is introduced.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

### Task 1.2 — Configure PostgreSQL and EF Core

**Goal:** Establish database connectivity and EF Core.

**Expected outcome:**
- PostgreSQL connection.
- EF Core `DbContext`.
- PostgreSQL provider and migration tooling configuration.

**Dependencies:** Task 1.1.

**Acceptance criteria:**
- Backend connects to the local development database.
- A migration can be generated and applied.
- Database configuration does not expose committed secrets.
- EF Core `DbContext` is used directly; no Repository layer is added.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 1.3 — Implement Domain Entities and Enums

**Goal:** Create the approved persistence model after implementation-critical document alignment.

**Expected outcome:**
- `Problem`
- `ReviewHistory`
- `SnoozeHistory`
- Required status/result enums.
- Required relationships, ownership fields, and snapshot fields.

**Dependencies:** Tasks 1.2 and 0.2.

**Acceptance criteria:**
- Entity fields match the approved domain model.
- `Status` and `Result` enums map to integer database columns.
- `NextReviewDate`, `ReviewedAt`, and `SnoozedAt` use date-only database columns.
- `ReviewHistory` includes `IsUndone`, `UndoLocked`, `PreviousStatus`, `PreviousReviewLevel`, and `PreviousNextReviewDate`.
- `SnoozeHistory` is separate from `ReviewHistory`.
- `Problem` includes the approved current-state, ownership, and archive fields.
- No user-facing history feature is added.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`
- `ReLoop_PRD_Final.md`

### Task 1.4 — Create Initial Database Migration

**Goal:** Create the initial database schema.

**Expected outcome:** A working initial EF Core migration.

**Dependencies:** Task 1.3.

**Acceptance criteria:**
- Migration applies successfully to an empty database.
- Tables, foreign keys, and required indexes are created.
- The composite index on `Problems(UserId, IsArchived, NextReviewDate)` is present.
- Database schema matches the approved entities.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

### Task 1.5 — Add Health Check Endpoint

**Goal:** Expose the basic service health endpoint.

**Expected outcome:** `GET /health`.

**Dependencies:** Task 1.1.

**Acceptance criteria:**
- Endpoint is unauthenticated.
- Endpoint returns a successful health response when the application is healthy.
- Endpoint is documented where appropriate.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

---

# Milestone 2 — Authentication & Problem Management

**Goal:** Make the application usable for authenticated users and basic problem management.

### Task 2.1 — Configure ASP.NET Core Identity

**Goal:** Set up user management and secure password handling.

**Expected outcome:**
- Identity user store.
- Password hashing through ASP.NET Core Identity.
- Approved password policy.

**Dependencies:** Tasks 1.2 and 0.1a.

**Acceptance criteria:**
- Passwords are never stored in plain text.
- Password policy follows the approved decision from Task 0.1a.
- User records persist correctly.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `AGENTS.md`

### Task 2.2 — Implement JWT Authentication

**Goal:** Issue and validate JWT access tokens.

**Expected outcome:**
- Registration and login backend flows.
- JWT Bearer authentication configuration.
- Token expiration follows the approved decision.

**Dependencies:** Task 2.1 and Task 0.1a.

**Acceptance criteria:**
- Valid credentials can authenticate.
- Invalid credentials are rejected.
- Protected endpoints reject unauthenticated requests.
- One access token is used; no refresh token is implemented.
- JWT expiration follows the approved value.
- No backend logout endpoint is introduced.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 2.3 — Implement Shared Ownership Verification

**Goal:** Establish one shared ownership-checking mechanism.

**Expected outcome:** A reusable service-level helper for checking access to a user's Problem and related records.

**Dependencies:** Task 1.3.

**Acceptance criteria:**
- Ownership is checked through the shared helper.
- A user cannot access another user's problem.
- Related review and snooze records are protected through their parent Problem.
- Ownership logic is not duplicated across controllers or service methods.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

### Task 2.4 — Implement Problem Creation

**Goal:** Allow authenticated users to add problems.

**Expected outcome:** Problem creation service and API operation.

**Dependencies:** Tasks 2.2, 2.3, 0.1a, and 3.1. Task 3.1 (`ReviewSchedulingService` Foundation) must be implemented before this task even though it is grouped under Milestone 3 — initial Status/ReviewLevel/NextReviewDate values are state this service owns and must be the only code path that sets them.

**Acceptance criteria:**
- Required Name and Source validation follows approved field constraints.
- Optional URL validation accepts only HTTP/HTTPS schemes.
- Initial Status is `NotReviewed`.
- Initial ReviewLevel is `0`.
- NextReviewDate is calculated as client local date + 7 days.
- These initial values are set through `ReviewSchedulingService`, not directly in the controller or a separate code path.
- Problem ownership is assigned to the authenticated user.
- No review history is created during initial creation.
- Request shape and local-date transport match the approved API contract.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 2.5 — Implement Active Problems Listing and Editing

**Goal:** Allow users to view and edit their active problems.

**Expected outcome:**
- Active Problems listing.
- Problem details retrieval where required by the approved UI.
- Editing Name, Source, and URL only.

**Dependencies:** Task 2.4.

**Acceptance criteria:**
- Only the current user's active problems are returned.
- Archived problems are excluded.
- Editing does not change Status, ReviewLevel, or NextReviewDate.
- Editing does not create ReviewHistory records.
- Archived problems cannot be edited until restored.
- Response fields needed by the Problems screen are defined in the approved API contract.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `architecture.md`
- `AGENTS.md`

---

# Milestone 3 — Review Engine & API

**Goal:** Implement and test the core value of ReLoop: review scheduling and state transitions.

### Task 3.1 — Implement ReviewSchedulingService Foundation

**Goal:** Establish the central service for review-related state transitions.

**Note on sequencing:** Although grouped under Milestone 3 for organizational clarity, this task must be implemented immediately after Task 2.3 and before Task 2.4 — Problem creation (Task 2.4) depends on this service existing.

**Expected outcome:**
- `ReviewSchedulingService`.
- Shared scheduling constants.
- Integration with ownership verification and EF Core.

**Dependencies:** Tasks 1.3 and 2.3.

**Acceptance criteria:**
- Review-related state changes go through this service.
- Controllers do not contain scheduling logic.
- Progression intervals `[14, 30, 60, 90]`, initial offset `7`, and Snooze options `[7, 14, 30]` are defined once.
- Service logic is independent of HTTP-specific types.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`
- `TECHNICAL_DECISIONS.md`

### Task 3.2 — Implement Review Result Scheduling

**Goal:** Implement the approved review progression rules.

**Expected outcome:** A service operation that processes each review outcome and updates the current Problem state.

**Dependencies:** Task 3.1.

**Acceptance criteria:**
- Solved independently follows `14 → 30 → 60 → 90` days (`ReviewLevel` `0 → 4`).
- Progression is capped at 90 days (`ReviewLevel` clamped at `4`).
- Solved with help schedules `max(7, currentInterval / 2)` days based on the preserved `ReviewLevel` (`7, 7, 15, 30, 45`), preserves `ReviewLevel`, and sets `Status = SolvedWithHelp`.
- Couldn't solve schedules `3` days on first failure (`Status != CouldntSolve`) or `7` days on repeated consecutive failure (`Status == CouldntSolve`), and resets `ReviewLevel` to `0`.
- Every attempt creates a ReviewHistory record.
- Previous state snapshots are captured before mutation.
- Schedule calculation uses the actual client-supplied review date.
- Archived problems cannot be reviewed.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 3.3 — Implement Early Review and Same-Day Attempts

**Goal:** Support early reviews and multiple attempts on the same day.

**Expected outcome:** Review operations can be performed regardless of the original due date, using the actual supplied local date.

**Dependencies:** Task 3.2.

**Acceptance criteria:**
- Early review is allowed.
- Multiple attempts on the same day are allowed.
- Every attempt is retained in ReviewHistory.
- The latest non-undone attempt determines the current state and schedule.
- The problem does not remain due based on its old schedule after a review is submitted.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `AGENTS.md`

### Task 3.4 — Implement Snooze

**Goal:** Allow users to postpone eligible due problems.

**Expected outcome:** Snooze service operation and SnoozeHistory persistence.

**Dependencies:** Tasks 3.1 and 0.2.

**Acceptance criteria:**
- Snooze is available only for active, due problems.
- Supported postponement values are 7, 14, and 30 days.
- New NextReviewDate is calculated from the supplied local date.
- Status and ReviewLevel remain unchanged.
- A SnoozeHistory record is created.
- Snooze sets `UndoLocked = true` on the latest eligible review according to the approved unified lock rule.
- Archived problems cannot be snoozed.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 3.5 — Implement Undo

**Goal:** Support single-step Undo of the latest eligible review.

**Expected outcome:** Undo service operation based on saved state snapshots.

**Dependencies:** Tasks 3.2 and 0.2.

**Acceptance criteria:**
- Only the latest eligible review can be undone.
- Previous Status, ReviewLevel, and NextReviewDate are restored exactly.
- The review row is marked `IsUndone = true`; it is never deleted.
- Chained Undo is rejected.
- Undo after a newer review is rejected.
- Undo is rejected when the latest review has `UndoLocked = true`.
- Archive and Snooze permanently lock the latest eligible review; Restore does not clear the lock.
- Archived problems cannot be undone.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 3.6 — Implement Review Queue Query

**Goal:** Return the problems due for review using a consistent problem summary shape.

**Expected outcome:** Review Queue service operation and API endpoint.

**Dependencies:** Tasks 2.4, 2.5, 3.2, and 0.1a.

**Acceptance criteria:**
- Only active problems are included.
- NextReviewDate must be less than or equal to the supplied client local date.
- Problems are sorted by NextReviewDate ascending.
- For equal due dates, priority is `NotReviewed` → `CouldntSolve` → `SolvedWithHelp` → `SolvedIndependently`.
- Any remaining tie-break behavior is explicitly resolved before this task is implemented.
- Review Queue response uses a consistent problem summary contract with the active Problems listing where fields overlap.
- Each returned problem includes a `canUndo` indicator reflecting current Undo eligibility (`IsUndone = false` and `UndoLocked = false` on its latest review).
- Ownership isolation is enforced.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `architecture.md`
- `AGENTS.md`

### Task 3.7 — Implement Archive and Restore

**Goal:** Allow users to archive and restore problems without permanent deletion.

**Expected outcome:** Archive and Restore service operations and API endpoints.

**Dependencies:** Tasks 2.4, 3.1, and 0.1a.

**Acceptance criteria:**
- Archived problems disappear from active lists and Review Queue.
- Restore makes the problem active again.
- Status, ReviewLevel, NextReviewDate, and review history are preserved.
- If the next review date has passed, the restored problem is due.
- Archive applies the approved Undo lock behavior.
- Restore does not clear an existing `UndoLocked` flag.
- No hard-delete endpoint or operation is implemented.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 3.8 — Add Review Engine Unit Tests

**Goal:** Verify scheduling and state-transition correctness.

**Expected outcome:** Focused automated unit tests for `ReviewSchedulingService`.

**Dependencies:** Tasks 3.2–3.7.

**Acceptance criteria:**
- Initial state and +7-day schedule are tested.
- Progression and reset behavior are tested.
- Early and same-day review behavior is tested.
- Snooze options and due-only restriction are tested.
- Undo snapshots, eligibility, and locking behavior are tested.
- Archive/Restore behavior is tested.
- Relevant tests pass.

**Relevant documents:**
- `AGENTS.md`
- `architecture.md`
- `ReLoop_PRD_Final.md`

### Task 3.9 — Complete API Contracts and Integration Tests

**Goal:** Expose the required MVP operations through documented API endpoints.

**Expected outcome:**
- Required Controllers and DTOs.
- Swagger/OpenAPI documentation.
- Integration tests for protected operations.

**Dependencies:** Tasks 2.2–2.5 and 3.2–3.7.

**Acceptance criteria:**
- API routes and schemas match the approved implementation contracts.
- Controllers perform HTTP/DTO mapping only.
- Protected operations require authentication.
- Cross-user access is rejected.
- Active and archived data are isolated correctly.
- Review Queue filtering and ordering are tested.
- `canUndo` is present and accurate in Review Queue and Problems responses.
- Field validation is tested: URL scheme rejection, Name/Source/Url length limits, and rejection of Edit/Review/Snooze/Undo on an archived problem.
- Unauthenticated requests return 401.
- No hard-delete or backend logout endpoint is introduced.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`
- `TECHNICAL_DECISIONS.md`
- `ReLoop_PRD_Final.md`

---

# Milestone 4 — Frontend MVP

**Goal:** Deliver the smallest complete user interface for the approved product.

### Task 4.1 — Initialize Frontend Structure and Shared API Client

**Goal:** Prepare the React application and API communication layer.

**Expected outcome:**
- React + Vite + TypeScript structure.
- `auth/`, `problems/`, `review/`, and `shared/` folders.
- Typed API client and shared domain types.

**Dependencies:** Task 0.3.

**Acceptance criteria:**
- Frontend builds successfully.
- API base URL is configured without hardcoding production secrets.
- DTOs and enums use strict TypeScript types.
- No unnecessary state-management framework is introduced.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

### Task 4.2 — Implement Authentication UI and In-Memory Token State

**Goal:** Allow users to register, log in, and log out.

**Expected outcome:**
- Login and registration forms.
- In-memory token state.
- Authorization request interceptor.
- Protected route handling.

**Dependencies:** Tasks 2.2 and 4.1.

**Acceptance criteria:**
- Successful login stores the access token in React memory only.
- Token is sent using the Bearer Authorization header.
- No localStorage, sessionStorage, or cookie token storage is used.
- A 401 response redirects to Login.
- Logout clears in-memory authentication state.
- Local browser-to-API requests work with the development CORS configuration from Task 1.1.

**Relevant documents:**
- `architecture.md`
- `AGENTS.md`

### Task 4.3 — Implement Problems UI

**Goal:** Allow users to manage their active problems.

**Expected outcome:**
- Problems list.
- Add Problem form.
- Edit Problem form.
- Archive action.
- Review Now action.

**Dependencies:** Tasks 2.4, 2.5, 3.7, and 4.1.

**Acceptance criteria:**
- Users can add and view their problems.
- Users can edit only Name, Source, and URL.
- Validation errors are understandable.
- Archive is available through the approved interaction.
- Review Now navigates into the same review-submission action implemented in Task 4.4; it does not duplicate review logic in this screen.
- Problem URL links use `rel="noopener noreferrer"` and open in a new tab.
- No notes, tags, analytics, or unrelated controls are added.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `architecture.md`
- `AGENTS.md`

### Task 4.4 — Implement Review Queue and Review UI

**Goal:** Allow users to review due problems and submit outcomes.

**Expected outcome:**
- Review Queue screen.
- Review outcome actions.
- Snooze interaction.
- Undo interaction.
- Display of the newly calculated next review date after submission.

**Dependencies:** Tasks 3.2–3.6 and 4.1.

**Acceptance criteria:**
- Queue displays only the returned due problems.
- All three review outcomes are available.
- The review-submission action used here is the same one Task 4.3's Review Now entry point calls; there is one implementation, not two.
- Snooze is available only for eligible due problems.
- Undo is shown/enabled only when the backend indicates eligibility (`canUndo` from the API).
- Exact Undo UI placement/presentation is resolved before implementation.
- All client-supplied dates use the device's local date (`YYYY-MM-DD`), never a UTC-derived date.
- The interface does not create a dedicated Review History screen.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `architecture.md`
- `AGENTS.md`

### Task 4.5 — Implement Archived Problems UI

**Goal:** Allow users to view and restore archived problems.

**Expected outcome:** Archived Problems screen.

**Dependencies:** Task 3.7 and Task 4.1.

**Acceptance criteria:**
- Archived problems are displayed separately from active problems.
- Restore action works.
- Archived problems cannot be edited or reviewed until restored.
- Archived-list layout and default sorting are resolved before implementation.
- No permanent deletion option is presented.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `architecture.md`
- `AGENTS.md`

### Task 4.6 — Connect and Verify the Complete Frontend Flow

**Goal:** Verify the main product journey using the real backend API.

**Expected outcome:** A connected frontend that uses the real backend API.

**Dependencies:** Tasks 4.2–4.5 and 3.9.

**Acceptance criteria:**
- Register → Login → Add Problem works.
- Active Problems listing works.
- Early Review and due Review work.
- Review outcomes update the displayed schedule.
- Snooze and Undo behave according to backend eligibility.
- Archive and Restore work.
- Loading, empty, and API error states are handled clearly.
- No mock data is required for the normal MVP flow.
- Manual UI verification is completed; no automated E2E framework is added.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `AGENTS.md`

---

# Milestone 5 — Deployment & Final Verification

**Goal:** Publish and verify the approved MVP.

### Task 5.1 — Finalize Production Configuration

**Goal:** Prepare safe production configuration after deployment decisions are approved.

**Expected outcome:**
- Production database configuration.
- Environment-based secrets.
- HTTPS and production CORS configuration.

**Dependencies:** Tasks 0.1b, 3.9, and 4.6.

**Acceptance criteria:**
- Deployment provider and production origins are approved.
- No secrets are committed.
- Production configuration uses environment variables or the hosting provider's secret management.
- HTTPS is enabled.
- CORS allows only the approved production frontend origin(s).

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

### Task 5.2 — Deploy Database, Frontend, and Demo Backend

**Goal:** Publish the application for public demo verification (and future permanent backend hosting).

**Expected outcome:** Neon PostgreSQL migrated, Cloudflare Workers frontend live, and backend reachable over HTTPS.

**Dependencies:** Task 5.1.

**Acceptance criteria:**
- Neon PostgreSQL database is provisioned and EF Core migrations are applied (`20261130230920_InitialCreate`).
- Frontend is deployed on Cloudflare Workers (`https://reloop.mostafamansour745.workers.dev`).
- Backend is reachable over HTTPS (currently via Cloudflare Quick Tunnel; permanent backend host remains an unresolved future decision).
- Frontend communicates with the backend API with valid CORS.
- Authentication and core problem/review operations work end-to-end.

**Relevant documents:**
- `TECHNICAL_DECISIONS.md`
- `AGENTS.md`

### Task 5.3 — Configure Health Monitoring (Permanent Host Only)

**Goal:** Make service availability observable once permanent backend hosting is selected.

**Expected outcome:** Uptime monitoring when a permanent always-on/hosted backend is deployed (deferred for temporary local Quick Tunnel demo).

**Dependencies:** Tasks 1.5 and 5.2.

**Acceptance criteria:**
- `GET /health` is reachable over HTTPS.
- External uptime monitoring (originally planned as UptimeRobot) is deferred until a permanent backend hosting provider is selected.
- No additional monitoring platform or analytics feature is introduced.

**Relevant documents:**
- `AGENTS.md`
- `architecture.md`

### Task 5.4 — Final MVP Acceptance Verification

**Goal:** Verify the complete approved MVP against the PRD.

**Expected outcome:** A final verification record covering all MVP acceptance criteria.

**Dependencies:** Tasks 3.8, 3.9, and 5.2.

**Acceptance criteria:**
- Authentication and ownership isolation pass.
- Problem creation, editing, archive, and restore pass.
- Initial scheduling and all review outcomes pass.
- Review Queue filtering and ordering pass.
- Early Review and same-day attempts pass.
- Snooze and Undo restrictions pass.
- Production frontend/backend integration works.
- Manual UI verification is complete.
- No out-of-scope features have been added.

**Relevant documents:**
- `ReLoop_PRD_Final.md`
- `TECHNICAL_DECISIONS.md`
- `architecture.md`
- `AGENTS.md`

---

## Definition of Done

A task is complete only when:

1. Its expected behavior is implemented.
2. Its acceptance criteria are verified.
3. Relevant tests pass.
4. No unrelated or out-of-scope changes are included.
5. The code follows the approved architecture and `AGENTS.md`.
6. `git diff` and `git status` have been reviewed.
7. The work is committed with a focused Conventional Commit.

A milestone is complete when all its tasks are complete and its deliverable works as expected.

## Remaining TBDs and their implementation gates

| TBD | Must be resolved before |
|---|---|
| API routes, methods, request/response DTOs | Implementing the affected API controllers and frontend API integration |
| Client local-date transport format | Implementing create, Review Queue, review-submit, and Snooze API contracts |
| Password policy | Implementing Identity |
| JWT expiration | Implementing JWT issuance/validation |
| Review Queue remaining tie-break | Implementing Task 3.6 |
| Active Problems list default sort order | Implementing Task 2.5 / Task 4.3 |
| Undo UI placement/presentation | Implementing Task 4.4 |
| Archived list layout/default sort | Implementing Task 4.5 |
| Deployment provider and production CORS origins | **Current demo:** `Neon` PostgreSQL + `Cloudflare Workers` (`https://reloop.mostafamansour745.workers.dev`) + local API via `Cloudflare Quick Tunnel` (original `Render`/`Railway` plan cancelled). **Unresolved:** Permanent free backend host |

**Important:** These TBDs do not all block the same work. Do not delay repository setup, local CORS, database foundation, or unrelated frontend scaffolding while waiting for deployment or screen-level decisions.
