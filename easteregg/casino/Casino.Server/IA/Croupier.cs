using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Casino.Server.Jeux;
using LLama;
using LLama.Common;
using LLama.Sampling;

namespace Casino.Server.IA;

public record Reponse(string Texte, string? JeuLance, bool ParModele);

/// <summary>
/// Le croupier : un modèle local (LLamaSharp). Une grammaire GBNF l'oblige à répondre en JSON
/// avec une action prise dans la liste fermée. Il peut lancer un jeu, jamais miser ni toucher aux jetons.
/// </summary>
public class Croupier(IConfiguration config, IWebHostEnvironment env, ILogger<Croupier> journal) : IDisposable
{
    private const int LongueurMax = 300;
    private readonly SemaphoreSlim unSeulALaFois = new(1, 1);
    private LLamaWeights? poids;
    private ModelParams? parametres;

    private string CheminModele => Path.GetFullPath(
        config["Casino:Modele"] ?? "../models/qwen2.5-1.5b-instruct-q4_k_m.gguf", env.ContentRootPath);

    public bool ModeleDisponible => File.Exists(CheminModele);

    public async Task<Reponse> RepondreAsync(string message, Jeu? jeuActif, CancellationToken arret = default)
    {
        message = message.Trim();
        if (message.Length > LongueurMax) message = message[..LongueurMax];
        if (!ModeleDisponible) return ParMotsCles(message);

        // Le CPU est limité : une génération à la fois, et on ne fait pas attendre indéfiniment.
        if (!await unSeulALaFois.WaitAsync(TimeSpan.FromSeconds(config.GetValue("Casino:AttenteSecondes", 20.0)), arret))
            return new("Il y a foule à ma table, réessayez dans un instant.", null, false);
        try
        {
            using var delai = CancellationTokenSource.CreateLinkedTokenSource(arret);
            delai.CancelAfter(TimeSpan.FromSeconds(60));
            return Interpreter(await InfererAsync(message, jeuActif, delai.Token), message);
        }
        catch (Exception e) when (!arret.IsCancellationRequested)
        {
            journal.LogError(e, "Le modèle n'a pas répondu");
            return ParMotsCles(message);
        }
        finally
        {
            unSeulALaFois.Release();
        }
    }

    private static readonly (string, string)[] Exemples =
    [
        ("Bonjour !", """{"action": "discuter", "reponse": "Bonjour et bienvenue ! Roulette, machine à sous, cartes ou duel contre moi ?"}"""),
        ("on fait tourner la bille ?", """{"action": "lancer:roulette", "reponse": "Faites vos jeux !"}"""),
        ("j'ai envie de tirer des cartes", """{"action": "lancer:cartes", "reponse": "Je bats le paquet."}"""),
        ("trouve-t-on de faux articles ? teste-moi", """{"action": "lancer:menteur", "reponse": "Voyons si vous repérez mes mensonges."}"""),
        ("je te défie", """{"action": "lancer:duel", "reponse": "Défi accepté."}"""),
        ("mets-moi les rouleaux", """{"action": "lancer:machine", "reponse": "Les rouleaux sont prêts."}"""),
        ("quelles sont mes chances au rouge ?", """{"action": "discuter", "reponse": "18 cases sur 37, soit environ 49 %. Le zéro avantage la maison."}"""),
    ];

