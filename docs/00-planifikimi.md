# TeamDesk: Faza 1, Planifikimi dhe Arkitektura

> Platformë për menaxhimin e tiketave të suportit. Klientët raportojnë probleme, agjentët i zgjidhin, menaxherët monitorojnë ekipin, adminët menaxhojnë sistemin.
>
> Stack: ASP.NET Core Web API + EF Core, PostgreSQL, Next.js + TypeScript + Tailwind, xUnit, Docker, GitHub Actions, Swagger.

Ky dokument përmban: (1) kërkesat, (2) ER diagramin, (3) listën e API endpoints, (4) strukturën e projektit, (5) rendin e ndërtimit. Te secila pjesë ka një kuti **Pse?** që shpjegon vendimin kryesor.

---

## 0. Scope: çka hyn dhe çka jo

Qëllimi: projekt studentor **funksional dhe i pastër** që duket si produkt real, jo projekt pa fund.

| Hyn në MVP | Lihet për më vonë (opsionale) |
|---|---|
| Një kompani (single-tenant) me disa ekipe | Multi-tenant (shumë kompani në një instancë) |
| Auth me JWT + refresh token, 4 role | Login me Google/Microsoft |
| Tiketa, workflow, caktim, komente, attachments | Krijimi i tiketave nga email-i hyrës |
| Njoftime in-app + email | Njoftime real-time me SignalR |
| SLA me afate sipas prioritetit + eskalim | SLA vetëm në orët e punës, pauzë e SLA-së |
| Dashboard me statistika | Raporte të eksportueshme (CSV/PDF) |
| Activity log | Knowledge base / artikuj ndihme |

> **Pse single-tenant?** Multi-tenancy shton `TenantId` në çdo tabelë dhe filtra globalë në çdo query. Është temë e mirë për më vonë, por në fillim ta dyfishon kompleksitetin pa të mësuar gjë thelbësore të re.

---

## 1. Kërkesat

### 1.1 Rolet

| Roli | Kush është | Çka bën kryesisht |
|---|---|---|
| **Customer** | Klienti i kompanisë | Krijon tiketa, i përcjell, komenton, mbyll ose rihap |
| **Agent** | Punonjës i suportit | Merr tiketa, i zgjidh, shkruan shënime të brendshme |
| **Manager** | Udhëheqës i një ekipi | Cakton tiketa, sheh performancën, merr eskalimet |
| **Admin** | Administrator i sistemit | Menaxhon përdoruesit, ekipet, kategoritë, SLA-në |

Një përdorues ka **një rol**. Admini mund ta ndryshojë.

### 1.2 Kërkesat funksionale sipas modulit

**Auth (FR-A)**
- FR-A1: Customer mund të regjistrohet vetë me email dhe fjalëkalim.
- FR-A2: Stafi (Agent, Manager, Admin) krijohet vetëm nga Admini.
- FR-A3: Login kthen access token (15 min) dhe refresh token (7 ditë, në cookie httpOnly).
- FR-A4: Logout e anulon refresh token-in.
- FR-A5: Përdoruesi sheh dhe ndryshon profilin dhe fjalëkalimin e vet.
- FR-A6: Përdoruesi i çaktivizuar nuk mund të hyjë (nuk fshihet, ruhet historia).

**Tiketa (FR-T)**
- FR-T1: Customer krijon tiketë me titull, përshkrim, kategori, prioritet të sugjeruar dhe attachments.
- FR-T2: Çdo tiketë merr numër të lexueshëm, p.sh. `TD-1042`.
- FR-T3: Customer sheh vetëm tiketat e veta. Agenti sheh tiketat e ekipit të vet. Manager dhe Admin shohin të gjitha.
- FR-T4: Lista ka filtra (status, prioritet, kategori, agjent, "të vonuara"), kërkim në titull dhe paginim.
- FR-T5: Agenti dhe Manageri mund ta ndryshojnë prioritetin dhe kategorinë.

