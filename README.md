# RobotStore

RobotStore is an e-commerce platform for browsing and purchasing robots, managing inventory, processing orders, and managing customer accounts.

The platform is designed to be reliable, maintainable, and capable of evolving as business requirements and demand change.

## Technology Stack

| Area | Technology |
| --- | --- |
| Frontend | React, TypeScript, Vite |
| Backend | ASP.NET Core Web API, C# |
| Persistence | Entity Framework Core, Azure SQL Database |
| Frontend hosting | Azure Static Web Apps |
| Backend hosting | Azure App Service |
| CI/CD | GitHub Actions |

## Repository

RobotStore uses a monorepo. The frontend and backend are separate deployment units.

## Local Development

The application has not yet been scaffolded. Exact prerequisites, configuration keys, build and run commands, and database migration instructions will be documented here as they are established.

The intended development environment uses the .NET SDK, Node.js, and a dedicated Azure SQL development database. Development and deployed environments must use separate databases. Credentials and environment-specific settings must not be committed to source control.

## Documentation

- [Architecture](docs/architecture/architecture.md): system structure and architectural constraints.
- `docs/architecture/adr/`: significant architectural decisions and their rationale, as they are recorded.
- [Agent instructions](AGENTS.md): persistent engineering and development workflow guidance.
