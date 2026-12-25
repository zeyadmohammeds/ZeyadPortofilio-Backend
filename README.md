# Portfolio Backend API

An ASP.NET Core Web API for a developer portfolio and administration dashboard, organized with Clean Architecture principles.

> **Security note:** Never publish real credentials, access tokens, connection strings, or production secrets in documentation or source control. Configure secrets through environment variables or a local, untracked configuration file.

## Architecture

- `src/Domain` — core entities, enums, and business models
- `src/Application` — use cases, CQRS/MediatR, validation, DTOs, mapping, and interfaces
- `src/Infrastructure` — Entity Framework Core, persistence, repositories, and external-service implementations
- `src/API` — controllers, middleware, authentication, authorization, Swagger, rate limiting, and health checks

## Capabilities

- JWT authentication with refresh-token support
- Role- and policy-based authorization
- BCrypt password hashing
- Centralized exception handling
- Request/response logging middleware
- Configurable CORS policy
- IP-based rate limiting, including stricter login limits
- DTO-based request handling to reduce over-posting risks

## API overview

The following routes are documented by this project; confirm route availability against the current implementation and Swagger output.

| Area | Method | Route |
|---|---|---|
| Projects | GET | `/api/v1/projects` |
| Project details | GET | `/api/v1/projects/{id}` |
| Education | GET | `/api/v1/education` |
| Certificates | GET | `/api/v1/certificates` |
| Certificate details | GET | `/api/v1/certificates/{id}` |
| Contact | POST | `/api/v1/contact` |
| Login | POST | `/api/v1/auth/login` |
| Refresh token | POST | `/api/v1/auth/refresh` |
| Current user | GET | `/api/v1/auth/me` |
| Admin statistics | GET | `/api/v1/admin/stats` |
| Admin projects CRUD | GET/POST/PUT/DELETE | `/api/v1/admin/projects` |
| Admin education CRUD | GET/POST/PUT/DELETE | `/api/v1/admin/education` |
| Admin certificates CRUD | GET/POST/PUT/DELETE | `/api/v1/admin/certificates` |
| Admin contact management | GET/PATCH/DELETE | `/api/v1/admin/contact` |
| Admin upload | POST | `/api/v1/admin/upload` |

### MCP Server (Model Context Protocol)

The backend exposes an **MCP server** at `/sse` (HTTP transport) so AI assistants like ChatGPT can query and manage your portfolio data.

**Available MCP tools:**
- `GetProfile` — Portfolio profile (name, title, bio, skills, availability)
- `ListSkills` — Skills grouped by category (backend, frontend, devops, tools, databases)
- `ListProjects` / `GetProject` / `CreateProject` / `UpdateProject` / `DeleteProject`
- `ListCertificates` / `GetCertificate` / `CreateCertificate` / `UpdateCertificate` / `DeleteCertificate`
- `ListEducation`
- `SubmitContact`
- `GetStats` — Admin dashboard statistics

**Connect ChatGPT:** Add this to your MCP client config:
```json
{
  "mcpServers": {
    "zeyad-portfolio": {
      "url": "http://localhost:5098/sse"
    }
  }
}
```

### Certificates (New)

Full CRUD for professional certifications with:
- Name, issuer, credential ID, issue/expiry dates
- Verification URL, badge image URL, description, skill tag
- Verified status badge
- Seeded with 4 starter certificates (AWS, Azure, Meta React, ASP.NET Core)


## Technology

- ASP.NET Core / C#
- Entity Framework Core
- SQL Server
- MediatR and validation
- JWT-based authentication
- Swagger / OpenAPI

## Run locally

Prerequisites: a compatible .NET SDK and a reachable SQL Server instance.

1. Configure `ConnectionStrings:DefaultConnection` in your local configuration.
2. Restore dependencies:

   ```bash
   dotnet restore
   ```

3. Apply migrations using the repository's configured startup and infrastructure projects:

   ```bash
   dotnet ef database update --project src/Infrastructure --startup-project src/API
   ```

4. Start the API:

   ```bash
   dotnet run --project src/API
   ```

5. Open the Swagger URL printed by the application.

### Production deployment (RunASP / MonsterASP)

A password-less Web Deploy profile lives at `src/API/Properties/PublishProfiles/runasp.pubxml`.
The panel-issued `*.publishSettings` file (which contains the password) is gitignored —
never commit it. Deploy with the password passed only on the command line:

```bash
dotnet publish src/API/Portfolio.API.csproj -c Release \
  -p:PublishProfile=runasp -p:Password="<panel-password>"
```

Notes:

- `appsettings*.json` are excluded from the publish package (`CopyToPublishDirectory=Never`
  in `Portfolio.API.csproj`) so the server-side configuration — which holds the real SQL
  connection string and JWT key — is never overwritten.
- EF migrations apply automatically on startup (`DbSeeder` calls `MigrateAsync` for
  relational databases), including the Certificates table.
- Set a real `Jwt__Key` environment variable / panel app setting in production; the
  startup fallback key is for development only.

## Configuration and security

- Do not commit real passwords, signing keys, API keys, or production connection strings.
- Use user secrets or environment variables for local development and your hosting provider's secret manager in deployment.
- Create or reset the initial administrator through a secure setup process; do not rely on credentials stored in a README.
- Restrict CORS origins to trusted frontends before deployment.
- Use HTTPS in production and rotate any secret that may previously have been exposed.

## Frontend integration

Set the frontend's API base URL to the running backend and use the versioned routes above. Follow the application's authentication and refresh-token flow; avoid storing long-lived credentials in insecure client-side storage.

## Project status

This repository is provided as a portfolio project. Review configuration, migrations, and deployment settings for your environment before using it in production.

## Author

**Zeyad Mohammed** — [GitHub](https://github.com/zeyadmohammeds)
