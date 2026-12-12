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

Configure local DB container by setting password for `MSSQL_SA_PASSWORD` in `infrastructure/.env`. Then add an `appsettings.Local.json` and include a connection string with that same password, such as `Server=localhost,1433;Database=RobotStore;User Id=sa;Password=SecurePassword!;Encrypt=True;TrustServerCertificate=True;`.

EF uses the Development appsettings by default. Override this with the --environment flag:
`dotnet ef db update -- --environment Local`

## Documentation

- [Architecture](docs/architecture/architecture.md): system structure and architectural constraints.
- `docs/architecture/adr/`: significant architectural decisions and their rationale, as they are recorded.
- [Agent instructions](AGENTS.md): persistent engineering and development workflow guidance.
