# SupportTicket

A helpdesk / customer-support ticketing system built as a layered ASP.NET Core Web API. Customers open tickets, support agents pick them up, work on them, and resolve them, while administrators manage users, categories, and the overall ticket flow.

The solution demonstrates a clean, layered architecture with rich domain behavior, role-based authorization, JWT authentication, and automated tests.

---

## Features

- **Authentication** — register and log in with email/password. Successful authentication returns a JWT access token.
- **Role-based access** — three roles: `Customer`, `SupportAgent`, and `Adminstrator`.
- **Ticket lifecycle** — tickets move through a controlled state machine from creation to resolution and closure, with the ability to reopen resolved tickets.
- **Priority management** — tickets receive a priority (`Low`, `Medium`, `High`, `Critical`) when they are assigned or taken.
- **Assignment and self-service** — agents can be assigned tickets by others or take unassigned tickets themselves.
- **Conversations** — customers and agents exchange comments, agents can write private internal notes, and resolution messages and reopen reasons are recorded as message types.
- **Categories** — administrators create, update, and delete ticket categories.
- **User administration** — administrators can create agents and other administrators, list users, inspect user details, and deactivate or reactivate accounts.
- **Validation** — request models are validated with FluentValidation before reaching application services.
- **Consistent errors** — a global exception handler converts thrown domain/application exceptions into problem details responses.

---

## Architecture

The solution follows a layered (clean-architecture-style) structure:

```
SupportTicket.Domain          Entities, enums, domain exceptions, business rules
        ▲
SupportTicket.Application     Services, commands, queries, DTOs, abstractions
        ▲
SupportTicket.Infrastructure  EF Core, repositories, Identity, JWT, persistence
        ▲
SupportTicket.Api             Controllers, request/response models, validators
```

| Project | Responsibility |
| --- | --- |
| `SupportTicket.Domain` | Core entities (`Ticket`, `Message`, `Category`), enums, domain exceptions, and invariant/state-transition logic. |
| `SupportTicket.Application` | Use cases in `Services` (`TicketService`, `UserService`, `CategoryService`, `AuthService`), command/query objects, DTOs, and repository abstractions. |
| `SupportTicket.Infrastructure` | `ApplicationDbContext`, EF Core entity configurations and migrations, repository implementations, ASP.NET Core Identity integration, JWT token generation, and dependency injection. |
| `SupportTicket.Api` | HTTP layer: controllers, request/response contracts, FluentValidation validators, authorization policies, and application startup. |
| `SupportTicket.Tests` | Domain, application, API, and infrastructure tests (xUnit, FluentAssertions, Moq, EF Core). |

Business rules live in the domain entities. For example, a ticket can only be updated while `Open`, only resolved tickets can be reopened, and resolution requires the ticket to be `InProgress`. Application services coordinate these rules with repositories and persistence.

---

## Tech Stack

- **.NET 9** / ASP.NET Core Web API
- **Entity Framework Core 9** with **SQL Server**
- **ASP.NET Core Identity** for users and roles
- **JWT Bearer** authentication
- **FluentValidation 12**
- **OpenAPI** (`Microsoft.AspNetCore.OpenApi`)
- **xUnit**, **FluentAssertions**, **Moq**, **Microsoft.AspNetCore.Mvc.Testing** for tests

---

## Domain Model

### Ticket

| Field | Description |
| --- | --- |
| `Id` | GUID string identifier |
| `Subject`, `Description` | Ticket content |
| `Status` | Current lifecycle state |
| `Priority` | `Low`, `Medium`, `High`, or `Critical` (set on assignment) |
| `CategoryId` | Category the ticket belongs to |
| `OwnerId` | Customer who created the ticket |
| `AgentId` | Assigned support agent, if any |
| `Messages` | Conversation history |
| `CreatedAt`, `UpdatedAt`, `ResolvedAt`, `ClosedAt` | Timestamps |

**Status flow**

```
Open ──► Assigned ──► InProgress ──► Resolved ──► Closed
  │           │            ▲  │                       
  └──► Taken ─┘            │  └──► WaitingForCustomer
                           │              │
                           └──────────────┘
        (resolved tickets can be reopened by the customer)
```

