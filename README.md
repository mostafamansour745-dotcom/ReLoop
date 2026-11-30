# ReLoop

## Project Overview

ReLoop is a simple coding-problem review web application that helps programmers remember and revisit coding problems they struggled with using a performance-based spaced review schedule.

> Save the problems you struggled with. Revisit them at the right time until you can solve them confidently.

## Problem ReLoop Solves

When practicing on coding platforms such as LeetCode and Codeforces, learners often forget to revisit difficult problems, lose track of what needs revision, or understand a solution temporarily without being able to solve it independently later. ReLoop provides a centralized list of saved problems and a predictable review schedule without extra administrative overhead.

## Main MVP Scope

- **Authentication & Ownership:** Email/password registration and login with backend-enforced per-user data isolation.
- **Problem Management:** Add, view, and edit active problems (name, free-text source, optional URL), plus Archive and Restore in place of permanent deletion.
- **Review Queue & Early Review:** View active due problems ordered by oldest due date first (and status priority on ties), or start an early review (`Review Now`).
- **Performance-Based Scheduling:** Initial review after 7 days, then `14 → 30 → 60 → 90` days for `Solved independently`, 14 days (preserving level) for `Solved with help`, and 14 days (resetting level) for `Couldn't solve`.
- **Snooze & Single-Step Undo:** Postpone due problems by 7, 14, or 30 days without changing performance history, and undo the latest eligible review attempt while preserving retained history.

## Approved Technology Stack

- **Backend:** C#, ASP.NET Core Web API, Entity Framework Core, ASP.NET Core Identity (JWT Bearer authentication)
- **Database:** PostgreSQL
- **Frontend:** React, Vite, TypeScript
- **Documentation & Operations:** Swagger / OpenAPI, Git & GitHub, Render or Railway (TBD), UptimeRobot (`GET /health`)

## Current Project Status

**Currently under development.** Product requirements, technical decisions, architecture, and implementation planning are approved; application code and features are not yet implemented.

## Project Documentation

- [Product Requirements Document](docs/ReLoop_PRD_Final.md)
- [Technical Decisions](docs/TECHNICAL_DECISIONS.md)
- [Architecture](docs/architecture.md)
- [Agent Instructions](AGENTS.md)
- [Implementation Tasks](tasks.md)
