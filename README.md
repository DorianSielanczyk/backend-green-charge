# GreenCharge API

REST API that shows the UK energy mix for today and the next two days, finds the cleanest time to charge an electric car (1–6 h) and lets users book one of four London chargers. Data comes from the public [Carbon Intensity API](https://carbonintensity.org.uk/).

## Tech stack

.NET 10 · ASP.NET Core Web API · PostgreSQL + EF Core · HybridCache · Polly · Serilog · Swagger · xUnit · Docker · GitHub Actions · Render + Supabase

## Getting started

**Docker (recommended):**

```bash
git clone https://github.com/DorianSielanczyk/backend-green-charge.git
cd backend-green-charge
docker compose up --build
```

API: http://localhost:5072 · Swagger: http://localhost:5072/swagger. Migrations run on startup. The local database is separate from the deployed one.

**Without Docker** (.NET 10 SDK and PostgreSQL):

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=greencharge;Username=postgres;Password=<password>" --project src
dotnet run --project src
```

**Tests:** `dotnet test`

## How to use it

Reservation endpoints need the `X-User-Id` header. The frontend generates a random GUID on the first visit and keeps it in Local Storage under the key `userId` (F12 → Application → Local Storage). In Swagger or curl, enter any value and reuse it to act as the same user.

> This is identification, not authentication: anyone who knows an ID can act as that user. It is a deliberate shortcut, because the task did not require accounts. A real app would use OAuth 2.0 / OpenID Connect and take the user from the token.

| Endpoint | |
|---|---|
| `GET /api/energy-mix/daily-summaries` | Daily energy mix |
| `GET /api/best-charging-window?hours=3` | Cleanest charging window |
| `GET /api/chargers` · `GET /api/chargers/{id}/reserved-slots` | Chargers and booked slots |
| `GET` · `POST /api/reservations`, `GET` · `DELETE /api/reservations/{id}` | Your reservations (`X-User-Id` required) |

## Swagger

📘 [Swagger](https://backend-green-charge.onrender.com/swagger). Enabled on the deployed instance on purpose, so you can try the API without running it locally.

> Render's free plan puts the service to sleep. The first request after a break can take about a minute.

## Frontend

This API serves as the data provider for the independent GreenCharge frontend (built with React). The frontend is continuously deployed to Render as a Static Site.

🌐 **Live Application:** [App](https://frontend-green-charge.onrender.com)
