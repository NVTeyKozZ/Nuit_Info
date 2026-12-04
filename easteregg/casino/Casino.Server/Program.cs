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
builder.Services.AddSingleton(services =>
{
    var racine = builder.Environment.ContentRootPath;
    var index = Path.GetFullPath(builder.Configuration["Casino:Index"] ?? "../../../public/resource/master.json", racine);
    try
    {
        return Paquet.DepuisIndex(index, Path.Combine(racine, "Paquets", "faux-articles.json"));
    }
    catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidDataException)
    {
        // Sans index lisible, le jeu continue avec le paquet de secours sur l'AGI.
        services.GetRequiredService<ILogger<Program>>().LogWarning(e, "Index du site inutilisable : paquet AGI utilisé.");
        return Paquet.Charger(Path.Combine(racine, "Paquets", "agi.json"));
    }
});
// La frise affiche le casino dans une carte : on n'autorise que son adresse à le faire, et le casino lui-même.
var sites = builder.Configuration["CASINO_INTEGRATION"] ?? "http://localhost:8000 http://127.0.0.1:8000";
// L'en-tête X-Frame-Options ne sait pas nommer un autre site : « frame-ancestors » le remplace.
builder.Services.AddAntiforgery(o => o.SuppressXFrameOptionsHeader = true);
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
    .AddInteractiveServerRenderMode(o => o.ContentSecurityFrameAncestorsPolicy = $"'self' {sites}");

app.Run();

// Rendu visible pour les tests d'intégration, qui démarrent le serveur complet.
public partial class Program;
