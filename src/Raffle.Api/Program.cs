using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Raffle.Api.Data;
using Raffle.Api.Endpoints;
using Raffle.Api.Realtime;
using Raffle.Api.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<RaffleDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Raffle")));
builder.Services.AddSignalR();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PinAttemptLimiter>();
builder.Services.AddScoped<PinEndpointFilter>();

// L2-027: bound every request body to 10 KB.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 10 * 1024);

var app = builder.Build();

// L2-023: unhandled exceptions become generic ProblemDetails responses.
app.UseExceptionHandler();

if (app.Configuration.GetValue("ApplyMigrationsOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<RaffleDbContext>().Database.Migrate();
}

app.UseDefaultFiles();
app.UseStaticFiles();

AttendeeEndpoints.Map(app);
PrizeEndpoints.Map(app);
DrawEndpoints.Map(app);
PinEndpoints.Map(app);

app.MapHub<EventHub>("/hub/events");

// L2-023: unknown API resources answer 404 as ProblemDetails.
app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));

// L2-001: client routes (/join, /admin, /draw) deep-link into the SPA.
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
