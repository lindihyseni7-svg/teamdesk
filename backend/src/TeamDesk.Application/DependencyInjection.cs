using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TeamDesk.Application.Activity;
using TeamDesk.Application.Attachments;
using TeamDesk.Application.Auth;
using TeamDesk.Application.Categories;
using TeamDesk.Application.Comments;
using TeamDesk.Application.Dashboard;
using TeamDesk.Application.Notifications;
using TeamDesk.Application.Sla;
using TeamDesk.Application.SlaPolicies;
using TeamDesk.Application.Teams;
using TeamDesk.Application.Tickets;
using TeamDesk.Application.Users;

namespace TeamDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISlaPolicyService, SlaPolicyService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<TicketAccess>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<ISlaMonitorService, SlaMonitorService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
