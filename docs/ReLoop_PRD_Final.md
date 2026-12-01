# ReLoop — Product Requirements Document

**Version:** 1.3  
**Status:** Final — MVP Approved  
**Product Type:** Web Application  
**Product Name:** ReLoop  
**Document Purpose:** Defines the approved product behavior and MVP requirements. Technical implementation details are included only where they are already confirmed in `TECHNICAL_DECISIONS.md`.

---

## 1. Product Overview

ReLoop is a simple problem-review application that helps programmers remember and revisit coding problems they struggled with.

Users save problems from different coding platforms, review them when they become due, and receive a new review date based on their performance.

**Core idea:**

> Save the problems you struggled with. Revisit them at the right time until you can solve them confidently.

ReLoop should make it easy to capture a problem and return to it at a useful time. It should not become another demanding task-management system.

## 2. Problem Statement

When practicing coding problems on platforms such as LeetCode and Codeforces, users often struggle with certain problems but forget to revisit them.

As a result:

- They forget problems they previously struggled with.
- They lose track of which problems need revision.
- They may understand a solution temporarily but fail to solve it independently later.
- They lack a simple way to organize and schedule problem reviews.

ReLoop provides a centralized list of saved problems and a simple performance-based review schedule.

## 3. Target Users

ReLoop is intended for people who practice programming problems and want a simple way to track and revisit problems they found difficult.

The target audience includes:

- Competitive programmers.
- Software engineering interview candidates.
- General programming learners.

These groups are **not mutually exclusive**. A user may belong to more than one group. ReLoop provides one shared core experience rather than separate workflows for each group.

The application is not restricted to a specific coding platform.

## 4. Product Principles

These principles guide product decisions and should be considered alongside the functional requirements.

1. **Simplicity over feature quantity:** Keep the core workflow understandable and avoid unnecessary options.
2. **Low friction:** Adding a problem and recording a review should require as little effort as practical.
3. **Flexibility:** Let users review early or postpone a due review within the approved rules.
4. **Humane scheduling:** The schedule should support consistent learning, not make users feel punished or overwhelmed.
5. **Sustainable engagement:** Encourage a useful repeatable habit without relying on pressure, streaks, or gamification.
6. **Predictability:** Make a problem's current status and next review date clear.
7. **One shared experience:** Do not create separate product workflows for the different target-user groups.

A feature should not be added to the MVP merely because it might be useful someday. It must support the core problem and preserve a simple experience.

## 5. MVP Functional Requirements

### 5.1 Authentication and Account Ownership

Users must be able to:

- Register using an email address and password.
- Log in.
- Log out.

Requirements:

- Authentication and authorization must be enforced by the backend.
- Each problem must belong to one user.
- A user can view or change only their own problems and related review data.
- Protected application operations must reject unauthenticated requests.

### 5.2 Problem Management

Users must be able to:

- Add a problem.
- View their active problems.
- Edit an active problem.
- Archive a problem.
- View archived problems.
- Restore an archived problem.

There is no permanent-delete operation in the MVP. Archive and Restore replace hard deletion.

Each problem has the following product-level information:

| Field | Meaning |
|---|---|
| Id | Unique problem identifier |
| Name | Problem title |
| Source | Free-text platform or source name |
| URL | Optional link to the original problem |
| Status | Latest valid review result, or `Not Reviewed` before the first review |
| NextReviewDate | Next scheduled review date |
| ReviewLevel | Current independent-success progression level |
| CreatedAt | Problem creation timestamp |

Every problem must be associated with its owner.

#### 5.2.1 Initial Problem State

When a problem is created:

- Its status is `Not Reviewed`.
- Its initial `ReviewLevel` is the starting level (`0`).
- Its first review is scheduled 7 days after the date on which it is added.

#### 5.2.2 Editing

- Active problems can be edited.
- An archived problem must be restored before it can be edited.
- The editable problem information is its name, source, and optional URL.
- Editing these details must not create a review attempt or change the problem's review progression or schedule.

#### 5.2.3 Archive and Restore

