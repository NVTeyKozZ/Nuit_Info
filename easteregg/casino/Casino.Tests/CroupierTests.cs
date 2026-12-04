using Casino.Server.IA;
using Casino.Server.Jeux;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace Casino.Tests;

/// <summary>Le croupier sans modèle de langage : il doit rester jouable, avec de simples mots-clés.</summary>
public class CroupierTests
{
    private static Croupier SansModele() => new(
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Casino:Modele"] = "modele-absent.gguf" })
            .Build(),
        new Dossier(), NullLogger<Croupier>.Instance);

    [Theory]
    [InlineData("on tente la ROULETTE ?", "roulette")]
    [InlineData("les rouleaux, vite", "machine")]
    [InlineData("une carte plus haute", "cartes")]
    [InlineData("je bluffe, un duel", "duel")]
    [InlineData("montre-moi un faux article", "menteur")]
    [InlineData("parle-moi de l'AGI", "menteur")]
    public async Task Un_jeu_cite_est_lance(string message, string jeu)
    {
        using var croupier = SansModele();

        var reponse = await croupier.RepondreAsync(message, null);

        Assert.Equal(jeu, reponse.JeuLance);
        Assert.Contains(Catalogue.Trouver(jeu)!.Nom, reponse.Texte);
        Assert.False(reponse.ParModele);
    }

    [Theory]
    [InlineData("bonjour")]
    [InlineData("une fragile histoire")] // « agi » au milieu d'un mot ne compte pas
    [InlineData("   ")]
    public async Task Sans_jeu_cite_le_croupier_propose(string message)
    {
        using var croupier = SansModele();

        var reponse = await croupier.RepondreAsync(message, null);

        Assert.Null(reponse.JeuLance);
        Assert.StartsWith("Je peux lancer", reponse.Texte);
    }

    [Fact]
    public async Task Un_message_trop_long_est_coupe()
    {
        using var croupier = SansModele();

        // Le jeu n'est cité qu'après la limite de 300 caractères : il est ignoré.
        var reponse = await croupier.RepondreAsync(new string('a', 400) + " roulette", null);

        Assert.False(croupier.ModeleDisponible);
        Assert.Null(reponse.JeuLance);
    }
}

/// <summary>Un faux environnement web, avec un dossier de travail au choix.</summary>
internal sealed class Dossier(string? racine = null) : IWebHostEnvironment
{
    public string ContentRootPath { get; set; } = racine ?? AppContext.BaseDirectory;
    public string WebRootPath { get; set; } = racine ?? AppContext.BaseDirectory;
    public string ApplicationName { get; set; } = "Casino.Tests";
    public string EnvironmentName { get; set; } = "Test";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
