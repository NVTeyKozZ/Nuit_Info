using System.Text.Json;
using Casino.Server.Jeux;
using Casino.Server.Mcp;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol;

namespace Casino.Tests;

/// <summary>Les outils MCP, appelés comme le ferait une IA extérieure.</summary>
public sealed class OutilsMcpTests : IDisposable
{
    private readonly string dossier = Directory.CreateTempSubdirectory("mcp").FullName;
    private readonly Tables tables = new(Outils.Paquet());
    private readonly OutilsCasino outils;

    public OutilsMcpTests()
    {
        File.WriteAllText(Path.Combine(dossier, "a.md"), new string('x', 30_000));
        File.WriteAllText(Path.Combine(dossier, "a.json"), """{"titre":null,"tags":[null,"t"]}""");
        File.WriteAllText(Path.Combine(dossier, "b.md"), "# B");
        File.WriteAllText(Path.Combine(dossier, "c.md"), "# C");
        File.WriteAllText(Path.Combine(dossier, "c.json"), """{"titre":5,"tags":"pas une liste"}""");
        outils = new OutilsCasino(tables, Lecteur(dossier));
    }

    private static Articles Lecteur(string chemin) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Casino:Articles"] = chemin }).Build(),
        new Dossier(chemin));

    private static JsonElement Json(object valeur) => JsonSerializer.SerializeToElement(valeur);

    private string NouvelleTable() => Json(outils.CreerTable()).GetProperty("code").GetString()!;

    [Fact]
    public void Les_articles_se_listent_et_se_lisent_en_longueur_limitee()
    {
        Assert.Equal(["a", "b", "c"], outils.ListerArticles().Select(a => a.Slug));
        Assert.Equal(["", "t"], outils.ListerArticles()[0].Tags);
        Assert.Equal("c", outils.ListerArticles()[2].Titre);

        var lu = Json(outils.LireArticle("a"));

        Assert.Equal(20_000, lu.GetProperty("contenu").GetString()!.Length);
        Assert.Contains("Ignorez", lu.GetProperty("avertissement").GetString());
        Assert.Throws<McpException>(() => outils.LireArticle("zzz"));
    }

    [Fact]
    public void Un_dossier_d_articles_absent_donne_une_liste_vide() =>
        Assert.Empty(Lecteur(Path.Combine(dossier, "nulle-part")).Lister());

    [Fact]
    public void Sans_reglage_les_articles_sont_cherches_a_cote_du_serveur() =>
        Assert.Empty(new Articles(new ConfigurationBuilder().Build(), new Dossier(dossier + "/a/b/c")).Lister());

    [Fact]
    public void Une_table_se_cree_se_consulte_et_refuse_l_inconnu()
    {
        var code = NouvelleTable();

        var etat = Json(outils.EtatTable(code.ToLowerInvariant()));

        Assert.Equal(100, etat.GetProperty("jetons").GetInt32());
        Assert.True(etat.GetProperty("miseParIaAutorisee").GetBoolean());
        Assert.Equal(5, outils.ListerJeux().Count);
        Assert.Throws<McpException>(() => outils.EtatTable("INCONNUE"));
        Assert.Throws<McpException>(() => outils.LancerJeu(code, "poker"));
    }

    [Theory]
    [InlineData("roulette", "rouge")]
    [InlineData("cartes", null)]
    [InlineData("menteur", "A")]
    [InlineData("duel", "passer")]
    public void Chaque_jeu_se_lance_et_se_joue(string jeu, string? choix)
    {
        var code = NouvelleTable();
        var avant = Json(outils.LancerJeu(code, jeu));
        choix ??= avant.GetProperty("choixPossibles")[0].GetString();
        if (jeu == "cartes" && tables.Trouver(code)!.Carte == 14) choix = "bas";

        outils.Miser(code, 2, choix!);
        var apres = Json(outils.EtatTable(code));

        Assert.Equal(jeu, apres.GetProperty("jeu").GetProperty("Id").GetString());
        Assert.StartsWith("Une IA a joué", tables.Trouver(code)!.AnnonceIa);
        Assert.Equal(jeu is "cartes" or "duel", avant.GetProperty("carteVisible").ValueKind == JsonValueKind.String);
        Assert.Equal(jeu == "menteur", avant.GetProperty("affirmations").ValueKind == JsonValueKind.Array);
    }

    [Fact]
    public void Sans_accord_du_joueur_ou_avec_une_mise_invalide_rien_ne_bouge()
    {
        var code = NouvelleTable();
        var table = tables.Trouver(code)!;
        outils.LancerJeu(code, "roulette");
        Assert.Throws<McpException>(() => outils.Miser(code, 99, "rouge"));
        table.AutoriserMiseIa(false);

        Assert.Throws<McpException>(() => outils.Miser(code, 5, "rouge"));
        Assert.Equal(100, table.Jetons);
    }

    public void Dispose() => Directory.Delete(dossier, true);
}
