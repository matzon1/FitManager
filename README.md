# FitManager

[![CI](https://github.com/matzon1/FitManager/actions/workflows/ci.yml/badge.svg)](https://github.com/matzon1/FitManager/actions/workflows/ci.yml)

Gym management app: members, membership plans, payments, and attendance.
Built with a .NET 10 Web API and a React + TypeScript client.

**Live demo:** https://sauan-fitmanager.duckdns.org
Log in with `admin` / `admin123`. The demo runs on a small server and uses fake data. Anyone can change it, and I reset it from time to time.

| Login | Dashboard |
|---|---|
| ![Login](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) |
| **Members** | **Payments** |
| ![Members](docs/screenshots/members.png) | ![Payments](docs/screenshots/payments.png) |

![Attendance](docs/screenshots/attendance.png)

## Features
- **Login with roles.** JWT authentication. Admin has full access. Staff can read and check members in.
- **Members.** Search, server-side paging, add, edit, and a side panel with the member's membership and payment history.
- **Plans and payments.** Monthly, Quarterly and Annual plans. A payment creates the membership and the payment in one transaction. A renewal starts when the current membership ends.
- **Attendance.** Check-in and check-out. Check-in is blocked for Frozen and Cancelled members.
- **Dashboard.** Active members and memberships that expire in the next 7 days.

## Design decisions
- **The server decides price and state.** The client sends only the member and the plan. The server sets the amount from the plan. The client cannot send a payment status. A payment is always paid: if a customer does not pay, there is no membership.
- **Two different ideas of "active".** *Status* (Active, Frozen, Cancelled) is a decision of the staff. *Membership* is calculated from the end date of the latest membership. The dashboard counts a member as active only when both are true.
- **Validation in one place.** FluentValidation validators for each request. A duplicate email returns `409 Conflict`. Emails are stored in lowercase, with a unique index.
- **Predictable paging.** The server counts first, orders with a tie-breaker (`ThenByDescending(Id)`), then skips and takes. The list does not jump between pages.
- **Projection instead of `Include`.** List queries use `Select`, so EF Core builds only the JOINs and columns that the page needs.
- **A contract test for the JSON.** A test serializes the DTOs with the web defaults (camelCase). A typo in a C# property name fails the test, and it does not become a silent `undefined` in the client.

## Architecture
```
Browser ──HTTPS──► Caddy (automatic certificate)
                      └──► ASP.NET Core API  ──► SQLite (Docker volume)
                             └── serves the built React app from wwwroot
```
In production, one container runs the API and serves the React build. The client calls `/api` on the same address, so production needs no CORS.

## Tech stack
- **Backend:** .NET 10, ASP.NET Core Web API, Entity Framework Core, SQLite, JWT, BCrypt, FluentValidation, Swagger
- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS, React Query, Zustand, Axios
- **Tests:** xUnit (controllers, validators, state calculation, JSON contract)
- **Deployment:** Docker (multi-stage build), Docker Compose, Caddy

## Run locally

### Prerequisites
- .NET 10 SDK
- Node.js (LTS)

### Backend
```bash
cd FitManager.API
dotnet user-secrets set "Jwt:Key" "your-random-text-at-least-32-characters"
dotnet run
```
The app applies the migrations and adds demo data on the first run.
Swagger: http://localhost:57264/swagger

### Frontend
```bash
cd fitmanager-client
npm install
npm run dev
```
The app opens at http://localhost:5173.

### Tests
```bash
dotnet test
```
Stop the API first. A running API locks the build files.

### With Docker
```bash
docker build -t fitmanager .
docker run --rm -p 8080:8080 -e "Jwt__Key=your-random-text-at-least-32-characters" fitmanager
```
Open http://localhost:8080.

## Demo credentials (seed data only)
| Username | Password | Role |
|----------|----------|------|
| admin | admin123 | Admin: full access |
| staff | staff123 | Staff: read and check-in |

## Deployment
The live demo runs on a small Ubuntu VPS.
- **Docker Compose** runs two containers: the API and Caddy. Only Caddy publishes ports (80 and 443). The API has no published port.
- **Caddy** gets and renews the HTTPS certificate by itself.
- **The database** is a SQLite file in a Docker volume. The JWT key comes from an environment variable and is never in Git.
- **The server** has SSH closed to the internet. I reach it through a private Tailscale network. It uses a firewall (ufw and a provider firewall), key-only login, no root login, and automatic security updates.

## Next steps
- GitHub Actions: build and test on every pull request.
- A nightly job that closes forgotten check-ins.
- QR check-in for a kiosk at the gym door.
- Day boundaries in the gym's time zone (today they use UTC).
- Update the native SQLite library when a patched SQLitePCLRaw version is available (the NuGet audit reports a known issue in the bundled SQLite).