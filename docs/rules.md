# Task Management API: Project Rules and Decisions

Version 0.3 · 25 Dec 2026 · Updated after the automated tests, the Docker setup, and CI were added. Update this document whenever a rule changes, and record the change in the log at the bottom.

## 1. Purpose and scope

A REST API where registered users create projects, invite other users as members, and manage tasks inside those projects.

**In scope now:** registration and login (JWT), projects, project members with roles, tasks.

**Out of scope for now:** a user interface, notifications, file attachments, comments, email confirmation, refresh tokens (planned for later).

## 2. Architecture

| Layer | Project | Responsibility | May depend on |
|---|---|---|---|
| Domain | TaskManagement.Domain | Entities and business rules. No framework code. | nothing |
| Application | TaskManagement.Application | Use cases (one service class per use case) and the interfaces (ports) they need | Domain |
| Infrastructure | TaskManagement.Infrastructure | EF Core, Identity, JWT. Implements the ports. | Application |
| API | TaskManagement.API | Controllers, DTOs, middleware, startup | Application, and Infrastructure for registration only |

Decisions that apply everywhere:

- **Ports and adapters.** Application defines interfaces, Infrastructure implements them, and the DI container connects them at runtime.
- **Aggregates.** `Project` is the root of its members (`ProjectMember`). `TaskItem` is its own aggregate and refers to its project by `ProjectId`. Aggregates refer to each other by id, never by object.
- **Repositories never save.** The service calls `IUnitOfWork.SaveChangesAsync()` once, as the last step of a use case.
- **Entities protect themselves.** Private setters, private backing lists, public read-only views. State changes only through methods on the entity.
- **EF constructors.** Every entity has a private parameterless constructor, so EF does not run validation when it loads rows.
- **Entities create their own Guid ids** (`ValueGeneratedNever` in EF configuration).
- **Controllers hold no business logic.** They read the request, take the user id from the token, call one service, and return a status code.
- **Reads are lightweight.** A read projects straight into a read-model DTO with `Select`, uses `AsNoTracking`, and is paged (default 20, maximum 50). Writes load entities and go through the domain.
- **Cross-aggregate rules live in the service.** Example: an assignee must be a project member, which involves a task and the project's members.
- **Secrets** (connection string, JWT key) live in user-secrets, never in committed files.

## 3. Glossary

| Term | Meaning |
|---|---|
| User | A registered account (ASP.NET Identity). Identified by a Guid. |
| Project | A workspace owned by one user, containing members and tasks. |
| Member | A user who belongs to a project, with exactly one role in it. |
| Role | Owner, Admin, or Member. It is per project, not global. |
| Actor | The logged-in user performing a request. Always taken from the token, never from the request body. |
| Task | A unit of work inside a project, with status, priority, due date, and an optional assignee. |

## 4. Roles and permissions

Roles are stored per project in `ProjectMembers`. They are not global roles and are not stored in the token, so a role change applies immediately. Anyone who is not a member of a project is refused (403) on every project operation.

| Action | Owner | Admin | Member | Status |
|---|---|---|---|---|
| Create a project | any logged-in user, who becomes the Owner | | | Done |
| List my projects, view a project | yes | yes | yes | Done |
| Delete a project | yes | no | no | Done |
| Add a member | yes | yes | no | Done |
| Remove a member | Admins and Members, never self | Members, and self | self only | Done |
| Change a member's role | yes | Members only (to confirm) | no | Planned |
| Transfer ownership | yes | no | no | Planned |
| Create, list, and edit a task | yes | yes | yes | Done |
| Assign, unassign, and change a task's status | yes | yes | yes | Done |
| Delete a task | yes | yes | no | Done |

## 5. Business rules

### Accounts

- **A1.** Email is required and must be unique.
- **A2.** Password: at least 8 characters with an uppercase letter, a lowercase letter, a digit, and a symbol.
- **A3.** Login failures never reveal whether the email or the password was wrong.
- **A4.** Tokens expire after 60 minutes (configurable).

### Projects

- **P1.** Name is required, trimmed, and at most 100 characters. Description is optional and at most 500.
- **P2.** A project name must be unique per owner, ignoring case. Checked in the service. No database index backs it, because the owner is a membership row and not a column on projects.
- **P3.** The creator automatically becomes the Owner.
- **P4.** A project has exactly one Owner at any time. Enforced in the domain and by a filtered unique index.
- **P5.** Only the Owner can delete a project. Its members and tasks are deleted with it.
- **P6.** A user lists only the projects they belong to, each with their own role and the member count.

