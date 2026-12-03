using Casino.Server;
using Casino.Server.Components;
using Casino.Server.IA;
using Casino.Server.Jeux;
using Casino.Server.Mcp;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton(Paquet.Charger(Path.Combine(builder.Environment.ContentRootPath, "Paquets", "agi.json")));
builder.Services.AddSingleton<Tables>();
builder.Services.AddSingleton<Croupier>();
builder.Services.AddSingleton<Articles>();
builder.Services.AddSingleton<JeuxGodot>();
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<OutilsCasino>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("mcp", contexte => RateLimitPartition.GetFixedWindowLimiter(
        contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/mcp"),
    pages => pages.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

// Si CASINO_MCP_CLE est définie, le point d'accès MCP exige "Authorization: Bearer <clé>".
if (app.Configuration["CASINO_MCP_CLE"] is { Length: > 0 } cle)
{
    var attendu = Encoding.UTF8.GetBytes($"Bearer {cle}");
    app.UseWhen(c => c.Request.Path.StartsWithSegments("/mcp"), branche => branche.Use(async (contexte, suite) =>
    {
        var recu = Encoding.UTF8.GetBytes(contexte.Request.Headers.Authorization.ToString());
        if (CryptographicOperations.FixedTimeEquals(recu, attendu)) await suite(contexte);
        else contexte.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }));
}

app.UseRateLimiter();
app.UseAntiforgery();

app.UseJeuxGodot();
app.MapStaticAssets();
app.MapMcp("/mcp").RequireRateLimiting("mcp");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
