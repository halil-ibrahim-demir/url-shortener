# URL Shortener – From Code to Production

A small ASP.NET Core (.NET 11) URL shortener, packaged with Docker, built and tested by
GitHub Actions, and monitored with Prometheus and Grafana. ESOF401 final project.

![Architecture](docs/architecture.png)

## Endpoints

| Method | Path | What it does |
|---|---|---|
| GET | `/health` | Returns the status of the application |
| POST | `/shorten` | Creates a short link from `{"url": "https://..."}` |
| GET | `/stats/{code}` | Shows the target URL, click count and creation time |
| GET | `/{code}` | Redirects to the original URL |

Links are kept in memory, so they are lost when the application restarts.

## Settings (environment variables)

| Name | Default | Meaning |
|---|---|---|
| `STUDENT_ID` | `unknown` | Added to every log line |
| `MAX_LINKS` | `1000` | Store limit; when full, `/shorten` returns 503 and logs an Error |

## Run everything with Docker Compose

Requirements: Docker Desktop.

```bash
docker compose up --build
```

- Application: http://localhost:8080/health
- Metrics: http://localhost:8080/metrics
- Prometheus: http://localhost:9090
- Grafana: http://localhost:3000

Stop with `Ctrl+C`, then `docker compose down`.

## Run only the application

```bash
docker build -t url-shortener .
docker run --rm -p 8080:8080 -e STUDENT_ID=12345 url-shortener
```

## Try it (PowerShell)

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:8080/shorten -ContentType "application/json" -Body '{"url":"https://example.com"}'
```

## Tests

Requires the .NET 11 SDK.

```bash
dotnet test
```

## Logging

Logs are written to the console as structured JSON (Serilog):

- **Information** – a link was created or used
- **Warning** – a client mistake (invalid URL, unknown code)
- **Error** – the application cannot do its job (link store is full)

## CI pipeline

On every push to `main`, GitHub Actions (`.github/workflows/ci.yml`) runs:
build → test → package (Docker image). The image is built to verify packaging;
it is not pushed to a registry.
