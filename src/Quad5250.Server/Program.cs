using Quad5250.Server.Hubs;
using Quad5250.Server.Logging;
using Quad5250.Server.Security;
using Quad5250.Server.Sessions;

var builder = WebApplication.CreateBuilder(args);

// Mirror logs to a file only when Logging:File:Path is set.
var logFilePath = builder.Configuration["Logging:File:Path"];
if (!string.IsNullOrEmpty(logFilePath))
{
    var resolved = Path.IsPathFullyQualified(logFilePath)
        ? logFilePath
        : Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, logFilePath));
    builder.Logging.AddProvider(new FileLoggerProvider(resolved));
}

var options = builder.Configuration.GetSection(ServerOptions.Section).Get<ServerOptions>() ?? new ServerOptions();
if (options.MaxSessions < 1)
    throw new InvalidOperationException("Quad5250:MaxSessions must be at least 1.");
var allowlist = new HostAllowlist(options.AllowedHosts);
var originPolicy = new OriginPolicy(options.AllowedOrigins);

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(allowlist);
builder.Services.AddSignalR();
builder.Services.AddSingleton<SessionRegistry>();

if (originPolicy.AllowedOrigins.Count > 0)
{
    builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
        .WithOrigins([.. originPolicy.AllowedOrigins])
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));
}

var app = builder.Build();

if (allowlist.IsEmpty)
{
    app.Logger.LogWarning(
        "Quad5250:AllowedHosts is empty, so every Connect will be refused. List the IBM i hosts this server may reach.");
}

// Refuse cross-origin pages before negotiation or the WebSocket upgrade.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/hubs")
        && !originPolicy.IsAllowed(context.Request.Headers.Origin, context.Request.Scheme, context.Request.Host.Value ?? ""))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

if (originPolicy.AllowedOrigins.Count > 0) app.UseCors();
app.MapHub<TerminalHub>("/hubs/terminal");

app.Run();
