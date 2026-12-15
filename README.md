<<<<<<< HEAD
# 💬 ChatApplication

## 📖 Description

**ChatApplication** is a web-based real-time chat application.

The project provides authenticated messaging with conversation management, cursor-based message history, message search, and live updates over SignalR.

The project consists of:

- **Backend** — ASP.NET Core Web API (`.NET 9`)
- **Frontend** — React 19 single-page application (Vite)
- **Database** — PostgreSQL (EF Core + Npgsql)
- **Cache / Realtime support** — Redis
- **Realtime** — SignalR
- **Deployment** — Docker Compose, GitHub Actions, Nginx(reverse proxy, load balancer)

---

## ✨ Features

### 🔐 Authentication & Users
- **JWT authentication** — short-lived access token + rotating refresh token flow.
- **Register / login / logout** endpoints.
- **Role-based authorization** — `Admin` and `Member` roles.
- **User profile** — view and update user profile (including avatar upload).
- **Token version check** — access tokens are validated against the user's current token version.

### 💬 Chat & Conversations
- **Direct conversations** — create or open a direct conversation between users.
- **Conversation list** — recent conversations with cursor-based pagination.
- **Conversation search** — search conversations by keyword.
- **Conversation detail & summary** — fetch conversation info and summary by id.
- **Real-time messaging** — SignalR hub for live chat events.
- **Message history** — cursor-based pagination (`older`/newer) for efficient loading.
- **Message search** — search messages inside a conversation by keyword.
- **Jump to message** — load messages around a target message.

### 📎 Files
- **File upload/storage** — local file storage service (uploads served from backend).
- **Static file serving** — uploaded files exposed via the API/file endpoint.

### 🛡 Reliability & Operations
- **Redis integration** — Redis connection for caching/supporting realtime-related features (e.g. unread cache).
- **Global exception middleware** — consistent API error handling.
- **Configurable DB connection pool** — Npgsql/DbContext pool settings via configuration.
- **Dockerized local & production setup** — separate compose files for local and 2-server production deployment.
- **CI/CD pipeline** — GitHub Actions builds and pushes images, then deploys to servers over SSH.

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| Frontend | React 19, Vite 8 |
| Frontend State | Redux Toolkit + Redux Persist |
| Frontend UI | Bootstrap 5 / React-Bootstrap, SCSS |
| Realtime (Client) | `@microsoft/signalr` |
| Backend | ASP.NET Core Web API (.NET 9) |
| ORM | Entity Framework Core 9 |
| Database | PostgreSQL (Npgsql) |
| Cache | Redis 7 (StackExchange.Redis) |
| Authentication | JWT Bearer (access + refresh token) |
| Password Hashing | BCrypt.Net |
| Validation | FluentValidation |
| Storage | Local file storage (`wwwroot/uploads`, S3-ready option in codebase) |
| Load Testing | k6 |
| Containerization | Docker + Docker Compose |
| CI/CD | GitHub Actions, Docker Hub |

---

## 🏗️ System Architecture

```
┌──────────────────────────────────────────────────────────────┐
│                  React SPA (Vite)  ·  :5173                 │
│        Redux Persist · Axios · SignalR Client · Bootstrap     │
└───────────────────────────────┬──────────────────────────────┘
                                │ REST (JWT) + SignalR
                                ▼
┌──────────────────────────────────────────────────────────────┐
│                 .NET 9 Web API  ·  :8080 / :5002             │
│   Controllers → Services → Repositories → EF Core            │
│   JWT Auth · Global Exception Middleware · SignalR Hub       │
└───────────────┬──────────────────────────────┬───────────────┘
                │                              │
                ▼                              ▼
      ┌──────────────────┐           ┌──────────────────┐
      │   PostgreSQL     │           │      Redis       │
      │   (Npgsql)       │           │    · :6379       │
      └──────────────────┘           └──────────────────┘

Production (2 servers):
  Server 1: Nginx LB + Frontend + Backend + Redis
  Server 2: Backend (connects to Server 1 Redis/private network)
```

---

## 📁 Project Structure

```text
.
├── ChatApp_BE/                       # ASP.NET Core solution
│   ├── ChatApp_BE.sln
│   ├── Dockerfile
│   ├── loadtest/                     # k6 load test scripts
│   ├── ChatApp.Domain/               # Entities, enums, repository interfaces
│   ├── ChatApp.Application/          # DTOs, service interfaces, business logic
│   ├── ChatApp.Infrastructure/       # EF Core, repos, Redis, JWT, storage services
│   └── ChatApp.WebApi/               # Controllers, SignalR hub, middleware, Program.cs
│
├── ChatApp_FE/
│   ├── Dockerfile
│   ├── nginx.conf                    # SPA nginx (frontend container)
│   └── Chat-app/                     # React + Vite app
│       ├── src/
│       │   ├── components/
│       │   ├── redux/
│       │   ├── routes/
│       │   ├── services/             # API calls, SignalR client
│       │   ├── utils/                # axios, auth helpers
│       │   └── styles/
│       ├── package.json
│       └── .env.example
│
├── deploy/                           # Env templates for production
│   ├── backend.env.example
│   └── compose.env.example
│
├── docs/superpowers/                 # Design/plan notes
├── docker-compose-local.yml          # Local dev stack (FE + BE + Redis)
├── docker-compose.server1.prod.yml   # Prod server 1 (LB + FE + BE + Redis)
├── docker-compose.server2.prod.yml   # Prod server 2 (BE only)
├── nginx.conf                        # Production load balancer config (server 1)
├── cicd.yml                          # GitHub Actions workflow (build & deploy)
└── Practiec_readme.md                # Reference/template README
```

