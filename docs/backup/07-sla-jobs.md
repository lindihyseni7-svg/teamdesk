# Moduli 7: SLA, eskalimi dhe background jobs

> Qëllimi: sistemi vetë kujdeset që asnjë tiketë të mos harrohet.

## Skedarët

```
Application/Sla/SlaMonitorService.cs   ← LOGJIKA: çka eskalohet, çka mbyllet

Infrastructure/Jobs/
  PeriodicJob.cs       ← klasa bazë: "ekzekuto RunAsync çdo X kohë"
  SlaMonitorJob.cs     ← çdo 1 minutë → EscalateOverdueTicketsAsync
  AutoCloseJob.cs      ← çdo 1 orë   → AutoCloseResolvedTicketsAsync
  EmailOutboxJob.cs    ← çdo 30 sek  → dërgon email-et
```

## Si funksionon SLA

Kur krijohet tiketa:

```csharp
ticket.FirstResponseDueAt = CreatedAt + policy.FirstResponseMinutes;
ticket.ResolutionDueAt    = CreatedAt + policy.ResolutionMinutes;
```

| Prioriteti | Përgjigja e parë | Zgjidhja |
|---|---|---|
| Urgent | 1 orë | 8 orë |
| High | 4 orë | 24 orë |
| Medium | 8 orë | 3 ditë |
| Low | 24 orë | 7 ditë |

## Eskalimi (çdo minutë)

Një tiketë eskalohet kur është ende e hapur dhe:
- ka kaluar `ResolutionDueAt`, **ose**
- askush s'është përgjigjur dhe ka kaluar `FirstResponseDueAt`.

Atëherë:
1. `IsEscalated = true` (eskalohet vetëm një herë)
2. Historia: "System → Escalated: Resolution time exceeded"
3. Njoftim + email te agjenti **dhe** manageri i ekipit

## Auto-close (çdo orë)

Tiketat `Resolved` prej më shumë se 3 ditësh mbyllen vetë. Klienti s'u përgjigj, pra problemi u zgjidh.

## Pse logjika s'është brenda job-it?

```
SlaMonitorJob (Infrastructure)          SlaMonitorService (Application)
───────────────────────────────         ─────────────────────────────────
"çdo minutë thirre service-in"   ──►    "gjej tiketat e vonuara dhe eskaloji"
```

- Job-i di vetëm **kur**.
- Service-i di **çka**.

Kështu e testojmë logjikën me `FakeClock` ("ora është 10:00, afati ishte 09:55") pa pritur asnjë minutë:

```csharp
var ticket = AddTicket(TicketStatus.InProgress, resolutionDueAt: _clock.UtcNow.AddMinutes(-5));
var count = await _sut.EscalateOverdueTicketsAsync(default);
Assert.True(ticket.IsEscalated);
```

## `PeriodicJob`: një klasë bazë, tre job-e

Pa klasën bazë, secili job do përsëriste timer-in, scope-in dhe `try/catch`. Tani një job duket kështu:

```csharp
public class AutoCloseJob(...) : PeriodicJob(...)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        await services.GetRequiredService<ISlaMonitorService>().AutoCloseResolvedTicketsAsync(ct);
    }
}
```

## Veprimet e sistemit në histori

`ActivityLog.ActorId = null` do të thotë "System". Në UI shfaqet "System", jo një person.

## Ndalimi i job-eve

Në `appsettings.json`: `"Jobs": { "Enabled": false }`. Integration tests e përdorin këtë që job-et të mos ndërhyjnë.

## Si ta provosh

1. Si admin: `PUT /api/sla-policies/Urgent` `{ "firstResponseMinutes": 1, "resolutionMinutes": 480 }`
2. Si klient: krijo tiketë `Urgent`
3. Prit 1–2 minuta → `GET /api/tickets/{id}` → `"isEscalated": true`
4. http://localhost:8025 → email-i i eskalimit
5. Ktheje SLA-në në 60 minuta

## Pyetje intervistë

1. **Si e teston kodin që varet nga koha?** Me `IClock` dhe një `FakeClock` në teste.
2. **Çka ndodh nëse job-i hedh exception?** `PeriodicJob` e kap, e logon dhe provon në tik-un e radhës.
3. **Çka ndodh me 2 instanca të API-së?** Eskalimi mund të ndodhë dy herë; zgjidhje: Hangfire ose lock në DB.
