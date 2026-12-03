using System.Text.Json;

namespace Casino.Server.Jeux;

public record Article(string Slug, string Titre, string Description, string[] Tags, string Date);

/// <summary>Lecture seule des articles du site statique.</summary>
public class Articles(IConfiguration config, IWebHostEnvironment env)
{
    private const int TailleMax = 20_000;

    private string Dossier => Path.GetFullPath(config["Casino:Articles"] ?? "../../../articles", env.ContentRootPath);

    public IReadOnlyList<Article> Lister() =>
        !Directory.Exists(Dossier) ? [] :
        Directory.EnumerateFiles(Dossier, "*.md").Order().Select(Decrire).ToArray();

    /// <summary>Le slug n'est jamais transformé en chemin : il est comparé à la liste des fichiers existants.</summary>
    public (Article Article, string Texte)? Lire(string slug)
    {
        var article = Lister().FirstOrDefault(a => a.Slug == slug);
        if (article is null) return null;
        var texte = File.ReadAllText(Path.Combine(Dossier, article.Slug + ".md"));
        return (article, texte.Length > TailleMax ? texte[..TailleMax] : texte);
    }

    private Article Decrire(string chemin)
    {
        var slug = Path.GetFileNameWithoutExtension(chemin);
        var meta = Path.ChangeExtension(chemin, ".json");
        if (File.Exists(meta))
        {
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(meta));
                var r = json.RootElement;
                string Champ(string nom) => r.TryGetProperty(nom, out var v) ? v.GetString() ?? "" : "";
                var tags = r.TryGetProperty("tags", out var t) ? t.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : [];
                return new(slug, Champ("titre"), Champ("description"), tags, Champ("date"));
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException) { }
        }
        return new(slug, slug, "", [], "");
    }
}
