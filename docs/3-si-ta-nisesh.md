# Si ta nisësh

## Mënyra e shpejtë: vetëm Docker

```bash
docker compose up --build
```

Hap **http://localhost:3000** dhe kliko një nga butonat demo (Customer, Agent, Manager, Admin). Fjalëkalimi është `Demo123!`.

Kjo nis 3 container-a: `postgres`, `api` dhe `web`. Ti hap vetëm `localhost:3000`.

Email-at shfaqen në log-un e API-së: `docker logs teamdesk-api`.

## Kur punon me kodin

Ke nevojë për .NET 10, Node.js 22 dhe Docker.

```bash
docker compose up -d postgres                 # 1. vetëm databaza
cd backend && dotnet run --project TeamDesk.Api   # 2. API (krijon tabelat dhe demo data)
cd frontend && npm install && npm run dev        # 3. frontend
```

Hap **http://localhost:3000**. Swagger (për të provuar API-n direkt) është te http://localhost:5080/swagger.

## Testet

```bash
cd backend
dotnet test        # 91 teste. Integration tests kërkojnë Docker të ndezur.
```

GitHub Actions i nis vetë në çdo push (`.github/workflows/ci.yml`).

## Opsionale: email-at në browser

```bash
EMAIL_HOST=mailpit docker compose --profile email up --build
```

Email-at i sheh te http://localhost:8025.

## Fillo nga zero

```bash
docker compose down -v    # -v fshin databazën dhe file-at e ngarkuar
```
