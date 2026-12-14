# Harta e funksioneve

Kur do të ndryshosh diçka, gjej rreshtin dhe hap këto file.

| Funksioni | Backend | Frontend |
|---|---|---|
| Login, register, refresh, profili | `Controllers/AuthController.cs`, `Services/AuthService.cs`, `Security/TokenService.cs` | `app/(auth)/`, `lib/auth.tsx`, `lib/api.ts`, `app/(app)/profile/` |
| Lejet sipas rolit | `Security/Permissions.cs`, `Security/RolePermissions.cs` | `lib/permissions.ts` |
| Përdoruesit | `UsersController`, `UserService` | `app/(app)/admin/users/` |
| Ekipet | `TeamsController`, `TeamService` | `app/(app)/admin/teams/` |
| Kategoritë | `CategoriesController`, `CategoryService` | `app/(app)/admin/categories/` |
| Afatet SLA | `SlaPoliciesController`, `SlaPolicyService`, `Entities/SlaPolicy.cs` | `app/(app)/admin/sla/`, `components/tickets/SlaTimer.tsx` |
| Tiketat (lista, krijimi, detajet) | `TicketsController`, `TicketService` | `app/(app)/tickets/` |
| Kush e sheh një tiketë | `Services/TicketAccess.cs` | |
| Kush e ndryshon statusin | `Services/TicketPermissions.cs` | `components/tickets/TicketActions.tsx` |
| Statuset e lejuara | `Entities/TicketWorkflow.cs` | `lib/workflow.ts` |
| Komentet dhe shënimet e brendshme | `CommentsController`, `CommentService` | `components/tickets/CommentThread.tsx` |
| File (upload, download) | `AttachmentsController`, `AttachmentService`, `Services/FileStorage.cs` | `components/tickets/AttachmentList.tsx` |
| Historia e ndryshimeve | `ActivityController`, `ActivityService`, `Entities/ActivityLog.cs` | `components/tickets/ActivityTimeline.tsx`, `app/(app)/admin/activity/` |
| Njoftimet | `NotificationsController`, `NotificationService` | `components/layout/NotificationBell.tsx`, `app/(app)/notifications/` |
| Email-at | `Services/EmailSender.cs`, `Jobs/EmailOutboxJob.cs` | |
| Eskalimi dhe mbyllja automatike | `Services/SlaMonitorService.cs`, `Jobs/SlaMonitorJob.cs`, `Jobs/AutoCloseJob.cs` | |
| Dashboard | `DashboardController`, `DashboardService` | `app/(app)/dashboard/`, `components/dashboard/` |
| Udhëzimi për përdoruesit e rinj | | `lib/guide.ts` (të gjitha tekstet), `components/guide/`, `app/(app)/help/` |
| Tabelat e databazës | `Data/AppDbContext.cs`, `Data/Migrations/` | |
| Demo data (8 përdorues, 40 tiketa) | `Data/DevDataSeeder.cs` | Butonat demo te `app/(auth)/login/` |
| Gabimet → 400/401/403/404/409 | `Common/AppException.cs`, `Common/GlobalExceptionHandler.cs` | `lib/api.ts` (`ApiError`) |
| Validimi i input-it | Atributet te `Dtos/` (p.sh. `[Required, MaxLength(200)]`) | |

Emrat e backend-it janë brenda `backend/TeamDesk.Api/`, kurse ato të frontend-it brenda `frontend/src/`.
