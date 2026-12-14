# Moduli 2: Autentikimi dhe autorizimi

> Qëllimi: përdoruesit regjistrohen dhe hyjnë, dhe secili rol sheh dhe bën vetëm atë që i lejohet.

## Dy fjalë që ngatërrohen

| | Pyetja | Gabimi |
|---|---|---|
| **Autentikimi** | Kush je? | `401 Unauthorized` |
| **Autorizimi** | Çka të lejohet? | `403 Forbidden` |

## Skedarët kryesorë

```
Domain/Entities/User.cs, RefreshToken.cs      ← tabelat users, refresh_tokens
Domain/Enums/UserRole.cs                       ← Customer, Agent, Manager, Admin

Application/Auth/
  AuthDtos.cs          ← çka vjen dhe çka kthehet (RegisterRequest, AuthResponse...)
  AuthValidators.cs    ← rregullat e validimit (FluentValidation)
  AuthService.cs       ← logjika: register, login, refresh, logout
Application/Common/Security/
  Permissions.cs       ← lista e lejeve ("tickets.assign", "users.manage"...)
  RolePermissions.cs   ← cili rol çfarë leje ka (NJË vend i vetëm)

Infrastructure/Identity/
  TokenService.cs      ← krijon JWT dhe refresh token
  PasswordHasher.cs    ← hash i fjalëkalimit (PBKDF2)

Api/Controllers/AuthController.cs
Api/Authorization/     ← HasPermission atributi dhe handler-i
Api/Extensions/SecurityExtensions.cs  ← konfigurimi i JWT, policies, rate limit
```

## Rrjedha e login-it

```
1. POST /api/auth/login { email, password }
2. AuthService gjen user-in, verifikon hash-in e fjalëkalimit
3. Krijon:
   - access token (JWT, 15 min)  → në JSON
   - refresh token (random, 7 ditë) → në cookie httpOnly
4. Frontend-i dërgon "Authorization: Bearer <JWT>" në çdo request
5. Kur JWT skadon → POST /api/auth/refresh (cookie dërgohet vetë) → JWT i ri
```

### Pse dy token-a?
- **JWT** nuk kontrollohet në databazë (shpejt), por s'mund të anulohet. Prandaj jeton shkurt.
- **Refresh token** ruhet në databazë, prandaj mund ta anulojmë (logout, çaktivizim).

### Pse cookie `httpOnly`?
JavaScript s'mund ta lexojë. Nëse faqja ka gabim XSS, sulmuesi s'mund ta vjedhë refresh token-in.

### Rotacioni dhe "reuse detection"
Çdo refresh token përdoret **vetëm një herë**. Nëse dikush përdor një token të vjetër (të vjedhur), sistemi i mbyll **të gjitha** sesionet e atij përdoruesi.

### Pse ruhet hash i token-it e jo token-i?
Nëse dikush e vjedh databazën, me hash-et s'mund të hyjë askund.

## Permissions në vend të roleve

```csharp
// ❌ Me role: nëse ndryshon rregulla, kërkon në 20 controllers
[Authorize(Roles = "Manager,Admin")]

// ✅ Me permissions: ndryshon vetëm RolePermissions.cs
[HasPermission(Permissions.TicketsAssign)]
```

Si funksionon:
1. JWT ka claim-in `role: "Manager"`.
2. `HasPermission` kërkon policy-n `"tickets.assign"`.
3. `PermissionAuthorizationHandler` pyet `RolePermissions.Has(Manager, "tickets.assign")`.

## Validimi me FluentValidation

```csharp
RuleFor(x => x.Email).NotEmpty().EmailAddress();
RuleFor(x => x.Password).MinimumLength(8).Matches("[A-Z]");
```

Nëse dështon → `ValidationException` → `GlobalExceptionHandler` e kthen në `400` me listën e gabimeve.

## Gabimet si exceptions

| Exception | Kodi HTTP |
|---|---|
| `ValidationException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

Service-t vetëm hedhin exception. `GlobalExceptionHandler` vendos kodin dhe formatin. Controller-at mbeten të shkurtër.

## Si ta provosh në Swagger

1. `POST /api/auth/login` me `agent@teamdesk.test` / `Demo123!`
2. Kopjo `accessToken`
3. Kliko **Authorize** dhe ngjite
4. `GET /api/auth/me` → 200

## Pyetje intervistë

1. **Ku e ruan JWT-në në frontend dhe pse?** Në memorie; refresh token-in në cookie httpOnly.
2. **Si e bën logout me JWT?** JWT s'anulohet; anulohet refresh token-i dhe JWT skadon pas 15 min.
3. **Pse e njëjta porosi gabimi për email të gabuar dhe fjalëkalim të gabuar?** Që sulmuesi të mos zbulojë cilat email-e ekzistojnë.