**Caktimi (FR-C)**
- FR-C1: Kategoria ka ekip të paracaktuar, kështu tiketa e re shkon automatikisht te ai ekip.
- FR-C2: Agenti mund ta marrë vetë një tiketë të pacaktuar të ekipit të vet ("claim").
- FR-C3: Manageri dhe Admini mund ta caktojnë ose rikaktojnë tiketën te çdo agjent.
- FR-C4: Agjenti i caktuar njoftohet.

**Workflow (FR-W)**

```mermaid
stateDiagram-v2
    [*] --> Open
    Open --> InProgress: Agenti fillon punën
    InProgress --> Resolved: Agenti e zgjidh
    Resolved --> Closed: Customer konfirmon / sistemi pas 3 ditësh
    Resolved --> Open: Customer e rihap
    Open --> Closed: Manager/Admin (duplikat, spam) me arsye
    InProgress --> Closed: Manager/Admin me arsye
    Closed --> [*]
```

- FR-W1: Vetëm kalimet në diagram lejohen. Çdo kalim tjetër kthen `409 Conflict`.
- FR-W2: Kalimi në `InProgress` kërkon që tiketa të ketë agjent.
- FR-W3: Tiketa `Resolved` mbyllet automatikisht pas 3 ditësh nëse klienti s'reagon.
- FR-W4: `Closed` është final. Për problem të ri, krijohet tiketë e re.

**Komentet (FR-K)**
- FR-K1: Customer dhe stafi komentojnë në tiketë.
- FR-K2: Stafi mund të shkruajë **shënim të brendshëm** që klienti nuk e sheh.
- FR-K3: Komenti i parë publik i stafit regjistron "first response" për SLA.
- FR-K4: Autori mund ta editojë komentin brenda 15 minutave.

**Attachments (FR-F)**
- FR-F1: Ngarkim në tiketë ose koment: jpg, png, pdf, txt, zip; maksimum 5 MB për skedar.
- FR-F2: Shkarkimi lejohet vetëm për ata që e shohin tiketën.

**Njoftimet (FR-N)**
- FR-N1: Njoftim in-app kur: tiketa caktohet, ndryshon statusi, vjen koment i ri, tiketa eskalohet.
- FR-N2: Email për ngjarjet e rëndësishme (caktim, zgjidhje, eskalim).
- FR-N3: Numri i njoftimeve të palexuara shfaqet në header; "shëno të gjitha si të lexuara".

**SLA dhe eskalimi (FR-S)**
- FR-S1: Çdo prioritet ka afat për përgjigjen e parë dhe për zgjidhjen (konfigurohet nga Admini).

  | Prioriteti | Përgjigja e parë | Zgjidhja |
  |---|---|---|
  | Urgent | 1 orë | 8 orë |
  | High | 4 orë | 24 orë |
  | Medium | 8 orë | 3 ditë |
  | Low | 24 orë | 7 ditë |

- FR-S2: Kur krijohet tiketa (ose ndryshon prioriteti), llogariten `FirstResponseDueAt` dhe `ResolutionDueAt`.
- FR-S3: Një background job kontrollon çdo minutë. Tiketa që e kalon afatin shënohet `IsEscalated`, njoftohen agjenti dhe manageri i ekipit, dhe dërgohet email.
- FR-S4: Në UI shfaqet koha e mbetur (p.sh. "2h 15m" ose "Vonuar 40m").

**Dashboard (FR-D)**
- FR-D1: Customer: tiketat e veta sipas statusit.
- FR-D2: Agent: tiketat e mia të hapura, të vonuarat, të zgjidhurat këtë javë.
- FR-D3: Manager/Admin: tiketa sipas statusit dhe prioritetit, tiketa në ditë, koha mesatare e përgjigjes dhe e zgjidhjes, % e SLA-së së respektuar, performanca për agjent. Filtër 7/30/90 ditë.

**Activity log (FR-L)**
- FR-L1: Çdo veprim mbi tiketë ruhet: krijim, ndryshim statusi/prioriteti, caktim, koment, attachment, eskalim.
- FR-L2: Ruhet kush e bëri (ose "System" për job-et), vlera e vjetër dhe e re, koha.
- FR-L3: Stafi e sheh historinë e tiketës. Admini sheh log-un global me filtra.

