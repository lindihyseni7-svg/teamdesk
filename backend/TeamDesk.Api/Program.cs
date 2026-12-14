// The start of the API. Read it top to bottom:
//   1. settings and services   2. login and permissions   3. the request pipeline

using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;

// ── 1. Settings and services ───────────────────────────────────────────────

// Database: PostgreSQL, with snake_case table and column names (ticket_id, created_at).
services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(config.GetConnectionString("Default"))
    .UseSnakeCaseNamingConvention());

// Settings from appsettings.json, e.g. "Jwt": { ... } → JwtOptions.
services.Configure<AppOptions>(config.GetSection("App"));
services.Configure<EmailOptions>(config.GetSection("Email"));
services.Configure<StorageOptions>(config.GetSection("Storage"));
services.AddOptions<JwtOptions>()
    .Bind(config.GetSection("Jwt"))
    .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.")
    .ValidateOnStart();

// Helpers
services.AddHttpContextAccessor();
services.AddScoped<ICurrentUser, CurrentUser>();
services.AddSingleton<IClock, SystemClock>();
services.AddSingleton<PasswordHasher>();
services.AddScoped<TokenService>();
services.AddSingleton<FileStorage>();
services.AddScoped<EmailSender>();
services.AddScoped<DevDataSeeder>();

// Business logic: one service per feature (Services folder).
services.AddScoped<AuthService>();
services.AddScoped<UserService>();
services.AddScoped<TeamService>();
services.AddScoped<CategoryService>();
services.AddScoped<SlaPolicyService>();
services.AddScoped<TicketAccess>();
services.AddScoped<TicketService>();
services.AddScoped<CommentService>();
services.AddScoped<AttachmentService>();
services.AddScoped<ActivityService>();
services.AddScoped<NotificationService>();
services.AddScoped<SlaMonitorService>();
services.AddScoped<DashboardService>();

// Background jobs (Jobs folder). The integration tests turn them off with "Jobs:Enabled": false.
if (config.GetValue("Jobs:Enabled", true))
{
    services.AddHostedService<EmailOutboxJob>();
    services.AddHostedService<SlaMonitorJob>();
    services.AddHostedService<AutoCloseJob>();
}

// Controllers. Enums go to JSON as text ("InProgress") instead of numbers.
services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Errors become ProblemDetails JSON (see Common/GlobalExceptionHandler.cs).
services.AddProblemDetails();
services.AddExceptionHandler<GlobalExceptionHandler>();

services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

// ── 2. Login and permissions ───────────────────────────────────────────────

// Every request with "Authorization: Bearer <token>" gets its JWT checked.
var jwt = config.GetSection("Jwt").Get<JwtOptions>()!;
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep the short claim names: "sub", "role"
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// One rule per permission: [HasPermission("tickets.assign")] passes only
// if the user's role has that permission (Security/RolePermissions.cs).
services.AddAuthorization(options =>
{
    foreach (var permission in Permissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireAssertion(context =>
            Enum.TryParse<UserRole>(context.User.FindFirst("role")?.Value, out var role)
            && RolePermissions.Has(role, permission)));
    }
});

// Login and register: max 5 tries per minute per IP address (the tests raise the limit).
var authLimit = config.GetValue("RateLimiting:AuthPermitLimit", 5);
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authLimit, Window = TimeSpan.FromMinutes(1) }));
});

// ── 3. The request pipeline (the order matters) ────────────────────────────

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // Swagger UI: http://localhost:5080/swagger
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "TeamDesk API"));
}

// Create the tables and add demo data (in development, and in Docker).
if (app.Environment.IsDevelopment() || config.GetValue<bool>("Database:SetupOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Lets the integration tests start the API with WebApplicationFactory<Program>.
public partial class Program;
