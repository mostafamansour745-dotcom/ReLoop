# ReLoop — Technical Decisions

**Status:** Approved by Product Owner
**Scope:** Engineering/technical decisions only. Does not modify or override the PRD.

---

## Confirmed Decisions

### 1. Current State Representation
- **Decision:** `Status`, `NextReviewDate`, and `ReviewLevel` are stored as columns directly on `Problems` (denormalized), not derived at read time from `ReviewHistory`.
- **Reason:** The Review Queue is read frequently and must stay fast and simple to query.
- **Trade-offs:** Requires strict discipline — every state-changing operation must update these columns correctly, or the stored state can drift from the true history.
- **Affected components:** `Problems` table; a single centralized service responsible for all state mutations (review submit, undo, snooze, archive, restore).

### 2. Undo Representation
- **Decision:** Undone reviews are marked with an `IsUndone` boolean flag on the existing `ReviewHistory` row — never deleted.
- **Reason:** Satisfies the requirement that undone actions remain visible in history while no longer affecting current state.
- **Trade-offs:** Every query that determines "current result" must explicitly filter `IsUndone = false`; this logic must live in one place to avoid inconsistency.
- **Affected components:** `ReviewHistory` table; the review-state calculation logic.

### 3. Snooze Storage
- **Decision:** Snooze actions are recorded in a separate `SnoozeHistory` table, created from the start even though not yet exposed in the UI.
- **Reason:** Avoids an irreversible gap — if snooze history is needed later, past snoozes can never be backfilled once they weren't recorded.
- **Trade-offs:** Minor added cost now (one extra table, one insert per snooze) for a table with no read-side usage yet.
- **Affected components:** New `SnoozeHistory` table; snooze endpoint.

### 4. Problem URL Field
- **Decision:** The optional `URL` field is kept in the MVP.
- **Reason:** No backend risk exists — the URL is never fetched server-side, only stored and displayed as a link.
- **Trade-offs:** Requires scheme validation (`http`/`https` only) on the backend and `rel="noopener noreferrer"` on the frontend link to prevent basic link-based XSS.
- **Affected components:** Add/Edit Problem validation; frontend link rendering.

### 5. Source Field
- **Decision:** `Source` is a free-text string, not a structured entity/list.
- **Reason:** Its purpose is purely a reminder of where the problem came from; no filtering or categorization is in scope.
- **Trade-offs:** No platform-based filtering or reporting is possible — acceptable since tagging/analytics are explicitly out of scope.
- **Affected components:** `Problems` table only.

### 6. Authentication Mechanism
- **Decision:** JWT Bearer authentication, single access token, no refresh token in MVP. Token is held in-memory on the frontend (React state) — not `localStorage`, not `sessionStorage`, not an HttpOnly cookie.
- **Reason:** Simpler to implement and reason about than refresh-token rotation or cookie-based CORS handling, appropriate for this product's size. In-memory storage reduces XSS exposure compared to any Storage API, which is readable by JavaScript.
- **Trade-offs:** Users must re-login when the token expires; no silent renewal. A page refresh also clears the token, requiring re-login — the frontend must redirect to Login on any 401.
- **Affected components:** Auth endpoints; all protected endpoints; frontend request/token handling; no logout endpoint is needed (logout is clearing frontend state).

### 7. Hard Delete Removed
- **Decision:** `DELETE /api/problems/{id}` is removed from the API. Archive and Restore fully replace it.
- **Reason:** Resolves a direct contradiction in the original API baseline between "preserve history" and permanent deletion.
- **Trade-offs:** None meaningful — Archive already covers the "remove from view" use case.
- **Affected components:** API endpoint list (removes one, adds `archive`/`restore` endpoints).

### 8. ReviewLevel Representation & Adaptive Scheduling Rules
- **Decision:** Keep the existing schema (`Problem.ReviewLevel` `0..4` and `Problem.Status`) with no additional columns or migrations:
  - **`SolvedIndependently`:** Advances `ReviewLevel` (`0 → 1 → 2 → 3 → 4`, clamped at `4`) and schedules `14 → 30 → 60 → 90` days (clamped at `90`).
  - **`SolvedWithHelp`:** Preserves `ReviewLevel` unchanged and schedules `max(7, currentInterval / 2)` days based on the interval associated with the preserved `ReviewLevel` (`0→7`, `1→14`, `2→30`, `3→60`, `4→90` → resulting in `7`, `7`, `15`, `30`, `45` days respectively). Repeated `SolvedWithHelp` at the same level keeps the same halved interval (it does not halve cumulatively) and resets any prior failure streak because `Status` becomes `SolvedWithHelp`.
  - **`CouldntSolve`:** Schedules `3` days if the previous `Status` was not `CouldntSolve` (first failure), or `7` days if the previous `Status` was already `CouldntSolve` (repeated consecutive failure); resets `ReviewLevel` to `0`.