**Administrimi (FR-M)**
- FR-M1: Admini menaxhon përdoruesit (krijim, rol, aktivizim/çaktivizim), ekipet, kategoritë dhe SLA-në.
- FR-M2: Manageri shton ose heq agjentë nga ekipi i vet.

### 1.3 Kërkesat jo-funksionale

| Fusha | Kërkesa |
|---|---|
| **Siguria** | Fjalëkalime të hash-uara (ASP.NET Core Identity). JWT me jetëgjatësi të shkurtër. Rate limit në login (5 tentime/min për IP). CORS vetëm për frontend-in. Validim i tipit dhe madhësisë së skedarëve. Kontroll i autorizimit në çdo endpoint. |
| **Validimi dhe gabimet** | Çdo input validohet (FluentValidation). Gabimet kthehen në format standard `ProblemDetails` (RFC 9457) me kode të sakta: 400, 401, 403, 404, 409. |
| **Performanca** | Paginim në çdo listë (default 20, max 100). Indekse në `Status`, `AssigneeId`, `CustomerId`, `TeamId`, `CreatedAt`, `ResolutionDueAt`. Projeksion në DTO (pa ngarkuar entitete të plota për lista). |
| **Konkurrenca** | Dy agjentë që editojnë të njëjtën tiketë: i dyti merr `409` në vend që ta mbishkruajë (optimistic concurrency me `xmin` të PostgreSQL). |
| **Besueshmëria** | Email-et nuk dërgohen brenda request-it. Ruhen në tabelë (outbox) dhe i dërgon një job me retry. Nëse SMTP bie, aplikacioni vazhdon. |
| **Koha** | Gjithçka ruhet në UTC. Frontend-i e shfaq në zonën e përdoruesit. |
| **Testimi** | Unit tests për rregullat (workflow, SLA, leje). Integration tests për API me PostgreSQL real në Docker (Testcontainers). |
| **Dokumentimi** | Swagger me buton "Authorize" për JWT. README si prezantim. |
| **Deploy** | `docker compose up` ngre gjithçka lokalisht. GitHub Actions ekzekuton build dhe teste në çdo PR. |
| **UI** | Responsive, gjuha anglisht (për rekrutues ndërkombëtarë), bazat e accessibility (label, kontrast, tastierë). |
| **Demo** | Seed me 4 llogari demo (një për rol) dhe tiketa realiste. |

---

## 2. ER Diagrami

