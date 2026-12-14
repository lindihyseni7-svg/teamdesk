# Moduli 3: Administrimi (users, teams, categories, SLA)

> Qëllimi: admini menaxhon njerëzit dhe konfigurimin para se të fillojnë tiketat.

## Skedarët

```
Application/
  Common/Models/PagedResult.cs    ← paginimi i përbashkët
  Users/      UserDtos, UserValidators, UserService
  Teams/      TeamDtos, TeamValidators, TeamService
  Categories/ CategoryDtos, CategoryValidators, CategoryService
  SlaPolicies/SlaPolicyDto, SlaPolicyValidators, SlaPolicyService
Api/Controllers/
  UsersController, TeamsController, CategoriesController, SlaPoliciesController
```

Çdo modul ka të njëjtën formë: **DTO → Validator → Service → Controller**. Kur e kupton njërin, i kupton të gjithë.

## Paginimi

```csharp
return await users
    .OrderBy(u => u.FullName)
    .Select(ToDto)
    .ToPagedResultAsync(query, cancellationToken);
```

Përgjigjja:
```json
{ "items": [...], "page": 1, "pageSize": 20, "totalCount": 57, "totalPages": 3 }
```

`PageSize` kufizohet në max 100, që askush të mos kërkojë 1 milion rreshta.

## Projeksioni (`Select`) në DTO

```csharp
.Select(u => new UserDto(u.Id, u.Email, ..., u.Team != null ? u.Team.Name : null))
```

EF Core e kthen në një SQL me `JOIN` dhe lexon vetëm kolonat që duhen. Pa `Include`, pa ngarkuar objekte të plota.

## Rregullat e biznesit

| Rregulla | Ku |
|---|---|
| Customer s'mund të jetë në ekip | `UserService.SetTeamAsync` |
| Kur roli bëhet Customer, del nga ekipi | `UserService.ChangeRoleAsync` |
| Admini s'e çaktivizon dhe s'ia ndryshon rolin vetes | `UserService` |
| I çaktivizuari del nga të gjitha sesionet | `UserService.ChangeStatusAsync` |
| Manageri ndryshon vetëm anëtarët e ekipit të vet | `TeamService.EnsureCanManageMembers` |
| Ekipi me anëtarë s'fshihet | `TeamService.DeleteAsync` |
| Kategoritë s'fshihen, vetëm çaktivizohen | `CategoryService` |
| SLA e re vlen vetëm për tiketat e reja | `SlaPolicyService` |

### Leja (permission) vs kontrolli i resursit
- `[HasPermission(Permissions.TeamMembersManage)]` → "A mund të menaxhojë anëtarë ky rol?"
- `EnsureCanManageMembers(team)` → "A mund t'i menaxhojë anëtarët e **këtij** ekipi?"

I pari është në controller, i dyti në service, sepse duhet të dihet cili ekip.

## Si ta provosh

Login si `admin@teamdesk.test`, pastaj:
- `GET /api/users?role=Agent&search=dren`
- `POST /api/teams` `{ "name": "QA", "description": null, "managerId": null }`
- `PUT /api/sla-policies/Urgent` `{ "firstResponseMinutes": 30, "resolutionMinutes": 240 }`

Login si `manager@teamdesk.test` dhe provo `POST /api/teams/2/members` → `403`.

## Pyetje intervistë

1. **Pse soft delete (`IsActive`) për përdoruesit?** Komentet dhe historia e tyre duhet të mbeten.
2. **Pse 409 Conflict e jo 400?** Request-i është i saktë, por bie ndesh me gjendjen aktuale.