- Users can archive an active problem instead of permanently deleting it.
- Archived problems are excluded from active problem lists and the Review Queue.
- Users can view archived problems and restore them.
- Archiving preserves the problem's review history, review progression, status, and scheduled date.
- Restoring preserves those same values.
- If the preserved scheduled date is earlier than the user's current local date, the restored problem is due for review.
- An archived problem cannot be edited, reviewed, snoozed, or have its review undone until it is restored.

### 5.3 Review Queue

The Review Queue displays active problems whose `NextReviewDate` is on or before the current date supplied by the client.

Requirements:

- Display only problems belonging to the authenticated user.
- Display only active problems that are due.
- Order problems by the oldest due date first.
- When multiple problems have the same due date, use this priority order:
  1. `Not Reviewed`
  2. `Couldn't solve`
  3. `Solved with help`
  4. `Solved independently`
- Allow users to open the original problem through its URL when available.
- Allow users to submit one of the three review outcomes.
- Allow users to snooze a due problem using one of the approved postponement periods.
- Archived problems must never appear in the Review Queue.

If two or more problems still tie after applying the due-date and status-priority rules, their relative order is **TBD**. No additional priority rule is assumed in this PRD.

### 5.4 Review Entry and Early Review

- A user can start an early review from the Problems screen using a `Review Now` action.
- Early review is allowed at any time, even if the problem is not due.
- A problem reviewed early must not remain in the Review Queue for its previous due date.
- The next review date is calculated from the actual date the review is performed, not from the old scheduled date.
- A user may record more than one review attempt for the same problem on the same day.
- Each attempt is retained as a separate review-history entry.
- The latest non-undone review attempt determines the problem's current review result and schedule.

Early review does not create a separate scheduling system or a separate user workflow.

### 5.5 Review Outcomes and Scheduling

After attempting a problem, the user selects one of three outcomes.

#### A. Solved independently

This means the user solved the problem without hints or external assistance.

- Advance the independent-success progression by one level.
- Schedule the next review using this progression:

  **14 → 30 → 60 → 90 days**

- The first independent success schedules the next review after 14 days.
- Keep the problem at the final 90-day interval after reaching that level.

#### B. Solved with help

This means the user needed hints, assistance, or an external solution.

This includes a situation where the user needed an editorial or other external help to understand the solution, even if they subsequently wrote the code themselves.

- Schedule the next review at half of the current interval, with a minimum of **7 days** (e.g., 14 → 7, 30 → 15, 60 → 30, 90 → 45; initial 7-day level → 7 days).
- Do not advance the independent-success level.
- Preserve the current independent-success level.

#### C. Couldn't solve

This means the user attempted the problem but could not solve it independently.

- On first failure (when the previous status was not `Couldn't solve`), schedule the next review after **3 days**.
- On repeated consecutive failure (when the previous status was already `Couldn't solve`), schedule the next review after **7 days** to avoid an endless 3-day loop.
- Reset the independent-success progression to its starting level (`0`). After a subsequent independent success, progression restarts at 14 days.

#### Review Date Calculation

- The next review date after a review result is calculated from the actual local date on which the review is performed.
- This applies to both due and early reviews.
- The latest non-undone review attempt determines the current result and next scheduled date.
- If multiple attempts are recorded on the same day, all are retained; the latest attempt determines the current state.

The intervals are initial product defaults. They are not claimed to be scientifically optimal intervals for coding problems.

### 5.6 Snooze

Snooze lets a user postpone a problem that is currently due when they are not ready to review it.

Snooze is available **only for due, active problems**. It is not available for future-dated problems.

Available postponement periods:

- 7 days.
- 14 days.
- 30 days.

Rules:

- Snooze is not a review attempt.
- Snooze does not change the performance review history.
- Snooze does not increase or reset the independent-success level.
- The new `NextReviewDate` is calculated from the actual local date on which the snooze is performed, plus the selected period.
- Snooze actions are recorded separately from performance review attempts.
- Snooze activity is not displayed in a separate user-facing activity-history screen in the MVP.

### 5.7 Undo Last Review

Users can undo only the latest review attempt for a problem.

Rules:

