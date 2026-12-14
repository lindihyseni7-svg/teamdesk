# Moduli 1: Setup i projektit

> Qëllimi: një API që niset, lidhet me PostgreSQL dhe ka strukturën e duhur para se të shkruajmë logjikë biznesi.

## Çka u ndërtua

- Solution `.NET 10` me 4 projekte dhe 2 projekte testesh
- PostgreSQL në Docker (`docker-compose.yml`)
- EF Core me emra `snake_case` dhe migrimi i parë
- Swagger UI, `/health`, gabime në format ProblemDetails

## Struktura e backend-it

```
backend/
├── TeamDesk.slnx                 ← solution: lidh të gjitha projektet
├── src/
│   ├── TeamDesk.Domain/          ← entitetet (Ticket, User...) dhe rregullat. S'varet nga asgjë.
│   ├── TeamDesk.Application/     ← logjika e biznesit (services, DTO, validime)
│   ├── TeamDesk.Infrastructure/  ← databaza, JWT, email, skedarë
│   └── TeamDesk.Api/             ← controllers dhe konfigurimi i HTTP
└── tests/
    ├── TeamDesk.UnitTests/
    └── TeamDesk.IntegrationTests/
```

**Rregulla e artë:** varësitë shkojnë vetëm nga jashtë drejt brendisë.

```
Api ──► Application ──► Domain
 │            ▲
 └──► Infrastructure
```

- `Domain` nuk di që ekziston databaza apo HTTP.
- `Application` thotë *çka* duhet bërë dhe përdor interface (p.sh. `IAppDbContext`, `IClock`).
- `Infrastructure` thotë *si* bëhet (PostgreSQL, JWT...).
- `Api` i lidh të gjitha bashkë.

**Pse?** Kur logjika s'varet nga databaza, e teston me teste të shpejta dhe mund ta ndërrosh p.sh. ruajtjen e skedarëve nga disku në AWS S3 pa prekur logjikën.

## Si rrjedh një request

```
HTTP GET /api/sla-policies
   │
   ▼
SlaPoliciesController      (Api)            merr request-in, kthen 200 OK
   │
   ▼
SlaPolicyService           (Application)    logjika: lexo dhe rendit
   │
   ▼
IAppDbContext → AppDbContext (Infrastructure) EF Core → SQL → PostgreSQL
```

## Konceptet kryesore

### Dependency Injection (DI)
Klasat nuk krijojnë vetë varësitë me `new`. I kërkojnë në konstruktor dhe .NET ua jep:

```csharp
public class SlaPolicyService(IAppDbContext db) : ISlaPolicyService
```

Regjistrimi bëhet në `DependencyInjection.cs` të secilit projekt:

```csharp
services.AddScoped<ISlaPolicyService, SlaPolicyService>();
```

`AddScoped` = një instancë për çdo request HTTP.

### EF Core dhe migrimet
- **Entiteti** (`SlaPolicy.cs`) = klasë C#.
- **Konfigurimi** (`SlaPolicyConfiguration.cs`) = si ruhet në tabelë (gjatësia, indekse, constraint).
- **Migrimi** = skedar C# i gjeneruar që krijon/ndryshon tabelat.

```powershell
cd backend
dotnet tool restore
dotnet ef migrations add EmriIMigrimit -p src/TeamDesk.Infrastructure -s src/TeamDesk.Api -o Persistence/Migrations
dotnet ef database update -p src/TeamDesk.Infrastructure -s src/TeamDesk.Api
```

Në Development migrimet aplikohen vetë kur niset API-ja.

### `snake_case`
PostgreSQL punon më mirë me emra si `first_response_minutes`. Paketa `EFCore.NamingConventions` i kthen automatikisht emrat e C# (`FirstResponseMinutes`).

### `IClock`
Në vend të `DateTime.UtcNow` përdorim `IClock`. Në teste e kontrollojmë kohën (p.sh. "lëvize 8 ditë përpara") pa pritur.

## Si ta provosh

```powershell
docker compose up -d
cd backend
dotnet run --project src/TeamDesk.Api
```

- Swagger: http://localhost:5080/swagger
- Health: http://localhost:5080/health → `Healthy`

## Pyetje që mund t'i bëjnë në intervistë

1. **Pse 4 projekte e jo një?** Ndarje përgjegjësish, testim më i lehtë, varësi të kontrolluara.
2. **Çka është migrimi?** Historia e ndryshimeve të databazës si kod, e versionuar me git.
3. **`AddScoped` vs `AddSingleton` vs `AddTransient`?** Një për request / një për gjithë aplikacionin / e re çdo herë.