### Members

- **M1.** A user can appear in a project's member list only once. Enforced in the domain and by a unique index.
- **M2.** Only existing users can be members. Checked in the service before saving, and backed by a foreign key to the users table.
- **M3.** Owners and Admins can add members. New members always join with the Member role.
- **M4.** Removal follows the table in section 4. The Owner can never be removed. Ownership must be transferred first.
- **M5.** A removal by a plain Member who targets someone else is refused with 403, before the target is looked up, so nothing leaks.
- **M6.** When a member leaves or is removed, their open tasks in that project become unassigned in the same transaction. Completed tasks keep the assignee as history. Tasks in other projects are untouched.

### Tasks

- **T1.** Title is required, trimmed, and at most 200 characters. Description is optional and at most 1000. Enforced in the DTO, the domain, and the database.
- **T2.** Status is Todo, InProgress, or Completed, and starts as Todo. Priority is Low, Medium, or High, and defaults to Medium.
- **T3.** Due date is required and must not be in the past when the task is created. When a task is edited, a past date is refused only if the date changed.
- **T4.** Every task belongs to exactly one project (`ProjectId` is required). Deleting the project deletes its tasks.
- **T5.** Any member can create, edit, assign, unassign, and change the status of a task.
- **T6.** The assignee is optional. When one is set, they must be a member of the project at that moment. An all-zero Guid is refused with 400.
- **T7.** A completed task is final: its status cannot change, and it cannot be edited, assigned, or unassigned.
- **T8.** Only an Owner or Admin can delete a task, including a completed one.
- **T9.** A task is reachable only through its own project. If the task id does not belong to the project id in the URL, the answer is 404.
- **T10.** The assignee is also a foreign key to the users table, with restrict on delete.

## 6. Order of checks and the error contract

Every use case checks things in this order:

1. Does the resource exist? (404)
2. Is the actor allowed? (403)
3. Do the domain rules about the current state allow it? (422 or 409)
4. Does anything outside the aggregate need checking, such as the user existing? (404)
5. Save, always last.

Why this order: an outsider must never learn anything about a project, and an unauthorized request should cost as few database queries as possible.

| Status | Meaning | Raised by |
|---|---|---|
| 400 | Malformed or invalid input | DTO validation, `ArgumentException` |
| 401 | Missing or invalid token | JWT middleware |
| 403 | Logged in but not allowed | `ForbiddenException` |
| 404 | The resource does not exist | `NotFoundException` |
| 409 | Conflicts with existing data, such as a duplicate project name | `ConflictException` |
| 422 | The request is valid but breaks a business rule | `DomainException` |
| 500 | Unexpected. Never intentional. | anything unmapped |

The mapping lives in `GlobalExceptionHandler`. `ForbiddenException` must be listed before `DomainException`, because it inherits from it.

## 7. Endpoints

| Method and path | Purpose | Status |
|---|---|---|
| POST /api/auth/register | Create an account | Done |
| POST /api/auth/login | Get a JWT | Done |
| POST /api/projects | Create a project | Done |
| GET /api/projects | List my projects (paged) | Done |
| GET /api/projects/{projectId} | View a project and its members | Done |
| DELETE /api/projects/{projectId} | Delete a project (Owner only) | Done |
| POST /api/projects/{projectId}/members | Add a member | Done |
| DELETE /api/projects/{projectId}/members/{userId} | Remove a member | Done |
| POST /api/projects/{projectId}/tasks | Create a task | Done |
| GET /api/projects/{projectId}/tasks | List tasks (paged) | Done |
| PUT /api/projects/{projectId}/tasks/{taskId} | Edit a task's details | Done |
| PATCH /api/projects/{projectId}/tasks/{taskId}/status | Change a task's status | Done |
| PUT /api/projects/{projectId}/tasks/{taskId}/assignee | Assign a task | Done |
| DELETE /api/projects/{projectId}/tasks/{taskId}/assignee | Unassign a task | Done |
| DELETE /api/projects/{projectId}/tasks/{taskId} | Delete a task (Owner or Admin) | Done |
| Change member role, transfer ownership | Manage roles | Planned |
| Add member by email | Easier invitations | Planned |
| Filter and sort tasks, my tasks across projects | Usable task lists | Planned |
| Refresh tokens | Longer sessions | Planned, last |