- `Open` — newly created or unassigned.
- `Assigned` / `Taken` — a support agent owns the ticket.
- `InProgress` — the agent is working on it.
- `WaitingForCustomer` — the agent replied and is waiting for the customer.
- `Resolved` — the agent posted a resolution message.
- `Closed` — the ticket is finalized.

### Message

Messages belong to a ticket and have one of four types:

- `Comment` — public conversation between customer and agent.
- `InternalNote` — visible only to support staff.
- `ResolutionMessage` — posted when an agent resolves a ticket.
- `ReopenReason` — posted by a customer when reopening a resolved ticket.

---

## Roles and Authorization

| Role | Capabilities |
| --- | --- |
| `Customer` | Create and update their own open tickets, view their tickets and details, comment, reopen resolved tickets. |
| `SupportAgent` | View ticket queue and details, take or assign tickets, change priority, comment, add internal notes, resolve tickets. |
| `Adminstrator` | Everything agents can do, plus manage categories, users, ticket assignment/priority, and view admin-level ticket data. |

Authorization policies are defined in `Program.cs`:

- `CanTakeTickets`, `CanAssignTickets`, `CanAddComments`, `CanAddInternalNotes` — agents and administrators.
- `CanManageCategories` — administrators only.

> Note: the administrator role name is spelled `Adminstrator` throughout the codebase.

---

## API Overview

All routes are under `/api`. Most endpoints require a JWT in the `Authorization: Bearer <token>` header.

### Authentication — `/api/auth`

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Register a customer and receive a token. |
| `POST` | `/api/auth/login` | Log in and receive a token. |

### Tickets — `/api/ticket`

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/ticket` | Customer | Create a ticket. |
| `PUT` | `/api/ticket/{ticketId}` | Customer | Update an open ticket. |
| `PUT` | `/api/ticket/{ticketId}/assignment` | Agent / Admin | Assign a ticket to an agent. |
| `PUT` | `/api/ticket/{ticketId}/taking` | Agent / Admin | Take an unassigned ticket. |
| `PUT` | `/api/ticket/admin/{ticketId}/priority` | Admin | Change priority. |
| `PUT` | `/api/ticket/agent/{ticketId}/priority` | Agent | Change priority on an owned ticket. |
| `GET` | `/api/ticket/admin` | Admin | List all tickets. |
| `GET` | `/api/ticket/agent` | Agent | List the agent's ticket queue. |
| `GET` | `/api/ticket/customer` | Customer | List the customer's tickets. |
| `GET` | `/api/ticket/admin/details` | Admin | Detailed ticket view. |
| `GET` | `/api/ticket/agent/details` | Agent | Detailed ticket view for agents. |
| `GET` | `/api/ticket/customer/details` | Customer | Detailed ticket view for customers. |
| `POST` | `/api/ticket/agent/{ticketId}/comments` | Agent / Admin | Add an agent comment. |
| `POST` | `/api/ticket/customer/{ticketId}/comments` | Agent / Admin | Add a customer comment (on behalf of the customer). |
| `POST` | `/api/ticket/{ticketId}/internal-notes` | Agent / Admin | Add an internal note. |
| `POST` | `/api/ticket/agent/{ticketId}/resolve` | Agent | Resolve a ticket with a resolution message. |
| `POST` | `/api/ticket/customer/{ticketId}/reopen` | Customer | Reopen a resolved ticket with a reason. |
| `DELETE` | `/api/ticket/admin/{ticketId}/unassign` | Customer | Remove the current assignment. |

Listing and search endpoints accept query parameters for filtering and paging (see the request models under `SupportTicket.Api/Requests`).

### Categories — `/api/category`

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `GET` | `/api/category` | Anonymous | List categories. |
| `GET` | `/api/category/{categoryId}` | Anonymous | Get a category by ID. |
| `GET` | `/api/category/{name}` | Anonymous | Get a category by name. |
| `POST` | `/api/category` | Admin | Create a category. |
| `PUT` | `/api/category/{categoryId}` | Admin | Update a category. |
| `DELETE` | `/api/category/{categoryId}` | Admin | Delete a category. |

### Users — `/api/user`

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/user/add/admin` | Admin | Create an administrator. |
| `POST` | `/api/user/add/agent` | Admin | Create a support agent. |
| `GET` | `/api/user` | Admin | List users. |
| `GET` | `/api/user/details` | Admin | Get user details. |
| `PUT` | `/api/user/inactive/{userId}` | Admin | Deactivate a user. |
| `PUT` | `/api/user/reactive/{userId}` | Admin | Reactivate a user. |

