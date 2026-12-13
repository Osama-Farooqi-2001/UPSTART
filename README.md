# UPSTART

One-Point Solution for Entrepreneurs — ASP.NET Core 9 API + React frontend.

## Structure

- `Upstart OPSE/` — .NET API
- `Upstart OPSE/One-Point-Solution-For-Entrepreneurs/` — React (Vite) frontend
- `Upstart OPSE.sln` — solution file

## Setup

1. Copy `Upstart OPSE/appsettings.Example.json` → `appsettings.json` and fill secrets locally (file is gitignored).
2. Restore DB / connection string.
3. Run API: `dotnet run --project "Upstart OPSE"`
4. Frontend: `cd "Upstart OPSE/One-Point-Solution-For-Entrepreneurs" && npm i && npm run dev`

## Deploy notes

- Do **not** commit `appsettings.json` / Production secrets.
- On MonsterASP / Azure, set `ASPNETCORE_ENVIRONMENT=Production` and `ConnectionStrings__Upstart` (and other secrets) as environment variables.
