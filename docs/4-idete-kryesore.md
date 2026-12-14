# Idetë kryesore

Secila pjesë: **çka**, **pse**, dhe **ku** është kodi.

## 1. Login me dy token-a

| Token | Sa zgjat | Ku ruhet |
|---|---|---|
| Access token (JWT) | 15 minuta | Në memorien e browser-it (`lib/api.ts`) |
| Refresh token | 7 ditë | Cookie `httpOnly`, JavaScript s'e lexon dot |

- Me çdo request dërgohet access token-i: `Authorization: Bearer ...`.
- Kur skadon (401), `lib/api.ts` merr një të ri nga `/api/auth/refresh` dhe e provon prapë kërkesën.
- Çdo refresh jep refresh token të ri. Nëse dikush përdor një të vjetër (ndoshta të vjedhur), mbyllen **të gjitha** sesionet e atij përdoruesi.
- Fjalëkalimet ruhen si hash (PBKDF2), refresh token-at si SHA-256, kurrë si tekst.

**Kodi:** `Services/AuthService.cs`, `Services/TokenService.cs`, `Controllers/AuthController.cs`

## 2. Lejet (permissions)

Rolet s'shkruhen nëpër controller-a. Çdo rol ka një listë lejesh në **një vend**:

```csharp
// Common/Permissions.cs
[UserRole.Agent] = [TicketsCreate, TicketsViewTeam, TicketsClaim, CommentsInternal, ...]
```

Controller-i kërkon lejen, jo rolin:

```csharp
[HasPermission(Permissions.TicketsAssign)]
public async Task<IActionResult> Assign(...)
```

Për t'i dhënë agjentit një leje të re ndryshon vetëm një rresht. Frontend-i ka kopjen e listës (`lib/permissions.ts`) vetëm për të fshehur butonat. Siguria e vërtetë është në backend.

## 3. Workflow i tiketës

```
Open ──► InProgress ──► Resolved ──► Closed
  │          │             │
  └──────────┴─► Closed    └─► Open (rihapje)
```

- `Entities/TicketWorkflow.cs`: cilat lëvizje ekzistojnë.
- `TicketPermissions` (te `Services/TicketAccess.cs`): kush i bën. Klienti vetëm mbyll ose rihap një tiketë "Resolved", agjenti vetëm tiketat e veta, manageri të gjitha.
- Për ta mbyllur një tiketë pa e zgjidhur duhet një arsye.

## 4. Kush e sheh një tiketë

`Services/TicketAccess.cs`: klienti sheh vetëm të vetat, agjenti ato të ekipit, manageri dhe admini të gjitha.

Kur dikush hap një tiketë që s'e lejohet ta shohë, merr **404**, jo 403. Kështu as nuk e mëson që ajo tiketë ekziston.

## 5. SLA dhe punët automatike

Çdo prioritet ka afate (`Entities/SlaPolicy.cs`):

| Prioriteti | Përgjigja e parë | Zgjidhja |
|---|---|---|
| Urgent | 1 orë | 8 orë |
| High | 4 orë | 1 ditë |
| Medium | 8 orë | 3 ditë |
| Low | 1 ditë | 7 ditë |

Tri punë (`Services/BackgroundJobs.cs`) nisen vetë bashkë me API-n:

| Job | Sa shpesh | Çka bën |
|---|---|---|
| `SlaMonitorJob` | çdo 1 min | Shënon si "escalated" tiketat e vonuara dhe njofton agjentin dhe managerin |
| `AutoCloseJob` | çdo 1 orë | Mbyll tiketat "Resolved" pas 3 ditësh pa përgjigje |
| `EmailOutboxJob` | çdo 30 sek | Dërgon email-at që presin |

Të tria trashëgojnë `PeriodicJob`, që ka loop-in "prit, puno, kap gabimin, përsërit" në një vend.

## 6. Email-at (outbox)

Email-i **nuk** dërgohet gjatë request-it. Ruhet në tabelën `email_outbox`, dhe `EmailOutboxJob` e dërgon më vonë.

- Request-i mbetet i shpejtë, edhe kur serveri i email-it është i ngadaltë.
- Nëse dërgimi dështon, provohet prapë (deri në 5 herë).

Pa server email-i (`Email:Host` bosh), email-i shkruhet në console. Kështu projekti niset pa asgjë shtesë.

## 7. Dy agjentë njëkohësisht

Nëse dy veta e ndryshojnë të njëjtën tiketë në të njëjtën kohë, i dyti merr **409** në vend që ta fshijë punën e të parit. PostgreSQL ka kolonën e fshehtë `xmin`, që ndryshon në çdo update, dhe EF Core e kontrollon (`Ticket.Version`).

## 8. Gabimet

Service-et hedhin gabime me emra të qartë. Një file i kthen në status HTTP:

| Exception | HTTP |
|---|---|
| `BadRequestException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

Input-i i gabuar (p.sh. titull bosh) kapet nga atributet te `Dtos/` (`[Required]`, `[MaxLength]`) dhe kthen 400 automatikisht.

## 9. Testet

- **Unit** (`TeamDesk.Tests/Unit`): testojnë një service me databazë në memorie. Shumë të shpejta.
- **Integration** (`TeamDesk.Tests/Integration`): nisin krejt API-n me PostgreSQL të vërtetë në Docker (Testcontainers) dhe bëjnë request-e HTTP si browser-i.

```csharp
var customer = await LoginAsAsync("customer@teamdesk.test");
var ticket = await CreateTicketAsync(customer);
var response = await otherCustomer.GetAsync($"/api/tickets/{ticket.Id}");
Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
```