---

## 🚀 Getting Started

### Prerequisites

#### Option A — Docker (recommended)
- [Docker](https://docs.docker.com/get-docker/) 24+
- [Docker Compose](https://docs.docker.com/compose/install/) v2

#### Option B — Run locally
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js](https://nodejs.org/) (compatible with the frontend toolchain) + npm
- [PostgreSQL](https://www.postgresql.org/download/)
- [Redis](https://redis.io/download/) 7+

---

## ⚙️ Configuration

### Backend (`ChatApp_BE/ChatApp.WebApi`)

Key settings (see `appsettings.json` / `deploy/backend.env.example`):

```env
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__DefaultConnection=Host=<host>;Port=5432;Database=<db>;Username=<user>;Password=<password>
ConnectionStrings__Redis=localhost:6379
Jwt__Key=<CHANGE_ME_MIN_32_CHARS>
Jwt__Issuer=ChatAppApi
Jwt__Audience=ChatAppClient
Jwt__ExpireMinutes=15
Jwt__RefreshTokenExpireDays=7
Cors__Origins__0=http://localhost:5173
```

> For production, create `backend.env` on the server from `deploy/backend.env.example` and **do not commit secrets**.

### Frontend (`ChatApp_FE/Chat-app`)

Create `.env` from `.env.example`:

```bash
VITE_API_URL=http://localhost:5002
```

`VITE_API_URL` is used by the frontend API client and SignalR connection.

---

## 🐳 Run with Docker (Local)

From the repository root:

```bash
docker compose -f docker-compose-local.yml up --build
```

Services:

| Service | URL |
|---|---|
| Frontend | http://localhost:5173 |
| Backend API | http://localhost:5002 |
| Redis | localhost:6379 |

Notes:
- The local compose file sets backend CORS for `http://localhost:5173`.
- Uploaded files are persisted in the `uploads` Docker volume.

Stop the stack:

```bash
docker compose -f docker-compose-local.yml down
```

---

## 💻 Run Locally (without Docker)

### 1. Start PostgreSQL and Redis

Make sure PostgreSQL and Redis are running, then update backend connection strings/JWT settings.

### 2. Backend

```bash
cd ChatApp_BE
dotnet restore
dotnet run --project ChatApp.WebApi
```

The API listens on the configured ASP.NET URLs (local dev profile typically uses `http://localhost:5002`).

### 3. Frontend

```bash
cd ChatApp_FE/Chat-app
npm ci
npm run dev
```

Vite serves the app at the URL shown in the terminal (commonly `http://localhost:5173`).

---

## 📡 Main API Endpoints

Base route: `/api/v1`

### Auth
- `POST /api/v1/auth/login` — login
- `POST /api/v1/auth/refresh-token` — refresh access token
- `POST /api/v1/auth/register` — register
- `POST /api/v1/auth/logout` — logout

### Users
- `GET /api/v1/user/{userId}` — get user profile
- `PUT /api/v1/user/{userId}` — update user profile (multipart/form-data)

### Conversations
- `GET /api/v1/conversation/recent` — recent conversations (cursor pagination)
- `GET /api/v1/conversation/{conversationId}` — conversation details
- `GET /api/v1/conversation/{conversationId}/summary` — conversation summary
- `GET /api/v1/conversation/search/conversation` — search conversations
- `POST /api/v1/conversation/direct` — create/open direct conversation

### Messages
- `POST /api/v1/chat/{conversationId}/messages` — send message
- `GET /api/v1/chat/{conversationId}/messages` — get messages (cursor pagination)
- `GET /api/v1/chat/{conversationId}/messages/search` — search messages
- `GET /api/v1/chat/{conversationId}/messages/around/{messageId}` — messages around a target

### Files / Realtime
- `GET /api/v1/files/{*key}` — fetch stored file
- `WS /hubs/chat` — SignalR chat hub (authenticated)

---

## ☁️ Deployment Notes

The repository includes a 2-server production setup:

- **Server 1**: Nginx load balancer + frontend + backend + Redis (`docker-compose.server1.prod.yml`)
- **Server 2**: backend only (`docker-compose.server2.prod.yml`)

Supporting files:
- `nginx.conf` — reverse proxy for `/api/` and `/hubs/` (WebSocket upgrade) and frontend routing
- `deploy/backend.env.example` — backend runtime env template
- `deploy/compose.env.example` — compose-level env template
- `cicd.yml` — GitHub Actions workflow to build/push Docker images and deploy via SSH

Before deploying:
- set required secrets/variables in GitHub Actions (`DOCKERHUB_*`, server SSH secrets, `VITE_API_URL`)
- create server-side env files (`backend.env`, compose `.env`) from templates
- rotate any exposed credentials and keep secrets out of git

---

## 🧪 Testing / Load Test

Frontend:

```bash
cd ChatApp_FE/Chat-app
npm test
```

Backend:

```bash
cd ChatApp_BE
dotnet test ChatApp_BE.sln
```

k6 load test (see `ChatApp_BE/loadtest/README.md`):

```bash
k6 run ChatApp_BE/loadtest/k6-chat-api.js
```

---

## 📄 Notes

- `Practiec_readme.md` is kept as a reference template used to shape this README.
- Local file storage is used by default; S3 support can be integrated later (the codebase already includes S3-related configuration/dependency).
- A production deployment design/spec is documented in `docs/superpowers/specs/2026-12-14-deploy-prep-design.md`.
=======
# chat-app
>>>>>>> 150b7d6ce4f14ce78a613a1fc1b8d831266646db