In development, the OpenAPI document is served by the API (`MapOpenApi`) and can be inspected with any OpenAPI viewer or HTTP client.

---

## Configuration

Configuration lives in `SupportTicket.Api/appsettings.json`:

```json
{
  "Jwt": {
    "Audience": "SupportTicket.Client",
    "Issuer": "SupportTicket.Api",
    "ExpiresInMinutes": 15,
    "Key": "<signing-key>"
  },
  "ConnectionStrings": {
    "SqlServer": "Data Source=.;Initial Catalog=SupportTicketDb;Integrated Security=True;Encrypt=True;Trust Server Certificate=True"
  },
  "AdminAccount": {
    "FirstName": "Khalid",
    "LastName": "Younes",
    "Username": "Kh-Yo",
    "Email": "admin@example.com",
    "Password": "Password123!"
  }
}
```

| Section | Purpose |
| --- | --- |
| `Jwt` | Issuer, audience, lifetime, and symmetric signing key. Must be long enough for HMAC-SHA256. |
| `ConnectionStrings:SqlServer` | SQL Server database used by EF Core. |
| `AdminAccount` | Default administrator created during startup seeding. |

For real deployments, override the JWT key, connection string, and admin credentials with environment variables, user secrets, or another configuration provider. Do not ship the development values above.

---

## Getting Started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server (LocalDB, Express, or a full instance)
- Optional: `dotnet-ef` tool for managing migrations

### Run the API

```bash
dotnet restore
dotnet run --project SupportTicket.Api
```

On startup the API:

1. Applies pending EF Core migrations.
2. Seeds the `Customer`, `SupportAgent`, and `Adminstrator` roles.
3. Ensures the default administrator account from `AdminAccount` exists.

You can then register a customer via `POST /api/auth/register` or log in as the seeded administrator.

### Migrations

Migrations are applied automatically at startup. To manage them manually:

```bash
dotnet ef migrations add <MigrationName> \
  --project SupportTicket.Infrastructure \
  --startup-project SupportTicket.Api

dotnet ef database update \
  --project SupportTicket.Infrastructure \
  --startup-project SupportTicket.Api
```

---

## Testing

The test project covers the domain model, application services, repositories (SQLite/in-memory EF Core), and API behavior with a custom `WebApplicationFactory`.

```bash
dotnet test SupportTicket.Tests
```

The tests are written with xUnit and organized by layer:

- `SupportTicket.Tests/Domain` — entity rules and value behavior.
- `SupportTicket.Tests/Application` — service use cases with test doubles.
- `SupportTicket.Tests/Infrastructure` — repository and persistence tests.
- `SupportTicket.Tests/Api` — controller/endpoint tests using a test authentication handler.

---

## Project Layout

```
SupportTicket.sln
├── SupportTicket.Api
│   ├── Controllers        Auth, Ticket, Category, User
│   ├── Requests           Incoming request models
│   ├── Responses          Outgoing response models
│   ├── Validators         FluentValidation validators
│   ├── Extensions         Mapping and claims helpers
│   ├── Defaults           Policy names
│   ├── GlobalExceptionHandler.cs
│   └── Program.cs
├── SupportTicket.Application
│   ├── Services           AuthService, TicketService, UserService, CategoryService
│   ├── Commands / Queries Use-case inputs
│   ├── Dtos               Internal data shapes
│   ├── Abstractions       Repository and provider interfaces
│   ├── Enums              OwnerType, OwneringType, etc.
│   └── Defaults           Role and policy constants
├── SupportTicket.Domain
│   ├── Entities           Ticket, Message, Category
│   ├── Enums              TicketStatus, TicketPriority, MessageType
│   ├── Exceptions         Domain-specific exceptions
│   └── Extensions         Guard/validation helpers
├── SupportTicket.Infrastructure
│   ├── Persistence        DbContext, entity configurations, migrations, Identity
│   ├── Repositories       EF Core repository implementations
│   ├── Providers          Auth and JWT providers
│   ├── Options            JwtDetails, AccountDetails
│   └── DependencyInjection.cs
└── SupportTicket.Tests
    ├── Domain
    ├── Application
    ├── Infrastructure
    └── Api
```