Enums travel as numbers in JSON. TaskStatus: Todo 0, InProgress 1, Completed 2. TaskPriority: Low 0, Medium 1, High 2. ProjectRole: Owner 0, Admin 1, Member 2. Body fields to remember: `taskStatus` (change status), `assigneeId` (assign), `userId` (add a member).

## 8. Decisions

Each row records what was chosen and why. A row marked Open still needs an answer before its feature is built.

| # | Question | Decision | Reason | Status |
|---|---|---|---|---|
| D1 | Is a task inside the Project aggregate? | No. `TaskItem` is its own aggregate with a required `ProjectId`. | No rule needs several tasks at once, the task list is unbounded, and tasks are queried directly. | Decided |
| D2 | Add members by id or email? | By id for now. Email later. | Users do not know ids, but email needs a new identity lookup. | Open |
| D3 | Who can change and delete tasks? | Any member can create, edit, assign, and change status. Only Owner or Admin can delete. | Be permissive where a mistake can be undone and strict where it cannot. | Decided |
| D4 | Delete a project | Hard delete by the Owner only. Members and tasks go with it. | Simplest. Soft delete means every query must filter deleted rows. | Decided |
| D5 | Non-member asking about an existing project | 403 | Project ids are random Guids, so 404 would add little privacy. | Decided |
| D6 | Database index for a unique project name per owner | No. The service check stays. | The owner is a membership row, not a column, so an index cannot express it. | Decided |
| D7 | Paging | `page` and `pageSize`, default 20, maximum 50, offset style. | Task lists stay small, and the cap protects the server. | Decided |
| D8 | How are reads built? | Services for writes. Reads project straight into DTOs. | Reads protect no rules, so they skip entities. | Decided |
| D9 | A member leaves while tasks are assigned to them | Open tasks become unassigned in the same transaction. Completed tasks keep the assignee. | Blocking would trap a member who wants to leave. | Decided |
| D10 | Can a completed task change? | No. Status, details, and assignee are all frozen. | One simple rule. A mistaken completion cannot be undone, so reopening by an Owner or Admin may come later. | Decided |
| D11 | Is the assignee required? | No | A task is often created before anyone is chosen. | Decided |
| D12 | Foreign key from a task to its assignee | Restrict on delete | Deleting a user must not silently erase who did a task. | Decided |

## 9. Known gaps

- Two simultaneous requests can both pass a service-level check. The duplicate project name is the main case, and no database constraint backs it.
- `TransferOwnership` swaps two roles in one save and may collide with the single-owner index. It needs a test before its endpoint is built, and `ChangeMemberRole` still has no actor check.
- The project details response lists members by id only. Names and emails need one batched lookup, not one query per member.
- Members are added by user id. Adding by email is planned.
- The foreign key from a task to its assignee (T10, D12) is decided but not yet in the database. A migration is still needed.
- Automated tests cover the rules above (172 tests: domain unit tests and API integration tests against a real SQL Server). There are no performance or load tests.
- Tokens last 60 minutes and there are no refresh tokens. The development JWT key must be replaced before any deployment.
- Removing a member loads all of that member's open tasks into memory. This is fine at the expected scale.

## 10. Definition of done for a feature

A feature is finished when all of these are true:

1. Its rules are written in section 5 and its endpoint in section 7.
2. The domain method enforces the rules and throws the right exception type.
3. The service follows the check order in section 6. A route with two ids checks that the second belongs to the first, and answers 404 if it does not.
4. The DTO validates the shape of the input: lengths, a nullable type plus `[Required]` for any value that could silently default, and `[NotEmptyGuid]` on ids.
5. Automated tests cover the rules, including the failure cases, and all of them pass.
6. The tests check what was saved, and what was not saved on failures.
7. Where a rule can be a database constraint, it is one. Where it cannot, the gap is listed in section 9.

## 11. Change log

| Date | Change |
|---|---|
| 25 Dec 2026 | Version 0.3. Added 172 automated tests, Docker Compose, and GitHub Actions CI. Marked the assignee foreign key as decided but not yet migrated. |
| 24 Dec 2026 | Version 0.2. Tasks became their own aggregate with a required project. Added the task, member-cleanup, and project-deletion rules, the read endpoints with paging, and decisions D1 to D12. |
| 22 Dec 2026 | Version 0.1 written from existing code and decisions. |