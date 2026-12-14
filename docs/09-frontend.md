# Moduli 9: Frontend (Next.js)

> Qëllimi: një aplikacion i thjeshtë dhe i pastër ku çdo rol sheh vetëm atë që i duhet.

## Struktura e folderave

```
frontend/src/
├── app/                      ← faqet (çdo folder = një URL)
│   ├── page.tsx              ← "/" të çon te /dashboard ose /login
│   ├── (auth)/               ← faqet pa login (kllapat s'dalin në URL)
│   │   ├── layout.tsx        ← kartela në mes të ekranit
│   │   ├── login/page.tsx
│   │   └── register/page.tsx
│   └── (app)/                ← faqet me login
│       ├── layout.tsx        ← sidebar + header + "a je i kyçur?"
│       ├── dashboard/
│       ├── tickets/          ← lista, new/, [id]/
│       ├── notifications/
│       ├── profile/
│       └── admin/            ← users, teams, categories, sla, activity
├── components/
│   ├── ui/                   ← blloqe të përgjithshme: Button, Input, Card, Modal...
│   ├── layout/               ← Sidebar, Header, NotificationBell
│   ├── tickets/              ← StatusBadge, SlaTimer, CommentThread, TicketActions...
│   └── dashboard/            ← StatCard, DailyChart, BreakdownList
├── hooks/useApi.ts           ← merr të dhëna nga API
└── lib/
    ├── api.ts                ← fetch + token + refresh
    ├── auth.tsx              ← kush është i kyçur (useAuth)
    ├── types.ts              ← format e JSON-it (si DTO-të në C#)
    ├── permissions.ts        ← kopje e Permissions.cs
    ├── workflow.ts           ← kopje e TicketWorkflow.cs
    └── format.ts             ← data, kohë, madhësi file-i
```

Rregulli: **`ui/` nuk di asgjë për tiketat**, kurse `tickets/` përdor `ui/`. Kështu komponentët bazë mund t'i përdorësh kudo.

## Si flet frontend-i me API-n

`next.config.ts` i dërgon të gjitha `/api/*` te backend-i:

```ts
async rewrites() {
  return [{ source: "/api/:path*", destination: `${API_URL}/api/:path*` }];
}
```

Për browser-in, frontend-i dhe API janë **në të njëjtin domain**. Prandaj cookie `td_refresh` (SameSite=Strict) funksionon dhe s'kemi probleme me CORS.

## Tokenat: ku ruhen

| Token | Ku | Pse |
|---|---|---|
| Access token (15 min) | Në memorie (variabël në `api.ts`) | JavaScript-i i keq s'mund ta lexojë nga `localStorage` |
| Refresh token (7 ditë) | Cookie `httpOnly` | JavaScript-i s'e sheh fare |

Kur hapet faqja, access token-i s'ekziston (memoria fshihet). `AuthProvider` thërret `/api/auth/refresh`, dhe nëse cookie është valid, përdoruesi mbetet i kyçur.

### Kur skadon access token-i

```ts
if (response.status === 401 && canRetry) {
  const session = await refreshSession(); // merr token të ri
  if (session) return request(path, init, false); // provo edhe një herë
  onSessionExpired?.(); // s'ka më sesion → logout
}
```

Nëse 3 kërkesa marrin 401 njëkohësisht, `refreshSession()` bën **vetëm një** refresh dhe të gjitha presin atë. Pa këtë, refresh token-i do përdorej 3 herë dhe API do mendonte se është vjedhur (reuse detection), pra do i mbyllte të gjitha sesionet.

## useApi: si merren të dhënat

```tsx
const { data, error, isLoading, reload } = useApi<Ticket[]>("/tickets");
```

- Kur ndryshon `path` (p.sh. filter i ri), merr të dhënat prapë.
- `reload()` i merr prapë pa ndryshuar path-in (p.sh. pas një komenti të ri).
- Të dhënat e vjetra mbeten në ekran derisa vijnë të rejat, kështu lista s'dridhet.
- Me `null` si path, pret (p.sh. aktiviteti ngarkohet vetëm nëse ke leje).

## Permissions në frontend

```tsx
const { can } = useAuth();
{can(Permissions.TicketsAssign) && <AssigneeSelect ... />}
```

