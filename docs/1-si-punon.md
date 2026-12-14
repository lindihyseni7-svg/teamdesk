# Si punon TeamDesk (5 minuta)

## Çka bën

Një sistem për support. Klienti raporton një problem (**tiketë**), stafi e zgjidh.

| Roli | Çka bën |
|---|---|
| **Customer** | Hap tiketa, shkruan, mbyll ose rihap tiketën kur zgjidhet |
| **Agent** | Merr tiketa nga ekipi i vet, përgjigjet, shkruan shënime të brendshme, i zgjidh |
| **Manager** | Cakton tiketa, ndryshon prioritetin, sheh dashboard-in e ekipit |
| **Admin** | Menaxhon përdoruesit, ekipet, kategoritë dhe afatet (SLA) |

## Tri pjesët

```
Browser ──► Frontend (Next.js, localhost:3000) ──► Backend (ASP.NET Core) ──► PostgreSQL
```

- Browser-i flet **vetëm** me `localhost:3000`. Çdo `/api/...` frontend-i ia dërgon backend-it.
- Backend-i ka logjikën dhe sigurinë. Frontend-i vetëm shfaq.
- PostgreSQL ruan të dhënat.

## Udhëzimi brenda aplikacionit

Kush s'e njeh TeamDesk e mëson brenda aplikacionit:

- **Login:** një fjali se çka është TeamDesk dhe çka bën secili rol demo.
- **Dashboard:** kartela "What you can do in TeamDesk", me 4 hapa dhe linqe sipas rolit.
- **Çdo faqe:** një kuti blu që shpjegon faqen për rolin tënd. "Hide tips" i fsheh kudo (ruhet në browser).
- **Help** (në sidebar): rolet, jeta e tiketës, prioritetet dhe afatet, fjalët kryesore.

Të gjitha tekstet janë në një file, `frontend/src/lib/guide.ts`. Kur ndryshon një tekst atje, ndryshon kudo.

## Folderat e backend-it

```
backend/
├── TeamDesk.Api/
│   ├── Program.cs     ← fillimi: këtu regjistrohet gjithçka
│   ├── Controllers/   ← URL-të (GET /api/tickets ...). Të shkurtër: thërrasin një service.
│   ├── Services/      ← logjika (TicketService, CommentService ...)
│   ├── Entities/      ← tabelat si klasa C# (Ticket, User, Comment ...)
│   ├── Dtos/          ← çka vjen dhe çka kthehet në JSON
│   ├── Data/          ← AppDbContext, migrations, demo data
│   ├── Security/      ← lejet, JWT, password hashing
│   ├── Jobs/          ← punë që ndodhin vetë çdo X minuta
│   └── Common/        ← gabimet, settings, gjëra të vogla të përbashkëta
└── TeamDesk.Tests/
    ├── Unit/          ← teste të shpejta për services
    └── Integration/   ← teste të krejt API-së me PostgreSQL të vërtetë
```

## Folderat e frontend-it

```
frontend/src/
├── app/            ← faqet. Folderi = URL (app/(app)/tickets/page.tsx → /tickets)
├── components/     ← pjesët e faqeve: ui/, layout/, tickets/, dashboard/
└── lib/            ← api.ts (thirrjet), auth.tsx (kush je), types.ts, useApi.ts
```

## Si kalon një request: "Agjenti e merr tiketën"

1. Butoni **Claim ticket** te `components/tickets/TicketActions.tsx` thërret `api.post("/tickets/{id}/claim")`.
2. `lib/api.ts` shton token-in: `Authorization: Bearer ...`.
3. Next.js e dërgon te backend-i.
4. ASP.NET kontrollon token-in dhe lejen `[HasPermission(Permissions.TicketsClaim)]`.
5. `TicketsController.Claim` thërret `TicketService.ClaimAsync`.
6. Service-i kontrollon rregullat (tiketa s'ka agjent, je në ekipin e saj), e ruan me `db.SaveChangesAsync()`, shkruan historinë dhe njoftimin.
7. Kthehet JSON-i i tiketës. Frontend-i e shfaq.

Nëse një rregull thyhet, service-i hedh p.sh. `ConflictException`. `Common/GlobalExceptionHandler.cs` e kthen në përgjigje `409` me mesazh të qartë.

## Vetëm dy interfejsa

Projekti s'ka shtresa të panevojshme: controller → service → `AppDbContext`. Interfejsa ka vetëm dy, `IClock` dhe `ICurrentUser`, sepse testet duhet të ndryshojnë kohën dhe përdoruesin.
