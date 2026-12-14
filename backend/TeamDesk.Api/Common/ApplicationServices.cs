using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace TeamDesk.Common;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(ApplicationServices).Assembly);

        services.AddScoped<AuthService>();
        services.AddScoped<SlaPolicyService>();
        services.AddScoped<UserService>();
        services.AddScoped<TeamService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<ActivityService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<TicketAccess>();
        services.AddScoped<TicketService>();
        services.AddScoped<CommentService>();
        services.AddScoped<AttachmentService>();
        services.AddScoped<SlaMonitorService>();
        services.AddScoped<DashboardService>();

        return services;
    }
}
