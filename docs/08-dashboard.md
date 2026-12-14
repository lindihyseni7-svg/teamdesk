# Moduli 8: Dashboard dhe statistika

> Qëllimi: secili rol sheh numrat që i duhen. Manageri sheh si po performon ekipi.

## Endpoint-et

| Endpoint | Kush | Çka kthen |
|---|---|---|
| `GET /api/dashboard/me` | Të gjithë | Numrat e tiketave që sheh ai përdorues |
| `GET /api/dashboard/overview?days=30` | Manager, Admin | Totalet, mesataret, % SLA, grafiku ditor |
| `GET /api/dashboard/agents?days=30` | Manager, Admin | Performanca për secilin agjent |

## Metrikat dhe si llogariten

| Metrika | Formula |
|---|---|
| Koha mesatare e përgjigjes së parë | mesatarja e `FirstRespondedAt - CreatedAt` |
| Koha mesatare e zgjidhjes | mesatarja e `ResolvedAt - CreatedAt` |
| % SLA e respektuar | tiketat e zgjidhura para `ResolutionDueAt` / të gjitha të zgjidhurat × 100 |
| Të vonuara tani | të hapura dhe `ResolutionDueAt < tani` |

Kur s'ka të dhëna, kthejmë `null` (jo `0`). "0% SLA" do të thoshte "dështuam në gjithçka", kurse `null` do të thotë "s'ka çka të matet".

## Ku bëhet llogaritja

```csharp
// COUNT dhe GROUP BY → në databazë (shpejt, kthen pak rreshta)
var byStatus = await tickets
    .GroupBy(t => t.Status)
    .Select(g => new CountByKey(g.Key.ToString(), g.Count()))
    .ToListAsync();

// Mesataret → lexojmë vetëm 2–3 kolona dhe llogarisim në C# (kod më i lexueshëm)
var resolved = await tickets
    .Where(t => t.ResolvedAt >= from)
    .Select(t => new { t.CreatedAt, ResolvedAt = t.ResolvedAt!.Value, t.ResolutionDueAt })
    .ToListAsync();
```

Për një projekt me miliona tiketa, edhe mesataret do kalonin në SQL. Këtu zgjodhëm lexueshmërinë.

## Grafiku ditor

`perDay` ka **çdo** ditë të periudhës, edhe ato me 0 tiketa, që grafiku të mos ketë vrima:

```csharp
Enumerable.Range(0, days).Select(i => DateOnly.FromDateTime(from.AddDays(i)))
```

## Demo data

`DevDataSeeder` krijon 8 përdorues dhe 40 tiketa realiste nga 30 ditët e fundit: disa të hapura, disa të vonuara, shumica të mbyllura. Kështu dashboard-i ka numra që në hapjen e parë.

`new Random(42)`: e njëjta "rastësi" në çdo kompjuter, që demo të duket gjithmonë njësoj.

## Si ta provosh

Login si `manager@teamdesk.test` → `GET /api/dashboard/overview?days=30`

## Pyetje intervistë

1. **Pse s'i llogarit statistikat në frontend?** Do duhej të shkarkoje të gjitha tiketat; serveri kthen vetëm numrat.
2. **Si do e përshpejtoje me shumë të dhëna?** Indekse në `created_at` dhe `resolved_at`, agregim në SQL, ose tabelë me statistika të parallogaritura çdo natë.
