using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Casino.Server;

/// <summary>La version web des jeux Godot, construite par CasinoGodot/construire.sh. Facultative.</summary>
public class JeuxGodot(IConfiguration config, IWebHostEnvironment env)
{
    public string Dossier { get; } = Path.GetFullPath(
        config["Casino:Godot"] ?? "../CasinoGodot/CasinoGodot.web/AppBundle", env.ContentRootPath);

    public bool Disponible => File.Exists(Path.Combine(Dossier, "index.html"));
}

public static class JeuxGodotExtensions
{
    public static void UseJeuxGodot(this WebApplication app)
    {
        var jeux = app.Services.GetRequiredService<JeuxGodot>();
        if (!jeux.Disponible)
        {
            app.Logger.LogWarning("Jeux Godot absents ({Dossier}) : affichage texte seulement.", jeux.Dossier);
            return;
        }

        var types = new FileExtensionContentTypeProvider();
        types.Mappings[".wasm"] = "application/wasm";
        types.Mappings[".pck"] = "application/octet-stream";
        types.Mappings[".dat"] = "application/octet-stream";
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(jeux.Dossier),
            RequestPath = "/godot",
            ContentTypeProvider = types,
            ServeUnknownFileTypes = true,
            OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache",
        });
    }
}
