# Moduli 11: Docker për krejt aplikacionin

> Qëllimi: kushdo (edhe një rekrutues) e nis TeamDesk me **një komandë**, pa instaluar .NET ose Node.

## Dy mënyra

```bash
# 1. Për zhvillim: vetëm databaza dhe Mailpit. Kodin e nis vetë nga IDE.
docker compose up -d

# 2. Krejt aplikacioni: databaza, Mailpit, API dhe frontend
docker compose --profile app up --build
```

| Adresa | Çka është |
|---|---|
| http://localhost:3000 | Aplikacioni (login me butonat demo) |
| http://localhost:5080/health | Health check i API-së |
| http://localhost:8025 | Mailpit: email-at që dërgon aplikacioni |

`profiles: ["app"]` te `api` dhe `web` do të thotë: këto nisen vetëm kur shkruan `--profile app`. Kështu i njëjti file shërben për të dyja rastet.

## Struktura

```
teamdesk/
├── docker-compose.yml      ← postgres, mailpit, api, web
├── backend/
│   ├── Dockerfile          ← build me SDK, run me runtime
│   └── .dockerignore       ← bin/, obj/, tests/ s'kopjohen
└── frontend/
    ├── Dockerfile          ← npm ci → build → server.js
    └── .dockerignore       ← node_modules/, .next/
```

## Multi-stage build

Çdo Dockerfile ka disa "stage". Vetëm i fundit bëhet image.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build    # ~900 MB, ka kompajlerin
RUN dotnet publish ... -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0          # ~230 MB, vetëm runtime
COPY --from=build /app .
```

Image-i final s'ka kompajler, s'ka kod burimor, vetëm DLL-të. Më i vogël dhe më i sigurt.

### Pse kopjohen .csproj-të veç?

```dockerfile
COPY src/TeamDesk.Api/TeamDesk.Api.csproj src/TeamDesk.Api/
RUN dotnet restore ...
COPY src/ src/
```

Docker e ruan (cache) çdo hap. Nëse ndryshon vetëm kodi, `restore` s'bëhet prapë, sepse `.csproj`-të s'kanë ndryshuar. Build-i i dytë është shumë më i shpejtë.

### USER app / USER node

Të dy container-at punojnë **pa root**. Nëse dikush gjen një bug në aplikacion, s'ka të drejta root brenda container-it.

## Konfigurimi me environment variables

Në .NET, `__` (dy nënvizime) do të thotë `:` në `appsettings.json`:

```yaml
environment:
  ConnectionStrings__Default: "Host=postgres;..."   # = ConnectionStrings:Default
  Jwt__SigningKey: "..."                            # = Jwt:SigningKey
  Database__SetupOnStartup: "true"
```

Brenda Docker, `localhost` është vetë container-i. Prandaj API e gjen databazën me emrin e shërbimit: `Host=postgres`, dhe Mailpit me `Email__Host: mailpit`.

### Database:SetupOnStartup

Në development, API bën migrations dhe seed vetë. Në Docker aplikacioni punon si **Production** (pa Swagger), prandaj e ndezim me këtë flag:

```csharp
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:SetupOnStartup"))
{
    await app.SetupDatabaseAsync();
}
```

## Dy probleme dhe si u zgjidhën

### 1. API_URL duhet në build, jo vetëm në start

`next.config.ts` e lexon `API_URL` për rewrite-in `/api/*`. Next.js e shkruan rewrite-in **brenda build-it**. Nëse e jep vetëm kur niset container-i, është vonë. Prandaj:

```dockerfile
ARG API_URL=http://api:8080
ENV API_URL=$API_URL
RUN npm run build
```

### 2. Cookie "Secure" pa HTTPS

Refresh cookie ka `Secure = true`, që do të thotë "dërgoje vetëm me HTTPS". Por në Docker lokal kemi `http://localhost:3000`.

Zgjidhja: browser-at e trajtojnë `localhost` si adresë të sigurt, kështu cookie funksionon. Në një server të vërtetë do kishte HTTPS gjithsesi (p.sh. me Caddy ose Nginx përpara).

## Volumet

| Volume | Çka ruan |
|---|---|
| `postgres-data` | Databazën. Mbetet edhe pas `docker compose down` |
| `uploads` | File-at e ngarkuar te tiketat |

Për të filluar nga zero: `docker compose --profile app down -v` (`-v` fshin volumet).

## Si u testua

1. `docker compose --profile app up --build`
2. `/health` → 200, `/login` → 200
3. Skripta në browser: klienti krijon tiketë me file → agjenti e merr dhe e zgjidh → klienti e mbyll. Funksionoi njësoj si pa Docker.

## Pyetje intervistë

1. **Çka është multi-stage build?** Disa `FROM` në një Dockerfile: ndërton në një image të madh, kopjon vetëm rezultatin në një image të vogël.
2. **Pse s'përdor `localhost` brenda container-it?** Çdo container ka rrjetin e vet. Docker Compose u jep shërbimeve emra (`postgres`, `api`) që punojnë si adresa.
3. **Ku do e mbaje JWT key-n në produksion?** Jo në `docker-compose.yml`, por në një secret store (GitHub Secrets, Azure Key Vault, Docker secrets) dhe e jep si environment variable.
