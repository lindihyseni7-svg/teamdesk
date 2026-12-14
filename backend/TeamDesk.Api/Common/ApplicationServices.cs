using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace TeamDesk.Common;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(ApplicationServices).Assembly);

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