```mermaid
erDiagram
    USER ||--o{ TICKET : "krijon (Customer)"
    USER |o--o{ TICKET : "caktohet (Agent)"
    TEAM ||--o{ USER : "ka anëtarë"
    USER |o--o| TEAM : "menaxhon"
    TEAM ||--o{ TICKET : "merr"
    CATEGORY ||--o{ TICKET : "klasifikon"
    TEAM |o--o{ CATEGORY : "ekip default"
    TICKET ||--o{ COMMENT : "ka"
    USER ||--o{ COMMENT : "shkruan"
    TICKET ||--o{ ATTACHMENT : "ka"
    COMMENT |o--o{ ATTACHMENT : "mund të ketë"
    USER ||--o{ NOTIFICATION : "merr"
    TICKET |o--o{ NOTIFICATION : "lidhet me"
    TICKET |o--o{ ACTIVITY_LOG : "ka histori"
    USER |o--o{ ACTIVITY_LOG : "kryen"
    USER ||--o{ REFRESH_TOKEN : "ka"

    USER {
        guid Id PK
        string Email UK
        string PasswordHash
        string FullName
        string Role "Customer|Agent|Manager|Admin"
        guid TeamId FK "null për Customer/Admin"
        bool IsActive
        datetime CreatedAt
    }
    REFRESH_TOKEN {
        guid Id PK
        guid UserId FK
        string TokenHash
        datetime ExpiresAt
        datetime RevokedAt "null = aktiv"
    }
    TEAM {
        int Id PK
        string Name UK
        string Description
        guid ManagerId FK
    }
    CATEGORY {
        int Id PK
        string Name UK
        int DefaultTeamId FK
        bool IsActive
    }
    SLA_POLICY {
        int Id PK
        string Priority UK "Low|Medium|High|Urgent"
        int FirstResponseMinutes
        int ResolutionMinutes
    }
    TICKET {
        guid Id PK
        int Number UK "TD-1042"
        string Title
        string Description
        string Status "Open|InProgress|Resolved|Closed"
        string Priority
        int CategoryId FK
        guid CustomerId FK
        guid AssigneeId FK "nullable"
        int TeamId FK
        datetime CreatedAt
        datetime UpdatedAt
        datetime FirstRespondedAt
        datetime ResolvedAt
        datetime ClosedAt
        string CloseReason
        datetime FirstResponseDueAt
        datetime ResolutionDueAt
        bool IsEscalated
        datetime EscalatedAt
        uint xmin "concurrency token"
    }
    COMMENT {
        guid Id PK
        guid TicketId FK
        guid AuthorId FK
        string Body
        bool IsInternal
        datetime CreatedAt
        datetime EditedAt
    }
    ATTACHMENT {
        guid Id PK
        guid TicketId FK
        guid CommentId FK "nullable"
        guid UploadedById FK
        string FileName "emri origjinal"
        string StoragePath "emri në disk"
        string ContentType
        long SizeBytes
        datetime CreatedAt
    }
    NOTIFICATION {
        guid Id PK
        guid UserId FK
        string Type "Assigned|StatusChanged|NewComment|Escalated"
        string Message
        guid TicketId FK
        bool IsRead
        datetime CreatedAt
    }
    ACTIVITY_LOG {
        long Id PK
        guid TicketId FK "nullable"
        guid ActorId FK "null = System"
        string Action "StatusChanged, Assigned..."
        string OldValue
        string NewValue
        datetime CreatedAt
    }
    EMAIL_OUTBOX {
        guid Id PK
        string ToEmail
        string Subject
        string Body
        string Status "Pending|Sent|Failed"
        int Attempts
        datetime CreatedAt
        datetime SentAt
    }
```

### Pse? Vendimet kryesore në databazë

1. **Rol si fushë te `User`, jo tabelë `Roles` + `Permissions`.** Rolet janë 4 dhe fikse. Lejet (permissions) definohen në kod (shih seksionin 3.1). Kështu mësoni dallimin rol/leje pa tabela që askush s'i ndryshon. Nëse më vonë duhen role dinamike, shtohen tabelat.
2. **`Guid` për entitetet që dalin në URL, `int` për lookup-e.** ID-të e tiketave dhe përdoruesve nuk duhen të jenë të parashikueshme (`/tickets/5` → `/tickets/6`). Për `Team` dhe `Category` `int` mjafton. Numri i lexueshëm `TD-1042` është fushë e veçantë për njerëzit.
3. **Afatet SLA ruhen në tiketë** (`FirstResponseDueAt`, `ResolutionDueAt`). Job-i bën një query të thjeshtë `WHERE ResolutionDueAt < now AND NOT IsEscalated`, dhe ndryshimi i SLA-së nga Admini nuk i ndryshon afatet e tiketave ekzistuese (sjellje e saktë biznesi).
4. **`TeamId` në tiketë, jo vetëm te agjenti.** Tiketa e pacaktuar duhet të dijë në cilin queue është.
5. **`ActivityLog` me `OldValue`/`NewValue` si tekst.** E thjeshtë për t'u shfaqur si timeline ("Status: Open → In Progress"). `ActorId = null` do të thotë veprim i sistemit (SLA job, auto-close).
6. **Soft delete për përdoruesit (`IsActive`).** Nëse fshihet përdoruesi, humbin komentet dhe historia. Kjo nuk lejohet në sisteme reale.
7. **`EMAIL_OUTBOX`.** Request-i shkruan email-in në tabelë (në të njëjtin transaksion me ndryshimin), job-i e dërgon. Ky është "outbox pattern" dhe është temë e mirë për intervistë.
8. **Skedarët në disk, metadata në DB.** DB nuk është vend për binare. Pas interface-it `IFileStorage`, më vonë mund të kaloni në AWS S3 pa ndryshuar logjikën.

