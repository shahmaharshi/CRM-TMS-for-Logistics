# AutoTransport SaaS CRM/TMS Platform

A full-stack, multi-tenant SaaS product for auto transport companies built with **ASP.NET Core 8 MVC**, **Razor Views**, **SignalR**, **EF Core**, and **Clean Architecture**.

## What It Does

Full lifecycle management from lead to delivered vehicle:

```
Lead → Quote → E-Sign → Confirm → Dispatch → Deliver → Invoice
```

## Modules Included (Phase 1)

| Module | Features |
|---|---|
| CRM | Leads, quotes, assignment, follow-ups, conversion |
| Orders | Full order lifecycle, e-signature, carrier pay, profit tracking |
| Dispatches | Carrier assignment, real-time status, pickup/delivery confirmation, timeline |
| Carriers | Profile management, insurance tracking, dispatch history, ratings |
| Dashboard | Live KPIs, revenue chart, lead pipeline, recent activity |
| Invoicing | Auto-generate & email invoices on order completion |
| Notifications | Real-time SignalR alerts on every status change |
| Audit Trail | Every action logged with user, timestamp, old/new values |
| Multi-Tenancy | Full data isolation per company via EF Core Global Query Filters |
| Auth | Session-based login, 4 roles (Admin/Dispatcher/SalesRep/Driver) |

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 MVC |
| Views | Razor (.cshtml) |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / Web) |
| Database | SQL Server + EF Core 8 |
| Real-time | SignalR |
| Auth | Session-based + Role-based access |
| Email | SMTP (Mailtrap for dev) |
| Containers | Docker + Docker Compose |

## Project Structure

```
AutoTransportSaaS/
├── src/
│   ├── AutoTransport.Domain/          # Entities, Enums — no dependencies
│   │   └── Entities/                  # Lead, Order, Dispatch, Carrier, AppUser, Invoice, AuditLog
│   ├── AutoTransport.Application/     # Interfaces, DTOs
│   ├── AutoTransport.Infrastructure/  # EF Core, Repositories, Services
│   │   ├── Persistence/AppDbContext.cs (multi-tenant global filters)
│   │   ├── Repositories/              # All repository implementations
│   │   └── Services/                  # TenantContext, NotificationService, PasswordHasher
│   └── AutoTransport.Web/             # ASP.NET Core MVC
│       ├── Controllers/               # Account, Dashboard, Leads, Orders, Dispatches, Carriers
│       ├── Views/                     # All Razor views
│       │   ├── Account/Login.cshtml
│       │   ├── Dashboard/Index.cshtml
│       │   ├── Leads/Index, Create, Details
│       │   ├── Orders/Index, Details
│       │   ├── Dispatches/Index, Create, Details
│       │   └── Carriers/Index, Create, Details
│       ├── Hubs/NotificationHub.cs    # SignalR real-time
│       ├── Middleware/RequireAuth.cs  # Session auth filter
│       └── wwwroot/css/site.css      # Full professional UI
└── tests/AutoTransport.Tests/
```

## Quick Start

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)
- SQL Server (or Docker)

### Run Locally

```bash
git clone https://github.com/shahmaharshi/auto-transport-crm.git
cd AutoTransportSaaS/src/AutoTransport.Web
dotnet run
```

Open: `https://localhost:5001`

### Demo Login
| Field | Value |
|---|---|
| Company ID | `demo` |
| Email | `admin@demo.com` |
| Password | `Admin123!` |

Other demo users: `dispatcher@demo.com` / `Demo123!` and `sales@demo.com` / `Demo123!`

### Run with Docker

```bash
docker-compose up --build
```

## License
MIT — build on it, sell it, make it your own.
