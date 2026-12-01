# ReLoop

## Project Overview

ReLoop is a simple coding-problem review web application that helps programmers remember and revisit coding problems they struggled with using a performance-based spaced review schedule.

> Save the problems you struggled with. Revisit them at the right time until you can solve them confidently.

## Problem ReLoop Solves

When practicing on coding platforms such as LeetCode and Codeforces, learners often forget to revisit difficult problems, lose track of what needs revision, or understand a solution temporarily without being able to solve it independently later. ReLoop provides a centralized list of saved problems and a predictable review schedule without extra administrative overhead.

## Main MVP Scope

- **Authentication & Ownership:** Email/password registration and login with backend-enforced per-user data isolation and per-IP rate limiting on auth endpoints.
- **Problem Management:** Add, view, and edit active problems (name, free-text source, optional URL), plus Archive and Restore in place of permanent deletion.
- **Review Queue & Early Review:** View active due problems ordered by oldest due date first (and status priority on ties), or start an early review (`Review Now`).
- **Adaptive Spaced Scheduling:**
  - Initial review after **7 days** (`NotReviewed`, `ReviewLevel = 0`).
  - **Solved independently:** `14 → 30 → 60 → 90` days (clamped at 90 days).
  - **Solved with help:** Half of the current mastery-level interval with a **7-day minimum** (`7→7`, `14→7`, `30→15`, `60→30`, `90→45`), preserving `ReviewLevel`.
  - **Couldn't solve:** **3 days** on first failure or **7 days** on repeated consecutive failure, resetting `ReviewLevel` to `0`.
- **Snooze & Single-Step Undo:** Postpone due problems by 7, 14, or 30 days without changing performance history, and undo the latest eligible review attempt while preserving retained history.

## Approved Technology Stack

- **Backend:** C#, ASP.NET Core 10 Web API, Entity Framework Core, ASP.NET Core Identity (JWT Bearer authentication)
- **Database:** PostgreSQL (Neon in production)
- **Frontend:** React, Vite, TypeScript
- **Documentation & Operations:** Swagger / OpenAPI, Git & GitHub, Render (Web Service + Static Site), UptimeRobot (`GET /health`)

## Current Project Status

**MVP implemented and verified locally.** Backend unit/integration tests, frontend TypeScript/Vite production build, security hardening, and manual browser verification are complete. Production deployment (Render + Neon + UptimeRobot) is prepared in [render.yaml](render.yaml) and [backend/Dockerfile](backend/Dockerfile).

## Local Development Setup

### Prerequisites
- .NET 10 SDK
- Node.js 22+ & npm
- PostgreSQL

### Backend (`backend/ReLoop.Api`)
```powershell
cd backend
dotnet user-secrets init --project ReLoop.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=reloop_dev;Username=postgres;Password=YOUR_PASSWORD" --project ReLoop.Api
dotnet user-secrets set "Jwt:SecretKey" "YOUR_32_PLUS_CHAR_SECRET_KEY" --project ReLoop.Api
dotnet ef database update --project ReLoop.Api
dotnet run --project ReLoop.Api --launch-profile http
```

### Frontend (`frontend`)
```powershell
cd frontend
npm install
npm run dev
```
Open `http://localhost:5173`.

### Running Tests & Production Build
```powershell
dotnet test backend/ReLoop.slnx -c Release
cd frontend && npm run build
```

## Project Documentation

- [Product Requirements Document](docs/ReLoop_PRD_Final.md)
- [Technical Decisions](docs/TECHNICAL_DECISIONS.md)
- [Architecture](docs/architecture.md)
- [Agent Instructions](AGENTS.md)
- [Implementation Tasks](tasks.md)