---

## 3. REST API Endpoints

Konventat: prefiksi `/api`, JSON, gabimet si `ProblemDetails`, listat kthejnë `{ items, page, pageSize, totalCount }`.

Legjenda: **C** = Customer, **Ag** = Agent, **M** = Manager, **Ad** = Admin, **Pub** = publik, **Të gjithë** = çdo përdorues i loguar.

### 3.1 Si funksionojnë lejet

Dy nivele kontrolli:

1. **Policy (në controller):** "A ka ky rol të drejtë për këtë veprim?" P.sh. `[Authorize(Policy = Permissions.TicketsAssign)]`. Lejet janë konstante në kod dhe hartëzohen me rolet:

   ```
   tickets.create        → C, Ag
   tickets.view.all      → M, Ad
   tickets.assign        → M, Ad
   tickets.claim         → Ag
   comments.internal     → Ag, M, Ad
   users.manage          → Ad
   dashboard.overview    → M, Ad
   ...
   ```

2. **Kontrolli i resursit (në service):** "A ka të drejtë mbi **këtë** tiketë?" P.sh. Customer mund të komentojë, por vetëm në tiketën e vet. Kjo kontrollohet në `TicketService` dhe kthen `404` (jo `403`) që të mos zbulohet ekzistenca e tiketave të të tjerëve.

> **Pse permissions dhe jo vetëm `[Authorize(Roles = "Admin,Manager")]`?** Me role të shkruara nëpër controllers, nëse ndryshon kush mund të caktojë tiketa, duhet të kërkosh në 10 vende. Me permissions ndryshon një rresht në hartë. Kjo është ajo që kompanitë presin të shohin.

### 3.2 Auth

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| POST | `/api/auth/register` | Regjistrim (gjithmonë si Customer) | Pub |
| POST | `/api/auth/login` | Kthen access token, vendos refresh cookie | Pub (rate limit) |
| POST | `/api/auth/refresh` | Token i ri nga refresh cookie | Pub (cookie) |
| POST | `/api/auth/logout` | Anulon refresh token-in | Të gjithë |
| GET | `/api/auth/me` | Profili + roli + lejet | Të gjithë |
| PUT | `/api/auth/me` | Ndryshon emrin | Të gjithë |
| PUT | `/api/auth/me/password` | Ndryshon fjalëkalimin | Të gjithë |

### 3.3 Users

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/users?role=&teamId=&search=&page=` | Lista e përdoruesve | M (lexim), Ad |
| GET | `/api/users/{id}` | Detajet | M, Ad |
| POST | `/api/users` | Krijon staf (Agent/Manager/Admin) | Ad |
| PUT | `/api/users/{id}` | Ndryshon emrin, ekipin | Ad |
| PATCH | `/api/users/{id}/role` | Ndryshon rolin | Ad |
| PATCH | `/api/users/{id}/status` | Aktivizon/çaktivizon | Ad |

### 3.4 Teams, Categories, SLA

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/teams` | Lista e ekipeve me anëtarë | Ag, M, Ad |
| POST | `/api/teams` | Krijon ekip | Ad |
| PUT | `/api/teams/{id}` | Ndryshon ekipin dhe managerin | Ad |
| DELETE | `/api/teams/{id}` | Fshin ekip pa tiketa aktive | Ad |
| POST | `/api/teams/{id}/members` | Shton agjent | M (ekipi i vet), Ad |
| DELETE | `/api/teams/{id}/members/{userId}` | Heq agjent | M (ekipi i vet), Ad |
| GET | `/api/categories` | Kategoritë aktive | Të gjithë |
| POST | `/api/categories` | Krijon kategori | Ad |
| PUT | `/api/categories/{id}` | Ndryshon / çaktivizon | Ad |
| GET | `/api/sla-policies` | Afatet sipas prioritetit | Ag, M, Ad |
| PUT | `/api/sla-policies/{priority}` | Ndryshon afatet | Ad |

