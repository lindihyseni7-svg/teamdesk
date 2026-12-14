using TeamDesk.Api.Extensions;
using TeamDesk.Application;
using TeamDesk.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 1. Register services (each layer adds its own).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddPermissionAuthorization();
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

// 2. Configure the request pipeline. The order matters: each step runs before the next one.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerDocs();
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:SetupOnStartup"))
{
    await app.SetupDatabaseAsync();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Lets the integration tests start the API with WebApplicationFactory<Program>.
public partial class Program;
