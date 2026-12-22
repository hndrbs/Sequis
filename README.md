# Sequis API

ASP.NET Core 10 API for insurance applications and images, with JWT authentication and PostgreSQL.

## Quick Start (Docker)

Requirements: Docker and Docker Compose. Compose uses host networking.

1. Create the environment file:

```bash
cp .env.example .env
```

2. Start the API:

```bash
docker compose up --build
```

Open:

- Swagger: http://localhost:5051/swagger
- API base URL: http://localhost:5051

Migrations run automatically on startup.

Stop and remove the containers:

```bash
docker compose down
```

## Run Locally

Requirements: .NET 10 SDK and PostgreSQL.

```bash
cp .env.example .env
psql -h localhost -U postgres -c "CREATE DATABASE sequis;"
dotnet restore
dotnet run --project src/Sequis.Api
```

Edit `.env` if your PostgreSQL connection or JWT settings differ from the defaults. `Jwt__SigningKey` must be at least 32 bytes.

The API runs at `http://localhost:5051`, with Swagger at `http://localhost:5051/swagger` in Development.

To apply migrations manually instead of on startup:

```bash
dotnet ef database update --project src/Sequis.Infrastructure
```

## Logging

Serilog writes to the console and to daily rolling files (`sequis-YYYYMMDD.log`), keeping 7 files with a 10 MB size limit per file.

- Local `dotnet run`: `src/Sequis.Api/logs/`
- Docker Compose: host `./logs` mounted to `/app/logs`

Set `HOST_UID` and `HOST_GID` in `.env` for Docker Compose if your host user IDs are not `1000`.

## Configuration

Required variables:

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string used for local runs. |
| `Jwt__Issuer` | JWT issuer. |
| `Jwt__Audience` | JWT audience. |
| `Jwt__SigningKey` | HMAC signing key, at least 32 bytes. |

Common optional variables:

| Variable | Default | Description |
| --- | --- | --- |
| `Jwt__AccessTokenMinutes` | `5` | Access token lifetime. |
| `Jwt__RefreshTokenDays` | `7` | Refresh token lifetime. |
| `Database__MigrateOnStartup` | `false` | Run migrations on startup. Compose defaults this to `true`. |
| `RateLimiting__Auth__PermitLimit` | `10` | Auth requests allowed per window. |
| `RateLimiting__Auth__WindowSeconds` | `60` | Auth rate-limit window. |
| `RateLimiting__User__PermitLimit` | `60` | Authenticated user requests allowed per window. |
| `RateLimiting__User__WindowSeconds` | `60` | User rate-limit window. |
| `Cors__AllowedOrigins` | `*` | Allowed CORS origins, comma-separated. Use `*` to allow any origin. |
| `ASPNETCORE_ENVIRONMENT` | `Development` | Set to `Production` to disable Swagger. |

## API Endpoints

- `POST /api/auth/register`, `/api/auth/login`, `/api/auth/refresh`, `/api/auth/logout`
- `GET /api/applications`, `POST /api/applications`
- `GET /api/applications/summary` returns `totalCount`, `approvedCount`, `submittedCount`, and `rejectedCount`
- `GET /api/applications/{id}`, `PUT /api/applications/{id}`, `DELETE /api/applications/{id}`
- `GET /api/applications/{id}/images`, `POST /api/applications/{id}/images`
- `GET /api/images/{imageId}`, `DELETE /api/images/{imageId}`

All endpoints except `/api/auth/*` require `Authorization: Bearer <accessToken>`. Images must be JPEG or PNG and must not exceed 5 MB. Errors use RFC 7807 problem details.

## Tests

```bash
dotnet test
```