### 3.5 Tickets

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/tickets?status=&priority=&categoryId=&assigneeId=&overdue=&search=&sort=&page=` | Lista me filtra | C (të vetat), Ag (ekipi), M, Ad |
| GET | `/api/tickets/{id}` | Detajet + SLA | C (e vetja), Ag (ekipi), M, Ad |
| POST | `/api/tickets` | Krijon tiketë | C, Ag (në emër të klientit) |
| PUT | `/api/tickets/{id}` | Ndryshon titullin/përshkrimin | C (e vetja, vetëm kur është Open) |
| PATCH | `/api/tickets/{id}/status` | Kalim në workflow `{ status, reason? }` | Sipas diagramit FR-W |
| PATCH | `/api/tickets/{id}/priority` | Ndryshon prioritetin (rillogarit SLA) | Ag, M, Ad |
| PATCH | `/api/tickets/{id}/category` | Ndryshon kategorinë | Ag, M, Ad |
| POST | `/api/tickets/{id}/claim` | Agenti e merr vetë | Ag |
| POST | `/api/tickets/{id}/assign` | Cakton `{ assigneeId }` | M, Ad |
| POST | `/api/tickets/{id}/reopen` | Rihap tiketën Resolved | C (e vetja) |
| GET | `/api/tickets/{id}/activity` | Historia e tiketës | Ag, M, Ad |

> **Pse `PATCH /status` dhe jo `PUT` me gjithë tiketën?** Ndryshimi i statusit ka rregulla, leje dhe efekte anësore (log, njoftim, SLA). Një endpoint i veçantë e bën rregullën të qartë dhe të testueshme. `PUT` i përgjithshëm do të lejonte klientin të dërgonte `"status": "Closed"` bashkë me titullin.

### 3.6 Comments

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/tickets/{id}/comments` | Komentet (Customer s'i sheh të brendshmet) | Kush e sheh tiketën |
| POST | `/api/tickets/{id}/comments` | `{ body, isInternal }` | Kush e sheh tiketën; `isInternal` vetëm stafi |
| PUT | `/api/comments/{id}` | Edit brenda 15 min | Autori |
| DELETE | `/api/comments/{id}` | Fshirje | Autori (15 min), Ad |

### 3.7 Attachments

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| POST | `/api/tickets/{id}/attachments` | Upload (multipart, `commentId?` opsional) | Kush e sheh tiketën (jo Closed) |
| GET | `/api/attachments/{id}` | Shkarkim | Kush e sheh tiketën |
| DELETE | `/api/attachments/{id}` | Fshirje | Ngarkuesi, Ad |

### 3.8 Notifications

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/notifications?unreadOnly=&page=` | Njoftimet e mia | Të gjithë |
| GET | `/api/notifications/unread-count` | Numri për badge | Të gjithë |
| PATCH | `/api/notifications/{id}/read` | Shëno si të lexuar | Pronari |
| PATCH | `/api/notifications/read-all` | Të gjitha të lexuara | Të gjithë |

> **Pse polling (çdo 30 s) dhe jo SignalR?** Polling i `unread-count` është një query e lehtë dhe funksionon kudo. SignalR është përmirësim i mirë për fazë të mëvonshme, kur pjesa bazë punon.

### 3.9 Dashboard dhe Activity

| Metoda | Endpoint | Përshkrimi | Leja |
|---|---|---|---|
| GET | `/api/dashboard/me` | Statistikat personale (sipas rolit) | Të gjithë |
| GET | `/api/dashboard/overview?days=7\|30\|90` | Status, prioritet, tiketa/ditë, kohë mesatare, % SLA | M, Ad |
| GET | `/api/dashboard/agents?days=` | Performanca për agjent | M, Ad |
| GET | `/api/activity?actorId=&ticketId=&from=&to=&page=` | Log-u global | Ad |
| GET | `/health` | Health check (Docker, deploy) | Pub |

**Gjithsej: ~50 endpoints**, mjaft për të treguar API të organizuar, jo aq sa të mos përfundojë.

### 3.10 Background jobs (pa endpoint)

| Job | Sa shpesh | Çka bën |
|---|---|---|
| `SlaMonitorJob` | Çdo 1 min | Gjen tiketat që kanë kaluar afatin, i eskalon, log + njoftim + email |
| `AutoCloseJob` | Çdo 1 orë | Mbyll tiketat `Resolved` më të vjetra se 3 ditë |
| `EmailOutboxJob` | Çdo 30 s | Dërgon email-et `Pending`, retry deri 5 herë |

> **Pse `BackgroundService` i ASP.NET Core dhe jo Hangfire/Quartz?** Është i integruar, pa paketa, dhe të mëson si funksionon realisht (`PeriodicTimer`, `IServiceScopeFactory` për DbContext). Kujdes: me disa instanca të API-së job-i do të ekzekutohej dyfish. Kjo zgjidhet me Hangfire më vonë, dhe është pikë e mirë për ta përmendur në intervistë.

---

## 4. Struktura e projektit

### 4.1 Monorepo

```
teamdesk/
├── backend/
│   ├── TeamDesk.sln
│   ├── src/
│   │   ├── TeamDesk.Domain/            # Entitetet dhe rregullat, pa varësi
│   │   │   ├── Entities/               # Ticket, User, Comment, Team...
│   │   │   ├── Enums/                  # TicketStatus, Priority, Role
│   │   │   └── Rules/                  # TicketWorkflow.cs, SlaCalculator.cs
│   │   │
│   │   ├── TeamDesk.Application/       # Logjika e biznesit (use cases)
│   │   │   ├── Common/                 # PagedResult, exceptions, IClock
│   │   │   ├── Interfaces/             # IAppDbContext, ICurrentUser, IFileStorage, IEmailQueue
│   │   │   ├── Auth/
│   │   │   ├── Tickets/                # Dtos/, Validators/, TicketService.cs
│   │   │   ├── Comments/
│   │   │   ├── Attachments/
│   │   │   ├── Notifications/
│   │   │   ├── Dashboard/
│   │   │   └── Users/
│   │   │
│   │   ├── TeamDesk.Infrastructure/    # Gjithçka që prek botën e jashtme
│   │   │   ├── Persistence/            # AppDbContext, Configurations/, Migrations/, Seed/
│   │   │   ├── Identity/               # JwtTokenService, RefreshTokenService
│   │   │   ├── Storage/                # LocalFileStorage
│   │   │   ├── Email/                  # SmtpEmailSender
│   │   │   └── Jobs/                   # SlaMonitorJob, AutoCloseJob, EmailOutboxJob
│   │   │
│   │   └── TeamDesk.Api/               # HTTP: controllers, auth, middleware
│   │       ├── Controllers/
│   │       ├── Authorization/          # Permissions.cs, RolePermissions.cs, PermissionHandler.cs
│   │       ├── Middleware/             # GlobalExceptionHandler → ProblemDetails
│   │       ├── Program.cs
│   │       └── appsettings.json
│   │
│   ├── tests/
│   │   ├── TeamDesk.UnitTests/         # Workflow, SLA, services
│   │   └── TeamDesk.IntegrationTests/  # WebApplicationFactory + Testcontainers
│   └── Dockerfile
│
├── frontend/
│   ├── src/
│   │   ├── app/
│   │   │   ├── (auth)/login, register
│   │   │   ├── (portal)/               # Customer: tickets, tickets/new, tickets/[id]
│   │   │   ├── (staff)/                # Agent/Manager/Admin
│   │   │   │   ├── dashboard/
│   │   │   │   ├── queue/              # tiketat e ekipit
│   │   │   │   ├── tickets/[id]/
│   │   │   │   └── admin/              # users, teams, categories, sla
│   │   │   └── layout.tsx
│   │   ├── components/                 # ui/, tickets/, dashboard/, layout/
│   │   ├── lib/                        # api-client.ts, auth.ts, permissions.ts
│   │   ├── types/                      # tipet e DTO-ve
│   │   └── middleware.ts               # ridrejtim sipas login/rolit
│   └── Dockerfile
│
├── docs/                               # ky dokument, screenshot-e
├── .github/workflows/ci.yml            # build + test backend, lint + build frontend
├── docker-compose.yml                  # api, web, postgres, mailpit
└── README.md
```

### Pse? Vendimet kryesore të arkitekturës

1. **4 projekte (Domain, Application, Infrastructure, Api).** Varësitë shkojnë vetëm brenda: `Api → Application → Domain`, dhe `Infrastructure` implementon interface-at e `Application`. Rregulla e workflow-t (`TicketWorkflow.cs`) s'di asgjë për HTTP apo PostgreSQL, ndaj testohet me një unit test të thjeshtë. Ky është "Clean Architecture" në formën e tij më të thjeshtë.
2. **Pa repository pattern të veçantë.** Në WatchesShop keni repositories sepse PHP/PDO s'ka abstraksion. Këtu EF Core `DbContext` është vetë repository + unit of work, kështu service-t e përdorin direkt përmes `IAppDbContext`. Më pak kod, të njëjtat përfitime.
3. **Pa MediatR/CQRS.** Janë të njohura, por për këtë madhësi shtojnë shtresa pa vlerë. Service të thjeshta (`TicketService.ChangeStatusAsync`) janë më të lehta për t'u kuptuar dhe shpjeguar.
4. **`IClock` në vend të `DateTime.UtcNow`.** SLA varet nga koha. Me `IClock` në teste mund ta "lëvizni kohën" 5 orë përpara dhe të verifikoni eskalimin pa pritur.
5. **Frontend me route groups `(portal)` dhe `(staff)`.** Klienti dhe stafi kanë layout dhe navigim të ndryshëm. `middleware.ts` ridrejton nëse roli s'përputhet. Kujdes: kjo është vetëm për UX, siguria e vërtetë është në API.
6. **Token-at:** access token në memorie të frontend-it, refresh token në cookie `httpOnly` (JavaScript s'mund ta lexojë, kështu XSS s'mund ta vjedhë).
7. **Mailpit në Docker.** Server SMTP i rremë që i kap të gjitha email-et dhe i shfaq në një UI web. Testoni email-et pa dërguar asgjë jashtë.

---

## 5. Rendi i ndërtimit (Faza 2 e tutje)

Një modul në një kohë, secili në branch dhe PR të vet:

| # | Moduli | Çka mësoni |
|---|---|---|
| 1 | Setup: solution, Docker Compose (Postgres), EF Core, migrimi i parë, Swagger, `/health` | Struktura .NET, DI, migrations |
| 2 | Auth: Identity, JWT, refresh token, permissions, seed i roleve | Autentikim vs autorizim, policies |
| 3 | Users, Teams, Categories, SLA policies (CRUD admin) | Controllers, DTO, validim, ProblemDetails |
| 4 | Tickets + workflow + caktim | Rregulla biznesi, unit tests, concurrency |
| 5 | Comments + Attachments | Upload skedarësh, kontroll resursi |
| 6 | Activity log | Efekte anësore, transaksione |
| 7 | Notifications + Email outbox + Mailpit | Background jobs, outbox pattern |
| 8 | SLA monitor + auto-close | `BackgroundService`, `IClock`, teste me kohë |
| 9 | Dashboard | Query agregate me LINQ, indekse |
| 10 | Frontend (portal + staff) | Next.js App Router, lidhje me API |
| 11 | Integration tests + GitHub Actions | Testcontainers, CI |
| 12 | Deploy + demo accounts + README | Docker në prodhim |

Hapi i parë konkret: **moduli 1 (Setup)**.

---

## Fjalorth i shkurtër

- **SLA (Service Level Agreement):** afati i premtuar për përgjigje dhe zgjidhje.
- **Eskalim:** kur afati kalon, tiketa i shfaqet managerit si problem.
- **Outbox pattern:** ruaje mesazhin në DB bashkë me ndryshimin, dërgoje më vonë me job.
- **Optimistic concurrency:** mos blloko rreshtin; nëse dikush e ndryshoi ndërkohë, refuzo ruajtjen.
- **ProblemDetails:** formati standard JSON për gabime në API (`type`, `title`, `status`, `detail`, `errors`).
