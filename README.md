# Economist API

ASP.NET Core Web API with EF Core + PostgreSQL, plus a Docker setup.

## Structure

- `Server/` — .NET solution and projects
- `Api` — web API project (controllers, DI, configuration)
- `Economist.Data` — application data layer (DTOs, services behind interfaces, DI registration)
- `Economist.DataAccess` — EF Core model (DbContext, entities, migrations)
- `Economist.Data.Tests` — unit tests for services (xUnit + EF Core InMemory)
- `Api.Tests` — controller unit tests (xUnit + Moq) and API integration tests (WebApplicationFactory)
- `Economist.slnx` — solution file
- `Client/` — Vue 3 + Vite web UI (left menu, Subdivisions CRUD)
- `Dockerfile`, `Client/Dockerfile` / `docker-compose.yml` — containerized run with PostgreSQL

## Docker

