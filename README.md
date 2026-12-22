# Sequis API

ASP.NET Core 10 API for insurance applications and images, with JWT authentication and PostgreSQL.

## Quick Start (Docker Compose)

Requirements: Docker and Docker Compose.

1. Clone both repositories as siblings:

```bash
git clone https://github.com/hndrbs/Sequis.git
git clone https://github.com/hndrbs/sequis-fe.git
```

The expected layout is:

```text
root/
├── Sequis/
└── sequis-fe/
```

If the frontend is elsewhere, set `FRONTEND_CONTEXT=/path/to/sequis-fe` in `.env`.

2. Create the environment file:

```bash
cd Sequis
cp .env.example .env
```

3. Start the full stack:

```bash
docker compose up --build
```

This starts PostgreSQL, the API, and the frontend. It waits for PostgreSQL to become healthy and applies database migrations automatically.

Open:

- Frontend: http://localhost:3000
- Swagger: http://localhost:5051/swagger
- API base URL: http://localhost:5051

Stop the stack:

```bash
docker compose down
```

To also remove the PostgreSQL data volume:

```bash
docker compose down -v
```

## Build the Docker Image

```bash
docker build -t sequis-api .
```

Running the API image alone requires a reachable PostgreSQL instance and the settings listed under Configuration. Docker Compose is the easiest way to run the full stack.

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

Settings are read from environment variables and applied on restart. For Docker Compose, edit `.env` and run `docker compose up -d` to recreate the containers with the new settings; do not use `--build`.

Required variables:

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string used for local runs. |
| `Jwt__Issuer` | JWT issuer. |
| `Jwt__Audience` | JWT audience. |
| `Jwt__SigningKey` | HMAC signing key, at least 32 bytes. |

Docker Compose PostgreSQL settings:

| Variable | Default | Description |
| --- | --- | --- |
| `POSTGRES_HOST` | `postgres` | PostgreSQL host used by the API container. |
| `POSTGRES_DB` | `sequis` | Database name. |
| `POSTGRES_USER` | `postgres` | Database user. |
| `POSTGRES_PASSWORD` | `postgres` | Database password. |
| `FRONTEND_CONTEXT` | `../sequis-fe` | Path to the frontend repository for Docker Compose. |
| `FRONTEND_PORT` | `3000` | Host port published for the frontend. |
| `VITE_API_URL` | `http://localhost:5051` | API base URL baked into the frontend build. |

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
