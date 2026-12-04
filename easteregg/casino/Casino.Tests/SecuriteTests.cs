using Casino.Server.Jeux;
using Casino.Server.Mcp;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using ModelContextProtocol;

namespace Casino.Tests;

public sealed class SecuriteTests : IDisposable
{
    private sealed class Hote(string racine) : IWebHostEnvironment
    {
        public string ContentRootPath { get; set; } = racine;
        public string WebRootPath { get; set; } = racine;
        public string ApplicationName { get; set; } = "test";
        public string EnvironmentName { get; set; } = "test";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    private readonly string dossier = Directory.CreateTempSubdirectory("casino").FullName;
    private readonly Tables tables = new(Outils.Paquet());
    private readonly OutilsCasino outils;
    private readonly Articles articles;

    public SecuriteTests()
    {
        Ecrire("2007-a.md", "# A");
        Ecrire("2007-a.json", """{"titre":"A","tags":["t"],"date":"2007-01-01"}""");
        Ecrire("casse.md", "# Cassé");
        Ecrire("casse.json", "{pas du json");
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Casino:Articles"] = dossier }).Build();
        articles = new Articles(config, new Hote(dossier));
        outils = new OutilsCasino(tables, articles);
    }

    private void Ecrire(string nom, string texte) => File.WriteAllText(Path.Combine(dossier, nom), texte);

    [Fact]
    public void ArticleLuParSonSlug() => Assert.Equal("A", articles.Lire("2007-a")!.Value.Article.Titre);

    [Fact]
    public void MetadonneesInvalidesToleres() => Assert.Equal("casse", articles.Lire("casse")!.Value.Article.Titre);

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("/etc/passwd")]
    [InlineData("2007-a.md")]
    public void AucunCheminLibre(string slug) => Assert.Throws<McpException>(() => outils.LireArticle(slug));

    [Fact]
    public void IaNeMisePasSansAccord()
    {
        var table = tables.Creer();
        table.Lancer("roulette");

        Assert.Throws<McpException>(() => outils.Miser(table.Code, 5, "rouge"));
        Assert.Equal(Table.JetonsDeDepart, table.Jetons);
    }

    [Fact]
    public void IaMiseAvecAccord()
    {
        var table = tables.Creer();
        table.AutoriserMiseIa(true);
        outils.LancerJeu(table.Code, "roulette");
        outils.Miser(table.Code, 5, "rouge");

        Assert.Single(table.Historique);
    }

    [Fact]
    public void TableOuJeuInconnuRefuse()
    {
        Assert.Throws<McpException>(() => outils.EtatTable("ABSENTE"));
        Assert.Throws<McpException>(() => outils.LancerJeu(tables.Creer().Code, "poker"));
    }

    [Fact]
    public void PaquetCreeDepuisLIndexEcarteLeFutur()
    {
        Ecrire("master.json", """
            {"a":{"titre":"A","date":"2001-01-01"},"b":{"titre":"B","date":"2002-01-01"},
             "c":{"titre":"C","date":"2003-01-01"},"futur":{"titre":"F","date":"2999-01-01"},
             "faux":{"titre":"Z","date":"2008-02-30"}}
            """);
        Ecrire("faux.json", """{"exclus":[],"faux":[{"id":"x","titre":"X","date":"2010-01-01","description":"d","explication":"e"}]}""");

        var paquet = Paquet.DepuisIndex(Path.Combine(dossier, "master.json"), Path.Combine(dossier, "faux.json"));

        Assert.Equal(["a", "b", "c", "x"], paquet.Cartes.Select(c => c.Theme));
    }

    public void Dispose() => Directory.Delete(dossier, true);
}
