# Architecture

BusinessCore.slnx contains one ASP.NET Core host, three class libraries and a test project. The table lists direct production project references as declared in the project files.

| Project | References | Responsibility |
| --- | --- | --- |
| BusinessCore.Domain | None | Shared business rules and invariants. |
| BusinessCore.Application | Domain | Use cases and contracts for external capabilities. |
| BusinessCore.Infrastructure | Application | External adapters, including the PostgreSQL provider and EF Core context. |
| BusinessCore.Api | Application, Infrastructure | Register implementations at startup, map controllers and translate HTTP requests and responses. |

The API calls Infrastructure's `AddBusinessCorePersistence` at startup. It registers `BusinessCoreDbContext` per scope and reads `ConnectionStrings:BusinessCore` when a context is requested. HTTP startup checks the trusted business ID and settings. The explicit bootstrap command provisions the business and first Owner in an already migrated database. Domain and Application have no dependency on EF Core.

## Shared and product code

Keep a rule in the core when its meaning is shared across products. A veterinary clinical record, for example, belongs to the veterinary product. That product can consume the core through its MVC, REST or MCP interfaces. The host exposes the sample forecast, cookie authentication, customer and catalog management, calendar management, availability checks, and appointment booking and status endpoints scoped to the configured business.

ApplicationUser and ApplicationRole are Identity types in Infrastructure. BusinessMembership is a Domain entity referencing the business, account and role by ID. Infrastructure maps all three foreign keys and registers the EF stores, Identity managers and application cookie. Pending booking creation checks the membership role and customer ownership inside the transaction. [Identity storage and permissions](database.md#business-and-identity)

The HTTPS session boundary exposes `POST /api/auth/login`, `POST /api/auth/logout` and `GET /api/auth/me`. Login checks the Identity password and confirmed email, account lockout, the configured active business and current membership. Each authenticated request rechecks membership, business, account and security stamp. The protected, host-only cookie has an absolute 30-minute ticket lifetime, HttpOnly, Secure and SameSite=Strict. Logout rotates the account stamp and signs out all its sessions. Public registration and interactive second-factor flows are deferred. Accounts requiring a second factor cannot use this password-only surface.

Email confirmation and password recovery use Identity's Data Protection token provider. The API queues email requests before looking up accounts. A background worker sends eligible messages through the deployment's `IAccountEmailSender`. The account operations preserve memberships and profiles. A successful reset rotates the security stamp and invalidates outstanding reset tokens and sessions. [Recovery contracts and deployment requirements](development.md#email-confirmation-and-password-recovery)

HTTP adapters obtain the actor ID from `ICurrentUser` and pass it to application commands. Ticket claims identify the account and issuing business. Resource authorization continues to use live membership-role grants under the existing transaction protocol. [Local session test](development.md#test-a-cookie-session-locally)

The chosen direction is a modular monolith. Define feature boundaries as use cases emerge inside the single host. Record changes to the project boundaries in an ADR. [Modular monolith decision](decisions/0001-modular-monolith.md)