- Undo restores the problem's review status, progression level, and scheduled date to the state immediately before that review.
- The undone review-history entry is retained and marked as undone; it is not deleted.
- An undone review does not determine the current status or schedule.
- Undo is not itself a new review attempt.
- A review can be undone even if time has passed, provided it is still the latest review attempt and no disqualifying action has occurred.
- Undo is unavailable if a newer review attempt has been recorded.
- Undo is unavailable if a Snooze action occurred after the review being considered.
- Undo is unavailable if an Archive action occurred after the review being considered. Restoring the problem does not make that earlier review undoable again.
- After a review has been undone, the same review cannot be undone again. A new review attempt is required before another latest-review Undo can become available.

Undo is limited to the last review; the MVP does not provide multi-step or historical rollback.

### 5.8 Review History

- ReLoop must retain the full review history for each problem.
- Every review attempt is stored as a separate entry.
- Undone attempts remain stored and are identifiable as undone.
- Snooze actions are stored separately and are not mixed into performance review attempts.
- The MVP does not include a dedicated user-facing Review History screen or history-browsing feature.

The history is retained to preserve the integrity of the problem's review record and support the approved state-management behavior.

## 6. Application Screens and Core User Experience

The MVP includes the following screen-level experiences. Detailed visual styling and layout are not prescribed here.

### 6.1 Register / Login

- Simple registration and login.
- Clear validation and error messages.

### 6.2 Problems

- Display the user's active problems.
- Show problem name, source, latest status, and next review date.
- Add a problem.
- Edit an active problem.
- Archive a problem.
- Provide `Review Now` to start an early review.

### 6.3 Add / Edit Problem

Fields:

- Problem name.
- Source.
- Optional URL.

An archived problem must be restored before editing.

### 6.4 Review

- Display active due problems in the approved order.
- Show problem information and its original URL when available.
- Provide the three review-result choices.
- Provide the approved Snooze choices for due problems.
- Allow the user to complete an early review when started from `Review Now`.
- Show the newly calculated next review date after a review result is submitted.

### 6.5 Archived Problems

- Display the user's archived problems.
- Allow the user to restore a problem.
- Do not allow editing or review actions while a problem remains archived.

The detailed layout, default sorting, and any additional archived-list controls are **TBD**. No extra controls are implied.

## 7. Confirmed Technical Constraints

This section records technical decisions already approved in `TECHNICAL_DECISIONS.md`. It does not replace that document or define additional technical architecture.

### 7.1 Confirmed Technology Stack

**Backend**
- C#
- ASP.NET Core Web API
- Entity Framework Core
- ASP.NET Core Identity

**Database**
- PostgreSQL

**Frontend**
- React
- Vite

**Development and API Documentation**
- Swagger / OpenAPI
- Git and GitHub

**Deployment and Monitoring**
- **Original plan (superseded):** Render or Railway + UptimeRobot (Render required credit-card verification).
- **Current demo setup:** Neon PostgreSQL (database), Cloudflare Workers (`https://reloop.mostafamansour745.workers.dev`, frontend), and local ASP.NET Core API exposed via Cloudflare Quick Tunnel.
- **Unresolved future decision:** Permanent free backend hosting provider and always-on uptime monitoring.
- Health check endpoint: `GET /health`.

### 7.2 Confirmed Engineering Decisions Relevant to Product Behavior

- Authentication uses JWT Bearer with one access token and no refresh token in the MVP.
- The token is stored strictly in React in-memory state (never in `localStorage`, `sessionStorage`, or cookies).
- `Status`, `NextReviewDate`, and `ReviewLevel` are stored on the `Problems` record as current state.
- `ReviewLevel` is an integer (`0..4`) tracking completed independent-success tiers `[14, 30, 60, 90]`, clamped at `4` (`90` days).
- `NextReviewDate` is date-only, not a date-time value.
- The client supplies its local date for date-producing operations: problem creation, review submission, and snooze.
- There is no per-user timezone field; the backend uses the client-supplied date as provided.
- `ReviewHistory` stores review attempts. An undone attempt is retained and marked with `IsUndone`; it is never deleted.
- Snooze actions are stored separately in `SnoozeHistory`.
- A single centralized service is responsible for state-changing operations, including review submission, Undo, Snooze, Archive, and Restore.
- The optional problem URL is stored but is not fetched by the backend. Only `http` and `https` schemes are allowed; frontend links use `rel="noopener noreferrer"`.
- `Source` is free text, not a structured platform list.
- Hard deletion is removed. Archive and Restore replace the former delete operation.

