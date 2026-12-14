# Moduli 4: Tiketat, workflow dhe activity log

> Qëllimi: pjesa kryesore e produktit. Klienti hap tiketë, agjenti e merr dhe e zgjidh, e çdo hap ruhet në histori.

## Skedarët

```
Domain/
  Entities/Ticket.cs         ← tiketa + metodat ChangeStatus, ApplySla, IsOverdue
  Entities/ActivityLog.cs    ← një rresht historie
  Enums/TicketStatus.cs, ActivityAction.cs
  Rules/TicketWorkflow.cs    ← CILAT kalime statusi ekzistojnë
  Exceptions/DomainException.cs

Application/
  Tickets/
    TicketDtos.cs            ← TicketListItemDto (lista), TicketDetailsDto (faqja), request-at
    TicketValidators.cs
    TicketAccess.cs          ← CILAT tiketa i sheh secili rol
    TicketPermissions.cs     ← KUSH mund ta bëjë një kalim statusi
    TicketService.cs         ← logjika (krijim, editim, status, prioritet, claim, assign)
  Activity/
    ActivityService.cs       ← shkruan dhe lexon historinë

Api/Controllers/TicketsController.cs, ActivityController.cs
```

## Workflow

```
Open ──► InProgress ──► Resolved ──► Closed
 ▲                          │
 └───────── reopen ─────────┘

Open / InProgress ──► Closed   (vetëm manager, me arsye: duplikat, spam)
```

Tre pyetje, tre vende:

| Pyetja | Ku përgjigjet |
|---|---|
| A ekziston ky kalim? | `TicketWorkflow` (Domain) |
| Kush mund ta bëjë? | `TicketPermissions` (Application) |
| Çka ndodh kur bëhet? | `Ticket.ChangeStatus` vendos `ResolvedAt`, `ClosedAt`... |

```csharp
TicketWorkflow.EnsureCanMove(Status, newStatus);   // hedh DomainException → 409
```

### Kush çka bën

| Roli | Lejohet |
|---|---|
| Customer | Vetëm Resolved → Closed (konfirmon) ose Resolved → Open (rihap) |
| Agent | Vetëm në tiketat e caktuara te ai; s'mund të mbyllë tiketë të pazgjidhur |
| Manager / Admin | Çdo kalim që lejon workflow-i |

## Kush çka sheh (`TicketAccess`)

```csharp
UserRole.Customer => tickets.Where(t => t.CustomerId == viewer.Id),
UserRole.Agent    => tickets.Where(t => t.AssigneeId == viewer.Id || t.TeamId == viewer.TeamId),
_                 => tickets   // Manager, Admin
```

Ky filtër përdoret në **çdo** lexim: listë, detaje, komente, attachments. Një vend, një rregull.

**Pse 404 e jo 403 për tiketën e dikujt tjetër?** Me 403 sulmuesi mëson që tiketa ekziston.

## Si krijohet një tiketë

1. Validimi (titull, përshkrim, kategori).
2. Customer → tiketa është e tij. Stafi → duhet të zgjedhë klientin.
3. Ekipi merret nga kategoria (`DefaultTeamId`), kështu tiketa del te queue i duhur.
4. Afatet SLA llogariten nga prioriteti (`ticket.ApplySla(policy)`).
5. Shtohet rreshti i historisë `Created`.
6. **Një** `SaveChangesAsync` ruan tiketën dhe historinë bashkë (transaksion).

## Numri `TD-1000`

```csharp
modelBuilder.HasSequence<int>("ticket_numbers").StartsAt(1000);
builder.Property(t => t.Number).HasDefaultValueSql("nextval('ticket_numbers')");
```

Një *sequence* e PostgreSQL jep numra unikë edhe kur dy tiketa krijohen në të njëjtën milisekondë. Me `MAX(number) + 1` mund të dilnin dy tiketa me numër të njëjtë.

## Optimistic concurrency

Dy agjentë hapin të njëjtën tiketë. I pari e ndryshon prioritetin, i dyti statusin.

```csharp
builder.Property(t => t.Version).IsRowVersion();   // kolona xmin e PostgreSQL
```

EF shton `WHERE xmin = <vlera që lexova>` në `UPDATE`. Nëse dikush e ndryshoi ndërkohë, s'përditësohet asnjë rresht → `DbUpdateConcurrencyException` → `409` "Reload and try again". Askush s'e mbishkruan pa e ditur punën e tjetrit.

## Activity log

```csharp
activity.Log(ticket, ActivityAction.StatusChanged, "Open", "InProgress");
await db.SaveChangesAsync();
```

`Log` vetëm e shton në `DbContext`. Ruhet me të njëjtin `SaveChanges` si ndryshimi. Nëse ruajtja dështon, s'mbetet histori e rreme.

## Filtrat e listës

`GET /api/tickets?status=Open&priority=High&unassigned=true&overdue=true&search=login&sort=Priority&page=1`

Çdo filtër shtohet vetëm nëse është dërguar:

```csharp
if (query.Status is not null) tickets = tickets.Where(t => t.Status == query.Status);
```

EF i bashkon në një SQL të vetme. Asgjë s'lexohet para `ToPagedResultAsync`.

## Si ta provosh në Swagger

1. Login si `customer@teamdesk.test` → `POST /api/tickets`
2. Login si `agent@teamdesk.test` → `GET /api/tickets?unassigned=true` → `POST /api/tickets/{id}/claim`
3. `PATCH /api/tickets/{id}/status` `{ "status": "InProgress" }`, pastaj `Resolved`
4. Login si klient → `PATCH .../status` `{ "status": "Closed" }`
5. Si agjent: `GET /api/tickets/{id}/activity`

## Pyetje intervistë

1. **Ku e vendose logjikën e workflow-t dhe pse?** Në Domain, pa varësi, e testueshme me unit test të thjeshtë.
2. **Si e shmang që dy agjentë ta mbishkruajnë njëri-tjetrin?** Optimistic concurrency me `xmin`.
3. **Pse priority si tekst në DB, por renditje me `switch`?** Lexueshmëri në DB; renditja e tekstit do ishte alfabetike.
