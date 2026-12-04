using Casino.Server.IA;
using Casino.Server.Jeux;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Casino.Tests;

/// <summary>Un test qui n'a de sens qu'avec le vrai modèle (1 Go, hors Git) : il est « ignoré » sans lui.</summary>
public sealed class AvecModeleFactAttribute : FactAttribute
{
    public static string Chemin => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../models/qwen2.5-1.5b-instruct-q4_k_m.gguf"));

    public AvecModeleFactAttribute()
    {
        if (!File.Exists(Chemin)) Skip = "Modèle absent : " + Chemin;
    }
}

/// <summary>Le croupier avec modèle : ce qu'il fait de la réponse, et ses pannes.</summary>
public class CroupierModeleTests
{
    /// <summary>Un croupier dont le « modèle » répond ce que le test veut. Le fichier doit seulement exister.</summary>
    private sealed class Faux(Func<CancellationToken, Task<string>> modele, double attente = 20)
        : Croupier(Reglages(typeof(Faux).Assembly.Location, attente), new Dossier(), NullLogger<Croupier>.Instance)
    {
        protected override Task<string> InfererAsync(string message, Jeu? jeuActif, CancellationToken arret) => modele(arret);
    }

    private static IConfiguration Reglages(string modele, double attente = 20) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Casino:Modele"] = modele, ["Casino:AttenteSecondes"] = attente.ToString(System.Globalization.CultureInfo.InvariantCulture) })
        .Build();

    private static Faux Repond(string brut) => new(_ => Task.FromResult(brut));

    [Fact]
    public async Task Une_action_lancer_demarre_le_jeu_avec_une_annonce_du_serveur()
    {
        using var croupier = Repond("""{"action": "lancer:roulette", "reponse": "n'importe quoi"} reste""");

        var reponse = await croupier.RepondreAsync("on joue", null);

        Assert.Equal("roulette", reponse.JeuLance);
        Assert.StartsWith("C'est parti : Roulette", reponse.Texte);
        Assert.True(reponse.ParModele);
    }

    [Theory]
    [InlineData("discuter", "bonjour", null)]
    [InlineData("lancer:inconnu", "bonjour", null)]
    [InlineData("discuter", "je veux jouer à la roulette", "roulette")] // demande claire manquée par le modèle
    [InlineData("discuter", "la roulette", null)] // cité sans demander à jouer
    [InlineData("discuter", "je veux dormir", null)]
    public async Task Le_serveur_verifie_l_action(string action, string message, string? jeu)
    {
        using var croupier = Repond($$"""{"action": "{{action}}", "reponse": "ok"}""");

        var reponse = await croupier.RepondreAsync(message, Catalogue.Trouver("duel"));

        Assert.Equal(jeu, reponse.JeuLance);
        if (jeu is null) Assert.Equal("ok", reponse.Texte);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas du json")]
    [InlineData("{\"action\": ")]
    public async Task Une_reponse_illisible_fait_passer_aux_mots_cles(string brut)
    {
        using var croupier = Repond(brut);

        var reponse = await croupier.RepondreAsync("roulette", null);

        Assert.Equal("roulette", reponse.JeuLance);
        Assert.False(reponse.ParModele);
    }

    [Fact]
    public async Task Une_seule_generation_a_la_fois()
    {
        var porte = new TaskCompletionSource<string>();
        using var croupier = new Faux(_ => porte.Task, attente: 0.05);
        var premiere = croupier.RepondreAsync("bonjour", null);

        var seconde = await croupier.RepondreAsync("bonjour", null);
        porte.SetResult("""{"action": "discuter", "reponse": "enfin"}""");

        Assert.Contains("foule", seconde.Texte);
        Assert.Equal("enfin", (await premiere).Texte);
    }

    [Fact]
    public async Task Un_visiteur_qui_abandonne_annule_la_generation()
    {
        using var arret = new CancellationTokenSource();
        using var croupier = new Faux(async jeton => { await arret.CancelAsync(); jeton.ThrowIfCancellationRequested(); return ""; });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => croupier.RepondreAsync("bonjour", null, arret.Token));
    }

    [Fact]
    public async Task Un_fichier_de_modele_abime_n_arrete_pas_le_croupier()
    {
        var faux = Path.Combine(Directory.CreateTempSubdirectory("modele").FullName, "abime.gguf");
        File.WriteAllText(faux, "ceci n'est pas un modèle");
        using var croupier = new Croupier(Reglages(faux), new Dossier(), NullLogger<Croupier>.Instance);

        var reponse = await croupier.RepondreAsync("roulette", null);

        Assert.False(reponse.ParModele);
        File.Delete(faux);
    }

    [AvecModeleFact]
    public async Task Le_vrai_modele_repond_deux_fois_de_suite()
    {
        using var croupier = new Croupier(Reglages(AvecModeleFactAttribute.Chemin), new Dossier(), NullLogger<Croupier>.Instance);

        var premiere = await croupier.RepondreAsync("on fait tourner la bille ?", null);
        var seconde = await croupier.RepondreAsync("bonjour", Catalogue.Trouver("roulette"));

        Assert.True(premiere.ParModele);
        Assert.True(seconde.ParModele);
        Assert.NotEmpty(seconde.Texte);
    }
}
