# Moduli 5: Komentet dhe attachments

> Qëllimi: klienti dhe stafi komunikojnë brenda tiketës dhe mund të ngarkojnë skedarë.

## Skedarët

```
Domain/Entities/Comment.cs       ← IsInternal, CanBeEditedBy (15 min)
Domain/Entities/Attachment.cs    ← vetëm të dhënat e skedarit (emri, madhësia, shtegu)

Application/Comments/CommentService.cs
Application/Attachments/AttachmentService.cs   ← validimi i skedarëve
Application/Common/Interfaces/IFileStorage.cs  ← "ruaje diku" (interface)

Infrastructure/Storage/LocalFileStorage.cs     ← "ruaje në disk" (implementimi)

Api/Controllers/CommentsController.cs, AttachmentsController.cs
```

## Komentet publike dhe shënimet e brendshme

| | Klienti e sheh? | Kush e shkruan? |
|---|---|---|
| Koment publik | Po | Të gjithë |
| Shënim i brendshëm (`IsInternal`) | **Jo** | Vetëm stafi |

```csharp
if (viewer.IsCustomer)
{
    comments = comments.Where(c => !c.IsInternal);
}
```

Edhe skedarët e bashkangjitur në shënime të brendshme fshihen nga klienti.

## "First response" për SLA

Përgjigjja e parë **publike** e stafit e ndal orën e "përgjigjes së parë":

```csharp
if (!viewer.IsCustomer && !request.IsInternal && ticket.FirstRespondedAt is null)
{
    ticket.FirstRespondedAt = now;
}
```

Shënimi i brendshëm s'llogaritet, sepse klienti s'e sheh.

## Editimi brenda 15 minutave

```csharp
public bool CanBeEditedBy(Guid userId, DateTime nowUtc) =>
    AuthorId == userId && nowUtc - CreatedAt <= EditWindow;
```

Rregulla është në entitet (Domain), sepse është rregull biznesi dhe s'varet nga databaza.

## Si ruhen skedarët

```
Upload ──► AttachmentService ──► IFileStorage ──► LocalFileStorage ──► uploads/2026/12/3f2a9c...png
                │
                └──► databaza: FileName="screenshot.png", StoragePath="2026/12/3f2a9c...png"
```

### Siguria e upload-it

| Rreziku | Mbrojtja |
|---|---|
| Skedar i madh që mbush diskun | Max 5 MB (`MaxFileSizeBytes` + `RequestSizeLimit`) |
| `virus.exe` | Vetëm prapashtesa të lejuara: jpg, png, gif, pdf, txt, log, zip |
| Emër si `../../web.config` | Emri në disk gjenerohet nga ne (`Guid`), emri origjinal ruhet vetëm në DB |
| Shtegu del jashtë folderit | `LocalFileStorage.ToFullPath` kontrollon që shtegu mbetet brenda `uploads/` |
| Content-Type i rremë | `ContentType` merret nga lista jonë sipas prapashtesës, jo nga klienti |

### Pse interface `IFileStorage`?

Sot skedarët ruhen në disk. Kur të mësosh AWS, shkruan `S3FileStorage : IFileStorage` dhe ndryshon **një rresht** në `DependencyInjection.cs`. `AttachmentService` s'ndryshon fare.

### Pse `UploadFile` e jo `IFormFile`?

`IFormFile` është tip i ASP.NET. Shtresa `Application` s'duhet ta njohë HTTP-në, prandaj controller-i e kthen në `UploadFile(Stream, FileName, ContentType, Length)`.

## Si ta provosh në Swagger

1. Si klient: `POST /api/tickets/{id}/comments` `{ "body": "Any update?" }`
2. Si agjent: `{ "body": "Check the logs", "isInternal": true }`
3. Si klient: `GET /api/tickets/{id}/comments` → shënimi i brendshëm s'shfaqet
4. `POST /api/tickets/{id}/attachments` → zgjidh një PNG
5. `GET /api/attachments/{id}` → shkarkohet

## Pyetje intervistë

1. **Ku i ruan skedarët dhe pse jo në databazë?** Databaza është për të dhëna të strukturuara; skedarët e mëdhenj e ngadalësojnë dhe e rëndojnë backup-in.
2. **Si e mbron upload-in?** Madhësia, lista e lejuar e tipeve, emra të gjeneruar, kontrolli i shtegut.
