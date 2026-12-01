<div align="center">

# 🔁 ReLoop

**A performance-based spaced-repetition web application for revisiting coding problems you struggled with.**

> *Save the problems you struggled with. Revisit them at the right time until you can solve them confidently.*

<p>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" />
  <img src="https://img.shields.io/badge/PostgreSQL%20(Neon)-4169E1?style=for-the-badge&logo=postgresql&logoColor=white" alt="PostgreSQL" />
  <img src="https://img.shields.io/badge/React%2019-20232A?style=for-the-badge&logo=react&logoColor=61DAFB" alt="React 19" />
  <img src="https://img.shields.io/badge/TypeScript-007ACC?style=for-the-badge&logo=typescript&logoColor=white" alt="TypeScript" />
  <img src="https://img.shields.io/badge/Vite%208-646CFF?style=for-the-badge&logo=vite&logoColor=white" alt="Vite 8" />
  <img src="https://img.shields.io/badge/Cloudflare%20Workers-F38020?style=for-the-badge&logo=cloudflare&logoColor=white" alt="Cloudflare Workers" />
</p>

**Public Frontend (Cloudflare Workers):** [reloop.mostafamansour745.workers.dev](https://reloop.mostafamansour745.workers.dev)  
<sub>The frontend is publicly accessible, while interactive API features require the local backend and temporary Cloudflare Quick Tunnel to be running.</sub>

</div>

---

## 📖 Project Overview

When practicing algorithmic problems on platforms such as LeetCode and Codeforces, learners frequently run into three issues:

1. They forget which problems gave them trouble weeks later.
2. They understand an editorial temporarily, only to fail to solve the problem independently later.
3. Heavyweight note-taking or streak-driven trackers add administrative friction rather than helping them focus on retrieval practice.

**ReLoop** solves this with a focused, low-friction workflow: save a problem with its title, free-text source, and optional link, then review due problems based on actual retrieval performance using an adaptive spaced-repetition schedule.

---

## ✨ Main Features & User Workflow

| Feature | Behavior |
|---|---|
| **Authentication & Data Isolation** | Email/password registration and login via ASP.NET Core Identity + JWT Bearer tokens; every query and mutation is strictly scoped to the authenticated owner. |
| **Problem Management** | Add active problems (`Name`, `Source`, optional `http`/`https` `Url`) and edit metadata without altering review history or progression. |
| **Adaptive Spaced Scheduling** | Next review dates are calculated from the client's local calendar date (`YYYY-MM-DD`) based on performance (see rules below). |
| **Prioritized Review Queue** | Lists active due problems (`NextReviewDate <= clientLocalDate`), ordered by oldest due date first, then status priority: `Not Reviewed` → `Couldn't solve` → `Solved with help` → `Solved independently`. |
| **Early Review & Same-Day Attempts** | Trigger `Review Now` on any active problem at any time; multiple attempts on the same day are supported, with the latest non-undone attempt determining current state. |
| **Due-Only Snooze** | Postpone due active problems by **7**, **14**, or **30** days from the client's local date without altering `Status` or `ReviewLevel`. Recorded in `SnoozeHistory` and permanently locks Undo for the prior review. |
| **Single-Step Undo** | Revert the latest eligible review attempt (`Status`, `ReviewLevel`, `NextReviewDate`) using stored pre-review snapshots while retaining the row with `IsUndone = true`. |
| **Archive & Restore** | Soft-lifecycle replacement for permanent deletion. Archived problems are excluded from active lists and the Review Queue, cannot be mutated until restored, and permanently lock any prior Undo. |

### 🧠 Adaptive Scheduling Rules

| Action / Outcome | `ReviewLevel` Effect | Next Review Calculation (from client `localDate`) |
|---|---|---|
| **Create Problem** | Starts at `0` (`NotReviewed`) | `localDate + 7 days` |
| **Solved independently** | Advances `0 → 1 → 2 → 3 → 4` (clamped at `4`) | `14 → 30 → 60 → 90` days (clamped at `90` days) |
| **Solved with help** | Preserved unchanged | `max(7, currentInterval / 2)` (`7→7`, `14→7`, `30→15`, `60→30`, `90→45`) |
| **Couldn't solve** | Reset to `0` | `3` days on first failure (`Status != CouldntSolve`); `7` days on repeated consecutive failure (`Status == CouldntSolve`) |

---

## 🏗️ Architecture & Technology Stack

ReLoop is built as a **single ASP.NET Core Web API monolith** paired with a **single React + Vite + TypeScript SPA** — intentionally avoiding microservices, a separate BFF, or an extra Repository abstraction over EF Core.

### Technology Stack

| Layer | Technologies |
|---|---|
| **Backend API** | C#, ASP.NET Core 10 Web API, Entity Framework Core 10, ASP.NET Core Identity |
| **Database** | PostgreSQL (hosted on **Neon**), Npgsql EF Core provider, EF Core Migrations |
| **Frontend SPA** | React 19, TypeScript 7, Vite 8 |
| **API Docs & Security** | Microsoft.AspNetCore.OpenApi, JWT Bearer (`HS256`), Built-in Per-IP Rate Limiting |
| **Current Demo Hosting** | Cloudflare Workers (Frontend static assets) + Local ASP.NET Core API via Cloudflare Quick Tunnel |

### System & Layer Architecture

```mermaid
flowchart LR
    Browser["User Browser"]
    FE["React + Vite SPA\n(src/auth, problems, review, shared)"]
    Tunnel["Cloudflare Quick Tunnel\n(HTTPS Edge)"]
    Ctrl["ASP.NET Core Controllers\n(Auth, Problems, Review)"]
    Svc["ReviewSchedulingService\n& OwnershipHelper"]
    DB[("Neon PostgreSQL\nvia ReLoopDbContext")]

    Browser --> FE
    FE -->|"HTTPS + Bearer JWT + localDate"| Tunnel
    Tunnel -->|"X-Forwarded-For / Proto"| Ctrl
    Ctrl -->|"DTOs"| Svc
    Svc -->|"EF Core LINQ"| DB
```

- **Controllers (`Controllers/`):** Pure HTTP ↔ DTO mapping (`AuthController`, `ProblemsController`, `ReviewController`). Zero business logic.
- **Services (`Services/`):** `ReviewSchedulingService` is the **sole state authority** permitted to mutate `Problem` scheduling/archive fields and `ReviewHistory.IsUndone` / `UndoLocked`. `OwnershipHelper` centralizes user ownership checks (`ProblemId → Problem.UserId`).
- **Data (`Data/`):** `ReLoopDbContext` inherits `IdentityDbContext<IdentityUser>` and interacts with PostgreSQL directly via EF Core Migrations.
- **Identity (`Identity/`):** `JwtTokenService` issues 24-hour `HS256` JWT access tokens; `AuthContext` on the frontend stores the token strictly in React in-memory state.

---

## 🗄️ Database Design

All date fields (`NextReviewDate`, `ReviewedAt`, `SnoozedAt`) are stored as PostgreSQL `date` columns (date-only, no server timezone conversion). Enums (`ProblemStatus`, `ReviewResult`) are stored as `int` columns.

```mermaid
erDiagram
    AspNetUsers ||--o{ Problems : owns
    Problems ||--o{ ReviewHistories : records
    Problems ||--o{ SnoozeHistories : records

    Problems {
        int Id PK
        string UserId FK
        string Name
        string Source
        string Url
        int Status
        date NextReviewDate
        int ReviewLevel
        bool IsArchived
        datetime CreatedAt
    }

    ReviewHistories {
        int Id PK
        int ProblemId FK
        int Result
        date ReviewedAt
        bool IsUndone
        bool UndoLocked
        int PreviousStatus
        int PreviousReviewLevel
        date PreviousNextReviewDate
        datetime CreatedAt
    }

    SnoozeHistories {
        int Id PK
        int ProblemId FK
        date SnoozedAt
        int PostponeDays
        date NewNextReviewDate
        datetime CreatedAt
    }
```

- **Composite Index:** `Problems(UserId, IsArchived, NextReviewDate)` optimizes Review Queue queries.
- **Non-Destructive History:** `ReviewHistories` rows are never deleted; undone attempts stay persisted with `IsUndone = true` and `Previous*` state snapshots. `SnoozeHistories` is kept separate from `ReviewHistories`.

---

## 📁 Project Structure

<details>
<summary>Click to expand full repository file tree</summary>

```text
ReLoop/
├── AGENTS.md
├── README.md
├── tasks.md
├── docs/
│   ├── ReLoop_PRD_Final.md
│   ├── TECHNICAL_DECISIONS.md
│   ├── architecture.md
│   └── screenshots/
├── backend/
│   ├── Dockerfile
│   ├── ReLoop.slnx
│   ├── ReLoop.Api/
│   │   ├── Program.cs
│   │   ├── ReLoop.Api.csproj
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Production.json
│   │   ├── Properties/launchSettings.json
│   │   ├── Controllers/
│   │   │   ├── ApiDtos.cs
│   │   │   ├── AuthController.cs
│   │   │   ├── ControllerResultExtensions.cs
│   │   │   ├── ProblemsController.cs
│   │   │   └── ReviewController.cs
│   │   ├── Data/
│   │   │   ├── DomainConstants.cs
│   │   │   ├── Enums.cs
│   │   │   ├── Problem.cs
│   │   │   ├── ReLoopDbContext.cs
│   │   │   ├── ReviewHistory.cs
│   │   │   ├── SnoozeHistory.cs
│   │   │   └── Migrations/
│   │   ├── Identity/
│   │   │   ├── AuthDtos.cs
│   │   │   ├── JwtOptions.cs
│   │   │   └── JwtTokenService.cs
│   │   └── Services/
│   │       ├── OwnershipHelper.cs
│   │       ├── ProblemDtos.cs
│   │       ├── ReviewSchedulingService.cs
│   │       └── ServiceResult.cs
│   └── ReLoop.Api.Tests/
│       ├── ApiIntegrationTests.cs
│       ├── ReLoop.Api.Tests.csproj
│       ├── ReviewSchedulingServiceTests.cs
│       └── TestDbHelper.cs
└── frontend/
    ├── .env.example
    ├── index.html
    ├── package.json
    ├── vite.config.ts
    └── src/
        ├── App.tsx
        ├── index.css
        ├── main.tsx
        ├── auth/
        │   ├── AuthContext.tsx
        │   └── AuthPage.tsx
        ├── problems/
        │   ├── ArchivedProblemsPage.tsx
        │   ├── ProblemForm.tsx
        │   └── ProblemsPage.tsx
        ├── review/
        │   ├── ReviewActionCard.tsx
        │   └── ReviewPage.tsx
        └── shared/
            ├── ExternalProblemLink.tsx
            ├── apiClient.ts
            └── types.ts
```

</details>

---

## 📡 API Documentation

When running in the `Development` environment, the OpenAPI specification is exposed at `/openapi/v1.json` via `app.MapOpenApi()`.

<details>
<summary>Click to expand all API endpoints</summary>

| Method | Endpoint | Auth | Purpose |
|---|---|---|---|
| `GET` | `/health` | Public | Returns `{ "status": "healthy" }` |
| `POST` | `/api/auth/register` | Public (Rate-limited) | Register user (min 8-char password) and return JWT |
| `POST` | `/api/auth/login` | Public (Rate-limited) | Authenticate user and return 24h JWT |
| `GET` | `/api/problems` | Bearer JWT | List active problems for current user |
| `GET` | `/api/problems/archived` | Bearer JWT | List archived problems for current user |
| `GET` | `/api/problems/{id}` | Bearer JWT | Get single problem details |
| `POST` | `/api/problems` | Bearer JWT | Create problem (`localDate` + 7 days) |
| `PUT` | `/api/problems/{id}` | Bearer JWT | Edit `Name`, `Source`, `Url` (active only) |
| `POST` | `/api/problems/{id}/archive` | Bearer JWT | Archive problem and set `UndoLocked = true` |
| `POST` | `/api/problems/{id}/restore` | Bearer JWT | Restore archived problem |
| `GET` | `/api/review?date=YYYY-MM-DD` | Bearer JWT | Get due active problems sorted by date & status |
| `POST` | `/api/review/{id}/result` | Bearer JWT | Submit review outcome (`1`, `2`, or `3`) + `localDate` |
| `POST` | `/api/review/{id}/snooze` | Bearer JWT | Snooze due problem (`7`, `14`, or `30` days) + `localDate` |
| `POST` | `/api/review/{id}/undo` | Bearer JWT | Undo latest eligible review attempt |

</details>

---

## 🚀 Prerequisites & Local Setup

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/) & npm
- PostgreSQL (local instance or [Neon](https://neon.tech/) serverless PostgreSQL)
- Optional (for temporary public demo): [`cloudflared`](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/downloads/)

### 1. Clone & Configure Backend Secrets

Never commit secrets or connection strings. Store them in `dotnet user-secrets` (Development) or environment variables (Production):

```powershell
git clone https://github.com/mostafamansour745-dotcom/ReLoop.git
cd ReLoop\backend

dotnet user-secrets init --project ReLoop.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=YOUR_HOST;Port=5432;Database=YOUR_DB;Username=YOUR_USER;Password=YOUR_PASSWORD;SSL Mode=Require" --project ReLoop.Api
dotnet user-secrets set "Jwt:SecretKey" "REPLACE_WITH_A_RANDOM_SECRET_AT_LEAST_32_CHARS" --project ReLoop.Api
```

### 2. Apply Database Migrations & Run Backend

```powershell
dotnet ef database update --project ReLoop.Api
dotnet run --project ReLoop.Api --launch-profile http
```

The API listens on `http://localhost:5166`.

### 3. Configure & Run Frontend

```powershell
cd ..\frontend
npm install
npm run dev
```

The Vite dev server runs on `http://localhost:5173` and proxies `/api` and `/health` to `http://localhost:5166` (or `VITE_API_BASE_URL` if set in `.env.local`).

### 4. Run Tests & Production Build

```powershell
# Backend unit & integration tests (xUnit + SQLite in-memory)
dotnet test backend\ReLoop.slnx -c Release

# Frontend TypeScript check & Vite production bundle
cd frontend
npm run build
```

---

## ⚙️ Environment Variables & Configuration

| Component | Key / Variable | Purpose |
|---|---|---|
| **Backend** | `ConnectionStrings__DefaultConnection` | Npgsql PostgreSQL connection string (`SSL Mode=Require` for Neon) |
| **Backend** | `Jwt__SecretKey` | Symmetric signing key (minimum 32 characters; enforced at startup) |
| **Backend** | `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpirationHours` | Configured in `appsettings.json` (`ReLoop.Api`, `ReLoop.Client`, `24` hours) |
| **Backend** | `Cors__AllowedOrigins__0` | Exact allowed frontend origin(s), without trailing slash |
| **Frontend** | `VITE_API_BASE_URL` | Build-time backend base URL (see `frontend/.env.example`) |

---

## 🌐 Current Deployment Architecture & Public Demo Instructions

ReLoop currently uses a zero-cost, no-credit-card temporary demo setup while permanent free backend hosting options are being evaluated:

- **Frontend (`https://reloop.mostafamansour745.workers.dev`):** Deployed as static assets on Cloudflare Workers and remains publicly accessible even when the host machine is off.
- **Backend & Tunnel:** The ASP.NET Core Web API runs locally on port `5166` and is exposed temporarily over HTTPS via **Cloudflare Quick Tunnel**. Interactive features requiring the API will **not** work when the local backend or Quick Tunnel is stopped, and the Quick Tunnel URL changes whenever restarted.
- **Database:** Persistent PostgreSQL hosted on **Neon**. Permanent backend hosting has not been finalized yet.

```text
User Browser ──▶ Cloudflare Workers (https://reloop.mostafamansour745.workers.dev)
                      │
                      ▼ (VITE_API_BASE_URL)
               Cloudflare Quick Tunnel (https://<random>.trycloudflare.com)
                      │
                      ▼ (http://localhost:5166)
               Local ASP.NET Core API ──▶ Neon PostgreSQL
```

### Running the Temporary Public Demo

1. **Start the local Backend** (connected to Neon via `user-secrets` or `ConnectionStrings__DefaultConnection`):
   ```powershell
   dotnet run --project backend\ReLoop.Api --configuration Release --launch-profile http
   ```
2. **Expose port `5166` over HTTPS using Cloudflare Quick Tunnel:**
   ```powershell
   cloudflared tunnel --url http://localhost:5166
   ```
   Copy the generated `https://<random>.trycloudflare.com` URL.
3. **Ensure CORS includes your frontend origin** in `Cors:AllowedOrigins` (already configured for `https://reloop.mostafamansour745.workers.dev`).
4. **Rebuild & redeploy the Frontend** whenever the temporary Quick Tunnel URL changes, because Vite bakes `VITE_API_BASE_URL` into the static bundle at build time:
   ```powershell
   cd frontend
   $env:VITE_API_BASE_URL = "https://<random>.trycloudflare.com"
   npm run build
   ```
   Then upload `frontend/dist` to Cloudflare Workers.

---

## 🖼️ Screenshots

### 1. Login / Register
![ReLoop Login Screen](docs/screenshots/01-login-register.png)
*Email and password authentication with in-memory JWT handling.*

### 2. Problems List
![ReLoop Active Problems List](docs/screenshots/02-problems-list.png)
*Active problems showing source, current review status, next scheduled date, and quick actions.*

### 3. Edit Problem
![ReLoop Edit Problem Form](docs/screenshots/03-edit-problem.png)
*Editing problem name, source, and optional URL without altering review schedule or history.*

### 4. Review Queue / Early Review
![ReLoop Review Screen](docs/screenshots/04-review-queue.png)
*Performance-based review submission (`Solved independently`, `Solved with help`, `Couldn't solve`).*

---

## 🔐 Security Considerations & Known Limitations

- **In-Memory JWT Storage:** Tokens are stored only in React memory (`useState` + `useRef`) and cleared on refresh, logout, or `401` responses — never persisted in `localStorage`, `sessionStorage`, or cookies.
- **Per-IP Auth Rate Limiting:** `POST /api/auth/login` and `POST /api/auth/register` are protected by ASP.NET Core's fixed-window limiter (10 requests/minute per client IP), reading `X-Forwarded-For` via `UseForwardedHeaders()`.
- **Safe External Links:** Backend and frontend restrict problem URLs to `http` and `https` schemes only, and React renders links with `target="_blank" rel="noopener noreferrer"`.
- **Known Limitations (MVP / Demo):**
  - Cloudflare Quick Tunnel URLs are ephemeral and change on every tunnel restart (requiring a frontend rebuild with the new `VITE_API_BASE_URL`).
  - Permanent backend hosting has not yet been selected.
  - Registration returns ASP.NET Core Identity validation errors directly for user feedback (allowing email-existence checks on register).

---

## 👨‍💻 Author

**Mostafa Mansour**

- **GitHub:** [@mostafamansour745-dotcom](https://github.com/mostafamansour745-dotcom)
- **LinkedIn:** [Mostafa Mansour](https://www.linkedin.com/in/mostafa-mansour-1ab050381)
- **Email:** [mostafamansour745@gmail.com](mailto:mostafamansour745@gmail.com)