**E rëndësishme:** fshehja e butonit është vetëm për pamje. Siguria e vërtetë është në API, që i kontrollon prapë të gjitha. Nëse dikush e thërret API-n me Postman, prapë merr 403.

Sidebar-i i shfaq linqet sipas lejeve: klienti sheh 4 linqe, admini sheh edhe "Administration".

## Butonat e tiketës (TicketActions)

Butonat varen nga roli, statusi dhe kush e ka tiketën:

| Butoni | Kush e sheh |
|---|---|
| Claim ticket | Agjenti, kur tiketa s'ka askënd dhe është e ekipit të tij |
| Start working | Agjenti i caktuar ose manageri, kur statusi është Open |
| Mark as resolved | Agjenti i caktuar ose manageri |
| Yes, it is fixed / Not fixed | Klienti, kur statusi është Resolved |
| Close without resolving | Vetëm manageri/admini (kërkon arsye në modal) |

Rregullat janë të njëjta me `TicketPermissions.cs`. `lib/workflow.ts` është kopje e `TicketWorkflow.cs`.

## Filtrat në URL

Te lista e tiketave filtrat ruhen në URL: `/tickets?status=Open&priority=High&page=2`.

- Mund ta ruash si bookmark ose ta dërgosh te dikush.
- Butoni "Back" i browser-it funksionon.
- Kartelat në dashboard janë linqe direkt te lista e filtruar (p.sh. "Overdue" → `/tickets?overdue=true`).

`useSearchParams()` dhe `useParams()` duhet të jenë brenda `<Suspense>`, përndryshe `next build` dështon. Prandaj faqet duken kështu:

```tsx
export default function TicketsPage() {
  return (
    <Suspense fallback={<Spinner />}>
      <TicketList />
    </Suspense>
  );
}
```

## Shkarkimi i file-ave

Një `<a href="/api/attachments/...">` s'funksionon, sepse download-i kërkon header-in `Authorization`. Prandaj `downloadFile()` e merr file-in me `fetch`, krijon një URL të përkohshme dhe e klikon:

```ts
const blob = await api.get<Blob>(path);
const url = URL.createObjectURL(blob);
```

## Grafiku pa librari

`DailyChart` është bërë me `div`: lartësia e çdo shtylle është përqindje e ditës me më shumë tiketa.

```tsx
<div style={{ height: `${(day.created / max) * 100}%` }} />
```

Për një grafik të thjeshtë s'ia vlen të shtosh 100 KB librari.

## SEO

Ky është demo, jo faqe publike. `layout.tsx` ka `robots: { index: false }`, që Google të mos e indeksojë.

## Si ta provosh

```bash
docker compose up -d                        # postgres + mailpit
cd backend && dotnet run --project src/TeamDesk.Api --urls http://localhost:5080
cd frontend && npm install && npm run dev   # http://localhost:3000
```

Te faqja e login-it ka butona "Try a demo account". Provo këtë rrjedhë:

1. **Customer** krijon tiketë me file
2. **Agent** e merr (Claim), Start working, shkruan një internal note dhe një përgjigje, Mark as resolved
3. **Customer** sheh vetëm përgjigjen (jo shënimin), merr njoftim, klikon "Yes, it is fixed"
4. **Manager** sheh dashboard-in me grafikun dhe tabelën e agjentëve

## Pyetje intervistë

1. **Pse access token-i në memorie e jo në localStorage?** `localStorage` e lexon çdo script në faqe, pra një bug XSS do e vidhte. Memoria humbet në refresh, por cookie `httpOnly` e rikthen sesionin.
2. **Pse fshihen butonat nëse API kontrollon prapë?** Për përvojë më të mirë: përdoruesi s'duhet të shohë butona që i japin gabim. Siguria mbetet në server.
3. **Pse rewrites në vend të CORS?** Me të njëjtin origin, cookie SameSite=Strict funksionon dhe s'ka preflight request për çdo thirrje.
4. **Pse "use client" në faqe?** Faqet varen nga përdoruesi i kyçur dhe token-i që është vetëm në browser. Server Components do kërkonin token-in në cookie, që e komplikon auth-in për këtë projekt.
