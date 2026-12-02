# FieldTrack

[![CI](https://github.com/marc-corey-faustin/FieldTrack/actions/workflows/ci.yml/badge.svg)](https://github.com/marc-corey-faustin/FieldTrack/actions/workflows/ci.yml)

FieldTrack is a REST API for field service work orders. A dispatcher creates a job, assigns a technician, and moves the job through its steps until it's done. Every step follows set rules, so a job can't be closed before anyone worked on it.

Built with ASP.NET Core, EF Core and SQL Server. 35 automated tests run on every push.

## Tech

- .NET 11, ASP.NET Core Web API (controllers)
- EF Core 11 with SQL Server 2025 and migrations
- JWT login with hashed passwords
- xUnit unit tests, plus integration tests against a real SQL Server using Testcontainers
- Docker Compose for the local database
- GitHub Actions CI
- Swagger UI for trying the API

## Run it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and [Docker Desktop](https://www.docker.com/products/docker-desktop/) running.

```bash
git clone https://github.com/marc-corey-faustin/FieldTrack.git
cd FieldTrack
docker compose up -d --wait
dotnet run --project src/FieldTrack.Api
```

Then open http://localhost:5107/swagger.

`docker compose up -d --wait` starts SQL Server and returns once it accepts connections. On an Apple-chip Mac it runs through Rosetta, so the first start can take a minute. The app creates the database on startup.

To stop SQL Server and keep the data:

```bash
docker compose down
```

## Try it in Swagger

1. `POST /api/auth/register` with an email and a password of 8 or more characters.
2. `POST /api/auth/login` with the same details. Copy the `token` from the response.
3. Click **Authorize**, paste the token, and click **Authorize** again.
4. Create a technician, create a work order, assign the technician, then move the work order through its statuses.

In Development the app makes a new signing key each time it starts, so log in again after a restart.

## Endpoints

| Method | Path | What it does |
| --- | --- | --- |
| POST | `/api/auth/register` | Create an account |
| POST | `/api/auth/login` | Get a token that lasts 60 minutes |
| GET | `/api/work-orders?status=&technicianId=` | List work orders, with optional filters |
| GET | `/api/work-orders/{id}` | Get one work order and its technician |
| POST | `/api/work-orders` | Create a work order (starts as Open) |
| PUT | `/api/work-orders/{id}` | Edit details or assign a technician |
| PATCH | `/api/work-orders/{id}/status` | Move a work order to a new status |
| DELETE | `/api/work-orders/{id}` | Delete a work order |
| GET | `/api/technicians` | List technicians |
| GET | `/api/technicians/{id}` | Get one technician |
| POST | `/api/technicians` | Create a technician |
| GET | `/api/technicians/{id}/work-orders?status=` | One technician's work orders |

Everything except register and login needs a token. Without one the API returns 401.

## Status rules

| From | Can move to |
| --- | --- |
| Open | Assigned, Cancelled |
| Assigned | In Progress, Open, Cancelled |
| In Progress | Completed, Cancelled |
| Completed | nothing (final) |
| Cancelled | nothing (final) |

- A work order needs a technician before it can be Assigned.
- Moving back to Open removes the technician.
- An Assigned or In Progress work order can't lose its technician.
- Completed and Cancelled work orders can't be edited.

A move the rules don't allow returns 409 Conflict and changes nothing.

## Tests

```bash
dotnet test
```

Docker must be running. The tests start one SQL Server container for the run and give each test its own empty database, so tests never share data. The container is removed when the run ends.

- **Unit tests** check the status rules in `WorkOrder` with no server or database.
- **Integration tests** start the whole API in memory and call it over HTTP, the same way a client would.

## Project layout

```
src/FieldTrack.Api
  Controllers/   HTTP endpoints
  Models/        WorkOrder (with its status rules), Technician, User
  Data/          EF Core DbContext
  Migrations/    Database schema history
  Auth/          JWT token creation
  Contracts/     Request and response shapes with validation
tests/FieldTrack.Api.Tests
  WorkOrderTests.cs       Unit tests for the status rules
  WorkOrdersApiTests.cs   Integration tests for work orders and technicians
  AuthApiTests.cs         Integration tests for login and 401s
docker-compose.yml        Local SQL Server
.github/workflows/ci.yml  Build and test on every push
```

## Design notes

- **The rules live in the `WorkOrder` class.** That keeps them in one place and lets unit tests check every rule in milliseconds.
- **Technicians are linked by a foreign key.** The database refuses a job assigned to a technician who doesn't exist, and a name change shows up on every job.
- **Times are stored in UTC.** SQL Server's `datetime2` doesn't keep the time zone, so EF Core marks times as UTC again when it reads them back. A test covers this.
- **The JWT signing key never goes in the repo.** It comes from config (`Jwt:Key`). Outside Development the app won't start without one.
- **The local SQL Server password** in `docker-compose.yml` and `appsettings.Development.json` is for the local container only. Its port is bound to 127.0.0.1.