- **Reason:** Captures the full adaptive spaced-repetition behavior cleanly using `ReviewLevel` (`0..4`) and `Status` without introducing derived columns (`CurrentIntervalDays`) or extra failure counters (`ConsecutiveFailCount`) unless a third failure escalation tier is ever needed.
- **Trade-offs:** Snooze changes `NextReviewDate` only, so a subsequent `SolvedWithHelp` still halves the mastery-level interval rather than the temporary snooze duration.
- **Affected components:** `DomainConstants.cs`, `ReviewSchedulingService.ApplyReviewOutcome`.

### 9. Same-Day Tie-Break Granularity
- **Decision:** `NextReviewDate` is stored and compared as a date only (no time component).
- **Reason:** Matches the PRD's own framing of "the user's local date" and keeps the scheduling model simple, avoiding same-day time-of-day edge cases.
- **Trade-offs:** None meaningful — simplifies rather than restricts behavior.
- **Affected components:** `Problems.NextReviewDate` column type; Review Queue sort logic; also simplifies Decision 10.

### 10. Due Calculation / Timezone Handling
- **Decision:** No per-user timezone field. The client sends its local date on date-producing actions (add problem, submit review, snooze); the backend uses that date as-is.
- **Reason:** Avoids all server-side timezone-conversion logic, keeping the system simple.
- **Trade-offs:** A user switching device timezone mid-use may see a minor date discrepancy — acceptable at this scale.
- **Affected components:** API contract for problem creation, review submission, and snooze endpoints (must carry the client's local date).

### 11. Undo Eligibility Rules
- **Decision:** Undo applies only to the single latest review attempt for a problem. It is unavailable once a newer review attempt, a subsequent Snooze, or a subsequent Archive has occurred. There is no chained/multi-step Undo.
- **Reason:** Keeps Undo behavior simple and predictable, matching ordinary "undo last action" semantics, and avoids the complexity of reconstructing arbitrary points in history.
- **Trade-offs:** A user who wants to revert further back than the single latest attempt cannot — accepted, since multi-step rollback is explicitly out of scope.
- **Affected components:** `ReviewSchedulingService` (eligibility check on every Undo request); `ReviewHistory` table.

### 12. Undo State Restoration via Snapshot Columns
- **Decision:** Each `ReviewHistory` row stores `PreviousStatus`, `PreviousReviewLevel`, and `PreviousNextReviewDate` — a snapshot of the problem's state immediately before that review attempt. Undo restores `Problem` from this snapshot rather than recomputing state from the rest of the history.
- **Reason:** Recomputing state by replaying prior review results alone is insufficient: a Snooze that occurred *before* the review being undone would be silently lost from the recomputed `NextReviewDate`. A stored snapshot is the only way to guarantee exact restoration in every case.
- **Trade-offs:** Three extra columns per `ReviewHistory` row; negligible storage cost for the correctness guarantee gained.
- **Affected components:** `ReviewHistory` table schema; `ReviewSchedulingService` (must write the snapshot on every review submission, and read it on Undo).

### 13. Permanent Undo Lock on Archive
- **Decision:** `ReviewHistory` has an `UndoLocked` boolean. If a problem is archived while its latest review attempt is still undoable (`IsUndone = false`, `UndoLocked = false`), that attempt's `UndoLocked` is set to `true` permanently. Restoring the problem does not reverse this.
- **Reason:** The PRD requires that restoring an archived problem must not make an earlier review undoable again; a flag set at archive time and never cleared is the simplest mechanism that satisfies this without needing a separate archive-event log table.
- **Trade-offs:** None significant — one extra boolean column and one extra write during Archive.
- **Affected components:** `ReviewHistory` table schema; Archive flow in `ReviewSchedulingService`; Undo eligibility check (Decision 11) now also checks `UndoLocked`.

---

## Deployment & Remaining Decisions

### Resolved Implementation Contracts (Task 0.1a)
- Exact API routes and schemas (`architecture.md` Section 6 + `GET /api/problems/{id}`), `localDate` (`YYYY-MM-DD`) transport, 24-hour JWT expiration, React in-memory token storage, and 8-character minimum password policy.

### Deployment Status (Task 0.1b)
- **Original plan (cancelled):** Render or Railway (Render required credit-card verification; Railway lacks a permanent free tier).
- **Current demo setup:** `Neon` PostgreSQL (database), `Cloudflare Workers` (`https://reloop.mostafamansour745.workers.dev`, frontend), and local ASP.NET Core API exposed via `Cloudflare Quick Tunnel`.
- **Unresolved future decision:** Permanent free, no-credit-card backend hosting provider and final always-on backend origin.

### Remaining Open Product/UX Items
- Archived-list default sort order and detailed layout.
- Whether snooze actions should ever be displayed to users as a separate activity history in a future version (explicitly out of MVP scope).