### 7.3 API Scope

The MVP requires API capabilities for:

- Registration and login.
- Listing and retrieving the authenticated user's active problems.
- Creating and editing problems.
- Listing archived problems.
- Archiving and restoring problems.
- Retrieving the Review Queue using the client's local date.
- Submitting a review result.
- Snoozing an eligible due problem.
- Undoing the latest eligible review.
- Health checking.

The exact route names, HTTP methods where not already fixed, request/response schemas, and local-date transport format are **TBD** in the technical API contract. The endpoint examples in earlier planning material are proposals, not approved API contracts.

All problem and review operations must enforce authentication and ownership.

## 8. Security and Data Integrity Requirements

- Passwords must never be stored as plain text.
- Protect all endpoints that require authentication.
- Enforce user-level data isolation on the backend.
- Validate incoming requests.
- Avoid exposing sensitive information in API responses.
- Store secrets in environment variables or an appropriate secrets-management mechanism.
- Use HTTPS in production.
- Validate problem URLs to allow only `http` and `https`.
- Render external problem links safely using `rel="noopener noreferrer"`.
- Archived problems and their review records must remain accessible only to their owner.
- State-changing operations must update the stored current problem state consistently with the retained review and snooze records.
- Undo must preserve the history entry and mark it as undone rather than deleting it.

## 9. Out of Scope for the MVP

The following are explicitly excluded:

- Notes and mistake explanations.
- Tags and categories.
- Analytics and statistics dashboards.
- Streaks and gamification.
- AI integration.
- Notifications and reminders.
- Social features.
- Mobile applications.
- Automatic importing from coding platforms.
- Complex adaptive scheduling algorithms.
- A dedicated user-facing Review History screen.
- A user-facing snooze activity-history screen.
- Permanent problem deletion.
- Multi-step or historical Undo.

The focus is to deliver a small, reliable, and usable product that helps users revisit coding problems they struggled with.

## 10. Acceptance Criteria

The MVP is accepted when the following behaviors can be demonstrated and verified.

### Accounts and Ownership

1. A user can register, log in, and log out.
2. An unauthenticated user cannot access protected problem or review operations.
3. A user cannot view, edit, archive, restore, review, snooze, or undo another user's problem or review data.

### Problem Management

4. A user can create a problem with a name and free-text source, and optionally provide a URL.
5. A newly created problem has status `Not Reviewed`, `ReviewLevel` 0, and a first review date 7 days after the client-supplied local creation date.
6. A user can view and edit their active problems.
7. Editing name, source, or URL does not create a review attempt or alter the schedule or progression.
8. A user can archive an active problem.
9. An archived problem is absent from active problem lists and the Review Queue.
10. An archived problem cannot be edited, reviewed, snoozed, or undone until restored.
11. A user can view and restore archived problems.
12. Restore preserves the problem's status, review progression, review history, and previous scheduled date. If that date is before the current client-supplied local date, the restored problem is due.
13. There is no permanent-delete operation in the MVP.

### Review Queue and Early Review

14. The Review Queue contains only the authenticated user's active problems whose `NextReviewDate` is on or before the supplied local date.
15. Problems are ordered by oldest due date first.
16. For equal due dates, the status priority is `Not Reviewed`, `Couldn't solve`, `Solved with help`, then `Solved independently`.
17. A user can open the original problem URL when one is present.
18. A user can start an early review from the Problems screen using `Review Now`.
19. After an early review, the next review date is based on the actual review date, and the problem does not remain due under its previous scheduled date.

### Review Results and Scheduling

20. Selecting `Solved independently` advances the progression and schedules 14, then 30, then 60, then 90 days from the actual review date; the progression remains capped at 90 days.
21. Selecting `Solved with help` schedules half of the current mastery-level interval with a minimum of 7 days (7→7, 14→7, 30→15, 60→30, 90→45) from the actual review date and preserves the independent-success level.
22. Selecting `Couldn't solve` schedules 3 days on first failure or 7 days on repeated consecutive failure from the actual review date, and resets the independent-success level to its starting level (`0`).
23. A problem can receive multiple review attempts on the same day. Each attempt is retained, and the latest non-undone attempt determines the current result and schedule.

