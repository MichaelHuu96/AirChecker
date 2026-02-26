# AirChecker C# Backend (Azure Functions)

This replaces the Python API with a .NET isolated Azure Functions app while keeping the same routes:

- `GET /health`
- `POST /readings`
- `GET /readings/latest?device_id=esp32-room-1`
- `GET /readings?device_id=esp32-room-1&limit=100`

## Prerequisites

- .NET 8 SDK
- Azure Functions Core Tools v4

## Run locally

1. Open a terminal in `Backend/AirChecker.Functions`
2. Restore and run:

```powershell
dotnet restore
& "C:\Program Files\Microsoft\Azure Functions Core Tools\func.exe" start --port 8000
```

This setup runs on port `8000`, so your URLs become:

- `http://localhost:8000/health`
- `http://localhost:8000/readings/latest?device_id=esp32-room-1`
- `http://localhost:8000/readings?device_id=esp32-room-1&limit=100`

## ESP32 URL update

Point the ESP32 backend URL to:

`http://<your-pc-ip>:8000/readings`

Example:

`http://192.168.111.2:8000/readings`

## Frontend integration (React/Vue + Next/Nuxt + TypeScript)

Use a shared API base:

`NEXT_PUBLIC_API_BASE=http://localhost:8000` (Next.js)

or

`NUXT_PUBLIC_API_BASE=http://localhost:8000` (Nuxt)

Example fetch for latest:

```ts
const res = await fetch(`${API_BASE}/readings/latest?device_id=esp32-room-1`);
const latest = await res.json();
```

Example fetch for chart history:

```ts
const res = await fetch(`${API_BASE}/readings?device_id=esp32-room-1&limit=200`);
const history = await res.json();
```

## Notes

- Uses SQLite (`airchecker.db`) in the `Backend` folder.
- DB path is configured via `AIRCHECKER_DB_PATH` in `local.settings.json`.
- Keep your Python backend files if you want fallback during migration.
