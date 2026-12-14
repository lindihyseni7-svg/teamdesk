# Moduli 6: Njoftimet dhe email-i

> Qëllimi: njerëzit mësojnë menjëherë kur diçka ndodh në tiketat e tyre, në aplikacion dhe me email.

## Skedarët

```
Domain/Entities/Notification.cs    ← njoftimi te "zilja" 🔔
Domain/Entities/EmailMessage.cs    ← email-i në pritje (outbox)

Application/Notifications/NotificationService.cs   ← krijon njoftime dhe email-e
Application/Common/Interfaces/IEmailSender.cs

Infrastructure/Email/SmtpEmailSender.cs  ← dërgon me MailKit
Infrastructure/Jobs/EmailOutboxJob.cs    ← çdo 30 sekonda dërgon email-et në pritje

Api/Controllers/NotificationsController.cs
docker-compose.yml                       ← shërbimi mailpit
```

## Kur dërgohet njoftim

| Ngjarja | Kush njoftohet | Email? |
|---|---|---|
| Tiketa i caktohet agjentit | Agjenti | Po |
| Stafi i përgjigjet klientit | Klienti | Po |
| Klienti komenton | Agjenti i caktuar | Jo |
| Statusi ndryshon | Klienti dhe agjenti | Vetëm kur bëhet **Resolved** |
| Tiketa eskalohet (moduli 7) | Agjenti dhe manageri | Po |

Rregull: **personi që e bëri veprimin s'njoftohet kurrë**.

## Outbox pattern

Problemi: nëse dërgojmë email brenda request-it dhe serveri SMTP është i ngadaltë ose bie:
- klienti pret 10 sekonda,
- ose tiketa ruhet, por email-i humb.

Zgjidhja:

```
Request ──► ruaj ndryshimin + email-in në tabelën email_outbox (NJË transaksion) ──► 200 OK
                                                   │
EmailOutboxJob (çdo 30s) ──► lexon "Pending" ──► dërgon ──► "Sent"
                                                   └─ dështon? Attempts++, provo prapë (max 5) ──► "Failed"
```

Përfitimet:
- Request-i është i shpejtë.
- Asnjë email s'humbet: ose ruhen të dyja (ndryshimi + email), ose asnjëra.
- Nëse SMTP bie, email-et dërgohen kur të kthehet.

## Background job (`BackgroundService`)

```csharp
using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
do
{
    await SendPendingEmailsAsync(stoppingToken);
}
while (await timer.WaitForNextTickAsync(stoppingToken));
```

Dy gjëra të rëndësishme:
1. **Scope i ri për çdo run.** Job-i jeton sa aplikacioni, kurse `DbContext` është "scoped" (një për request). Prandaj `scopeFactory.CreateScope()`.
2. **`try/catch` rreth çdo run-i.** Një gabim s'duhet ta rrëzojë gjithë API-në.

Kufizim i njohur: me 2 instanca të API-së, job-i do ekzekutohej dy herë. Zgjidhja në projekte të mëdha: Hangfire, Quartz ose `SELECT ... FOR UPDATE SKIP LOCKED`.

## Mailpit

Server SMTP i rremë për zhvillim. Kap çdo email, s'dërgon asgjë jashtë.

```powershell
docker compose up -d
```

Hap http://localhost:8025 dhe i sheh email-et.

## Pse polling dhe jo SignalR?

Frontend-i pyet `GET /api/notifications/unread-count` çdo 30 sekonda. Është një query e vogël me indeks `(user_id, is_read)`. SignalR do ishte "real-time", por shton kompleksitet që s'na duhet tani.

## Si ta provosh

1. `docker compose up -d` dhe nis API-në
2. Si manager: `POST /api/tickets/{id}/assign` te agjenti
3. Si agjent: `GET /api/notifications/unread-count` → `{ "count": 1 }`
4. Pas 30 sekondash: http://localhost:8025 → email-i "[TD-1000] ..."

## Pyetje intervistë

1. **Çka është outbox pattern?** Ruaj mesazhin në DB në të njëjtin transaksion me ndryshimin; dërgoje më vonë me një proces tjetër.
2. **Pse s'dërgon email direkt?** Shpejtësi, besueshmëri, retry.
