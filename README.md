# Economist API

ASP.NET Core Web API with EF Core + PostgreSQL, plus a Docker setup.

## Structure

- `Api` — web API project (controllers, DI, configuration)
- `Economist.Data` — application data layer (DTOs, services behind interfaces, DI registration)
- `Economist.DataAccess` — EF Core model (DbContext, entities, migrations)
- `Economist.slnx` — solution file
- `Dockerfile` / `docker-compose.yml` — containerized run with PostgreSQL

## Migrations