### Snooze

24. Snooze is available only for active problems that are currently due.
25. The user can choose 7, 14, or 30 days.
26. The new date is calculated from the actual client-supplied local snooze date, not from the previous due date.
27. Snooze does not create a performance review attempt and does not change the independent-success level.
28. Snooze is stored separately from review history and is not shown in a dedicated activity-history screen in the MVP.

### Undo and History

29. The user can undo only the latest review attempt when it is eligible.
30. Undo restores the problem's status, progression level, and scheduled date to their values immediately before that review.
31. The undone history entry remains stored and is marked as undone; it no longer determines current state.
32. Undo is unavailable after a newer review attempt, a subsequent Snooze, or a subsequent Archive.
33. Restoring a problem after an Archive does not make the earlier review undoable again.
34. Undo does not create a new review attempt, and the same attempt cannot be undone repeatedly.
35. Full review history is retained internally, but the MVP has no dedicated user-facing Review History screen.

### Deployment and Operations

36. The application is accessible over HTTPS (current demo: Cloudflare Workers frontend + Cloudflare Quick Tunnel backend).
37. `GET /health` responds successfully in the deployed/demo environment.
38. Uptime monitoring (originally planned via UptimeRobot) is deferred until a permanent backend hosting provider is selected.

## 11. Remaining TBD Items

The following items are intentionally not decided in this PRD. They must not be treated as approved requirements or silently assumed during implementation.

### Product / UX TBD

- Detailed visual design and layout of the screens.
- Detailed layout and default sorting of the Archived Problems list.
- Relative ordering when multiple due problems have the same due date and the same status priority.
- Exact placement and presentation of the Undo action in the interface.
- Whether snooze activity should ever be exposed in a user-facing history in a future version. It is not part of the MVP UI.

### Technical / Implementation Status & Remaining TBDs

- **Resolved for MVP:** API routes and schemas (`architecture.md` Section 6 + `GET /api/problems/{id}`), client local-date contract (`localDate` `YYYY-MM-DD` / `?date=YYYY-MM-DD`), React in-memory JWT storage, 24-hour JWT expiration, 8-character minimum password policy, database provider (`Neon` PostgreSQL), and demo frontend hosting (`Cloudflare Workers` at `https://reloop.mostafamansour745.workers.dev` with local backend via `Cloudflare Quick Tunnel`).
- **Remaining TBD (Future Decision):** Permanent free backend hosting provider (original Render/Railway plan cancelled) and permanent backend/CORS origin topology.
- **Unresolved UX Detail:** Archived-list default sort order (currently `NextReviewDate` ASC, `CreatedAt` DESC in service implementation).

A TBD item does not block the product requirements already defined here. It does mean the affected implementation detail must be explicitly decided before that detail is built.

## 12. Success Definition

The MVP succeeds when a user can quickly save a problem they struggled with, see which problems are due, attempt them again, record how independently they solved them, and receive a predictable next review date.

The experience should remain lightweight enough to fit into a learner's existing practice routine. ReLoop should help users return to difficult problems without creating unnecessary pressure, administrative work, or feature complexity.

## 13. Learning Science References

The scheduling approach is informed by research on distributed practice and retrieval practice:

1. Cepeda et al. (2006), *Distributed Practice in Verbal Recall Tasks: A Review and Quantitative Synthesis*. Psychological Bulletin.  
   https://doi.org/10.1037/0033-2909.132.3.354

2. Carpenter, Pan & Butler (2022), *The Science of Effective Learning with Spacing and Retrieval Practice*. Nature Reviews Psychology.  
   https://doi.org/10.1038/s44159-022-00089-1

3. Karpicke & Bauernschmidt (2011), *Spaced Retrieval: Absolute Spacing Enhances Learning Regardless of Relative Spacing*.  
   https://doi.org/10.1037/a0023436

These studies support spacing and retrieval practice in learning. They do not establish that the exact interval values used by ReLoop are optimal for coding problems. The intervals are MVP defaults and should be evaluated through real user feedback and product usage.