    /// <summary>La réponse brute du modèle. Les tests la remplacent pour se passer du fichier d'un gigaoctet.</summary>
    protected virtual async Task<string> InfererAsync(string message, Jeu? jeuActif, CancellationToken arret)
    {
        if (poids is null)
        {
            parametres = new ModelParams(CheminModele) { ContextSize = 2048, GpuLayerCount = 0 };
            poids = await LLamaWeights.LoadFromFileAsync(parametres, arret);
        }

        var liste = string.Join("\n", Catalogue.Jeux.Select(j => $"- {j.Id} : {j.Nom}. {j.Description}"));
        var gabarit = new LLamaTemplate(poids) { AddAssistant = true };
        gabarit.Add("system",
            $$"""
            Tu es le croupier d'un casino pour rire, avec des jetons fictifs. Tu réponds en français, en une ou deux phrases courtes.
            Jeux disponibles :
            {{liste}}
            Jeu en cours : {{jeuActif?.Nom ?? "aucun"}}.
            Réponds en JSON {"action": ..., "reponse": ...}.
            Si le joueur demande à jouer à un jeu précis, action vaut "lancer:" suivi de son identifiant.
            Sinon action vaut "discuter" ; s'il veut jouer sans préciser, propose les jeux.
            """);
        // Quelques exemples : un petit modèle les suit bien mieux qu'une longue consigne.
        foreach (var (joueur, reponse) in Exemples)
        {
            gabarit.Add("user", joueur);
            gabarit.Add("assistant", reponse);
        }
        gabarit.Add("user", message);
        var invite = Encoding.UTF8.GetString(gabarit.Apply());

        var actions = string.Join(" | ", Catalogue.Jeux.Select(j => $"\"\\\"lancer:{j.Id}\\\"\"").Prepend("\"\\\"discuter\\\"\""));
        var grammaire = $$"""
            root ::= "{\"action\": " action ", \"reponse\": \"" texte "\"}"
            action ::= {{actions}}
            texte ::= car{1,240}
            car ::= [^"\\\x00-\x1F]
            """;

        var reglages = new InferenceParams
        {
            MaxTokens = 200,
            SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0.3f, Grammar = new Grammar(grammaire, "root") },
        };

        var sortie = new StringBuilder();
        var executeur = new StatelessExecutor(poids, parametres!);
        await foreach (var morceau in executeur.InferAsync(invite, reglages, arret))
            sortie.Append(morceau);

        return sortie.ToString();
    }

    private static Reponse Interpreter(string brut, string message)
    {
        var fin = brut.LastIndexOf('}');
        using var json = JsonDocument.Parse(brut[..(fin + 1)]);
        var action = json.RootElement.GetProperty("action").GetString()!;
        var texte = json.RootElement.GetProperty("reponse").GetString()!;
        var jeu = action.StartsWith("lancer:") ? Catalogue.Trouver(action["lancer:".Length..])?.Id : null;
        // Filet de sécurité : si le joueur demande clairement un jeu et que le modèle l'a manqué.
        jeu ??= DemandeExplicite(message);

        // Quand un jeu démarre, l'annonce est écrite par le serveur : elle ne peut pas contredire l'action.
        if (Catalogue.Trouver(jeu) is { } lance) texte = $"C'est parti : {lance.Nom}. {lance.Description}";
        return new(texte, jeu, true);
    }

    private static string? JeuCite(string m) =>
        m.Contains("menteur") || m.Contains("affirmation") || m.Contains("faux article") || Regex.IsMatch(m, @"\bagi\b") ? "menteur"
        : m.Contains("duel") || m.Contains("bluff") || m.Contains("contre toi") ? "duel"
        : m.Contains("roulette") ? "roulette"
        : m.Contains("machine") || m.Contains("rouleaux") ? "machine"
        : m.Contains("carte") || m.Contains("plus haut") ? "cartes"
        : null;

    private static string? DemandeExplicite(string message)
    {
        var m = message.ToLowerInvariant();
        string[] envies = ["jouer", "lance", "je veux", "je voudrais", "défie", "teste", "envie", "démarre", "ouvre"];
        return envies.Any(m.Contains) ? JeuCite(m) : null;
    }

    /// <summary>Mode de secours sans modèle.</summary>
    private static Reponse ParMotsCles(string message)
    {
        var id = JeuCite(message.ToLowerInvariant());
        return id is null
            ? new("Je peux lancer la roulette, la machine à sous, plus haut ou plus bas, ou un duel de bluff.", null, false)
            : new($"Très bien, voici : {Catalogue.Trouver(id)!.Nom}.", id, false);
    }

    public void Dispose()
    {
        poids?.Dispose();
        unSeulALaFois.Dispose();
    }
}
