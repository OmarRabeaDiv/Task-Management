# Task Management API

![CI](https://github.com/OmarRabeaDiv/Task-Management/actions/workflows/ci.yml/badge.svg)

A REST API where users create projects, invite members with roles, and manage tasks inside those projects.
Built with .NET, Clean Architecture, and domain-driven design, and covered by 170+ automated tests.

## Features

- **Authentication:** registration and login with JWT bearer tokens (ASP.NET Identity).
- **Projects:** create, list (paged), view, and delete. Names are unique per owner.
- **Members and roles:** Owner, Admin, and Member roles are stored per project. Rules decide who can add, remove, or leave.
- **Tasks:** create, list (paged), edit, change status, assign, unassign, and delete, with permissions that depend on the role.
- **Consistent errors:** every failure maps to one status code (400, 401, 403, 404, 409, 422).

## Tech stack

.NET 11 · ASP.NET Core Web API · EF Core · SQL Server · ASP.NET Identity · JWT · xUnit · Docker · GitHub Actions

## Architecture

```mermaid
flowchart LR
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

| Layer | Responsibility |
|---|---|
| **Domain** | Entities and business rules. No framework code. `Project` guards its members; `TaskItem` guards its own state. |
| **Application** | One service class per use case, plus the interfaces (ports) it needs. Reads project straight into DTOs. |
| **Infrastructure** | EF Core, Identity, JWT. Implements the ports. |
| **API** | Controllers, request DTOs, exception-to-status mapping. No business logic. |

The Application layer defines interfaces and Infrastructure implements them, so the business logic never depends on the database or on libraries.

## Run it with Docker

```bash
docker compose up --build
```

Then open **http://localhost:8080/scalar** for the interactive API reference. The database is created automatically on first start.

Quick tour with curl:

```bash
# 1. Register and log in
curl -X POST http://localhost:8080/api/auth/register -H "Content-Type: application/json" \
  -d '{"email":"me@example.com","password":"Test@1234","firstName":"Me","lastName":"Demo"}'

TOKEN=$(curl -s -X POST http://localhost:8080/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"me@example.com","password":"Test@1234"}' | sed 's/.*"token":"\([^"]*\)".*/\1/')

# 2. Create a project
curl -X POST http://localhost:8080/api/projects -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" -d '{"name":"My first project","description":"Demo"}'
```

## Run it locally

```bash
cd TaskManagement.API
dotnet user-secrets set "Jwt:SecretKey" "<a random string of at least 32 characters>"
dotnet user-secrets set "Jwt:Issuer" "TaskManagement"
dotnet user-secrets set "Jwt:Audience" "TaskManagementClient"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>"
cd ..
dotnet ef database update --project TaskManagement.Infrastructure --startup-project TaskManagement.API
dotnet run --project TaskManagement.API
```

## Run the tests

The integration tests use a real SQL Server (the in-memory provider would ignore foreign keys and unique indexes), and they create and drop their own `_Tests` database.

```bash
docker run -d --name tm-tests-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Test_Passw0rd_123' \
  -p 14333:1433 mcr.microsoft.com/mssql/server:2022-latest

dotnet test
```

The suite has two kinds of tests: domain unit tests that run in milliseconds, and API integration tests that go through the real HTTP pipeline, JWT included.

## API overview

| Method and path | Purpose |
|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | Account and token |
| `POST /api/projects`, `GET /api/projects` | Create a project, list my projects |
| `GET /api/projects/{id}`, `DELETE /api/projects/{id}` | View a project, delete it (Owner only) |
| `POST /api/projects/{id}/members` | Add a member (Owner or Admin) |
| `DELETE /api/projects/{id}/members/{userId}` | Remove a member, or leave |
| `POST /api/projects/{id}/tasks`, `GET /api/projects/{id}/tasks` | Create a task, list tasks (paged) |
| `PUT /api/projects/{id}/tasks/{taskId}` | Edit a task's details |
| `PATCH /api/projects/{id}/tasks/{taskId}/status` | Change status |
| `PUT` and `DELETE /api/projects/{id}/tasks/{taskId}/assignee` | Assign and unassign |
| `DELETE /api/projects/{id}/tasks/{taskId}` | Delete a task (Owner or Admin) |

## Design decisions worth reading

- **Roles are per project, not in the token.** A role lives in the project's member list, so a change applies immediately, and the same user can be an Admin in one project and a Member in another.
- **Business rules live in the domain.** Entities have private setters and encapsulated collections, so the only way to change them is through methods that enforce the rules.
- **Tasks are their own aggregate.** No rule needs several tasks at once, and a project's task list is unbounded, so a task refers to its project by id.
- **One consistent order of checks:** resource exists (404), actor is allowed (403), business rules (422 or 409), then save. Outsiders learn nothing about a project.
- **A route with two ids verifies containment.** A task id from another project answers 404, which closes the classic insecure-direct-object-reference hole. A test guards it.
- **Completed tasks are final.** Status, details, and assignee are all frozen, which keeps the rule simple.
- **Leaving a project unassigns your open tasks** in that project, in the same transaction. Completed tasks keep the assignee as history.
- **Reads skip the domain.** They use `Select` into DTOs with `AsNoTracking` and paging (default 20, maximum 50).
- **Database constraints back the rules where they can:** unique member per project, one owner per project (filtered unique index), foreign keys, and length limits.

The full list of rules and decisions is in [docs/rules.md](docs/rules.md).

## Known limitations

- Members are added by user id. Adding by email is planned.
- No refresh tokens, and no endpoints yet for changing a member's role or transferring ownership.
- A project name is unique per owner by a service check, not by a database index, so two simultaneous requests could both pass.
