# Moduli 10: Integration tests dhe CI

> Qëllimi: çdo push kontrollohet automatikisht. Nëse diçka prishet, e sheh në GitHub para se ta bësh merge.

## Dy lloje testesh

| | Unit tests | Integration tests |
|---|---|---|
| Projekti | `TeamDesk.UnitTests` (70 teste) | `TeamDesk.IntegrationTests` (21 teste) |
| Çka testojnë | Një service ose rregull të vetëm | Krejt API-n: HTTP → controller → service → PostgreSQL |
| Databaza | EF InMemory (false, e shpejtë) | PostgreSQL i vërtetë në Docker |
| Shembull | "Open → Resolved nuk lejohet" | "POST /api/tickets si klient kthen 201 dhe numër TD-xxxx" |

Unit tests janë të shpejta, por nuk e kapin p.sh. një migration të gabuar, një `[HasPermission]` të harruar ose një cookie të keq. Për këto janë integration tests.

## Struktura

```
tests/TeamDesk.IntegrationTests/
├── Infrastructure/
│   ├── TeamDeskApiFactory.cs   ← nis API-n + PostgreSQL në Docker
│   └── ApiTestBase.cs          ← LoginAsAsync, CreateTicketAsync, ReadAsync
├── Auth/AuthTests.cs           ← login, 401, register, refresh rotation
├── Tickets/TicketFlowTests.cs  ← jeta e plotë e një tikete
├── Tickets/TicketAccessTests.cs← kush sheh çka (404, 403, upload)
└── Admin/AdminTests.cs         ← permissions në endpoint-e reale
```

## Si funksionon TeamDeskApiFactory

```csharp
public class TeamDeskApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Jobs:Enabled", "false");               // pa background jobs
        builder.UseSetting("RateLimiting:AuthPermitLimit", "1000"); // testet bëjnë shumë login
    }
}
```

1. **WebApplicationFactory** e nis API-n në memorie (pa port, pa `dotnet run`). `CreateClient()` jep një `HttpClient` që flet direkt me të.
2. **Testcontainers** e nis një container PostgreSQL para testeve dhe e fshin pas tyre. Çdo herë databazë e re dhe e pastër.
3. `InitializeAsync()` bën migrations dhe seed, si në development, kështu kemi përdoruesit demo.

`public partial class Program;` në fund të `Program.cs` duhet që testet ta gjejnë klasën `Program`.

### Një container për të gjitha testet

```csharp
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<TeamDeskApiFactory>;
```

Të gjitha klasat me `[Collection("api")]` e ndajnë të njëjtin factory. Container-i niset **një herë** (~3 sekonda), jo për çdo test.

Meqë testet e ndajnë databazën, secili test krijon tiketat e veta dhe nuk varet nga rendi.

## Shembull: një test i plotë

```csharp
[Fact]
public async Task Customer_cannot_see_another_customers_ticket()
{
    var owner = await LoginAsAsync("customer@teamdesk.test");
    var stranger = await LoginAsAsync("customer2@teamdesk.test");
    var ticket = await CreateTicketAsync(owner);

    var response = await stranger.GetAsync($"/api/tickets/{ticket.Id}");

    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
}
```

Struktura **Arrange → Act → Assert**: përgatit, bëj një veprim, kontrollo rezultatin.

## Testi i refresh token-it

Ky test kontrollon "reuse detection": nëse dikush përdor një refresh token të vjetër (ndoshta të vjedhur), API i mbyll të gjitha sesionet.

```csharp
var refresh = await SendRefreshAsync(client, firstCookie);   // 200, cookie i ri
await SendRefreshAsync(client, firstCookie);                 // 401: i vjetër!
await SendRefreshAsync(client, secondCookie);                // 401: edhe i riu u revokua
```

## Gabim që e gjetën testet

Testi i parë dështoi: tiketa s'kishte ekip. Arsyeja: testi përdorte `categoryId = 1`, por id-të varen nga rendi i insert-it, dhe 1 ishte "Other" (pa ekip). Tani testet e gjejnë kategorinë me emër. Mësimi: **mos u mbështet te id-të e seed data-s**.

## CI me GitHub Actions

`.github/workflows/ci.yml` ka dy job-e që punojnë paralelisht:

| Job | Hapat |
|---|---|
| Backend | `dotnet restore` → `build` → `test` (unit + integration) |
| Frontend | `npm ci` → `npm run lint` → `npm run build` |

Runner-at e GitHub kanë Docker, kështu Testcontainers funksionon edhe atje pa asnjë konfigurim.

Pas push-it, te tab-i **Actions** sheh ✅ ose ❌. Te Pull Request, GitHub tregon rezultatin para butonit Merge.

## Si t'i nisësh

```bash
cd backend
dotnet test                                   # të gjitha (duhet Docker i ndezur)
dotnet test tests/TeamDesk.UnitTests          # vetëm unit, pa Docker
```

## Pyetje intervistë

1. **Pse PostgreSQL i vërtetë e jo InMemory në integration tests?** InMemory s'ka sequence, `xmin`, constraint-e unike apo SQL të vërtetë. Gabime si "duplicate key" shfaqen vetëm në databazën reale.
2. **Pse 404 e jo 403 kur klienti hap tiketën e tjetrit?** Me 403 do i tregonim që tiketa ekziston. 404 nuk zbulon asgjë.
3. **Si i mban testet të pavarura kur ndajnë databazën?** Secili test krijon të dhënat e veta (tiketa të reja, emra me `Guid`) dhe kontrollon vetëm ato.
