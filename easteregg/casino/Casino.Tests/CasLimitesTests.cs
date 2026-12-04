using System.Net;
using Casino.Server;
using Casino.Server.Jeux;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Casino.Tests;

/// <summary>Les recoins des règles : refus, bornes et recharges.</summary>
public class CasLimitesTests
{
    [Fact]
    public void Le_menteur_refuse_une_accusation_hors_manche_et_garde_son_sujet()
    {
        var menteur = new CroupierMenteur(Outils.Paquet(), () => 1.0);
        Assert.Equal("test", menteur.Sujet);
        Assert.Throws<InvalidOperationException>(() => menteur.Accuser(0));

        // Un « hasard » à sa borne haute choisit la dernière possibilité sans déborder.
        for (var manche = 0; manche < 12; manche++)
        {
            menteur.Distribuer();
            menteur.Accuser(manche % 3 == 0 ? menteur.Bluff : (menteur.Bluff + 1) % 3);
        }
        Assert.True(menteur.Terminee);
    }

    [Fact]
    public void Une_nouvelle_manche_se_distribue_sans_miser()
    {
        var table = Outils.Table();
        table.Lancer("menteur");
        table.Miser(1, "A");

        var (resultat, erreur) = table.Miser(0, "distribuer");

        Assert.Null(resultat);
        Assert.Null(erreur);
        Assert.False(table.Menteur.Terminee);
        Assert.Null(table.Dernier);
    }

    [Fact]
    public void Les_refus_sont_expliques()
    {
        var table = Outils.Table();
        Assert.Contains("Aucun jeu", table.Miser(1, "rouge").Erreur);
        Assert.False(table.Lancer(null));
        table.Lancer("roulette");
        Assert.Contains("Choix invalide", table.Miser(1, null).Erreur);
        Assert.Contains("entre 1 et", table.Miser(0, "rouge").Erreur);
        table.Quitter();
        Assert.Empty(table.ChoixPossibles);
        Assert.Equal(1, table.Minimum);
    }

    [Fact]
    public void La_recharge_ne_sert_qu_a_sec_et_previent_la_page()
    {
        var table = Outils.Table();
        var changements = 0;
        table.Lancer("roulette");
        table.Change += () => changements++;
        table.Recharger();
        Assert.Equal(0, changements);

        for (var i = 0; i < 2000 && table.Jetons > 0; i++) table.Miser(Math.Min(Table.MiseMax, table.Jetons), "vert");
        Assert.Contains("insuffisant", table.Miser(1, "rouge").Erreur);
        changements = 0;
        table.Recharger();

        Assert.Equal(Table.JetonsDeDepart, table.Jetons);
        Assert.Equal(1, changements);
    }

    [Fact]
    public void Beaucoup_de_parties_restent_coherentes()
    {
        var table = Outils.Table();
        foreach (var jeu in new[] { "roulette", "machine", "cartes", "menteur", "duel" })
        {
            table.Lancer(jeu);
            for (var i = 0; i < 600; i++)
            {
                table.Recharger();
                var choix = table.ChoixPossibles[i % table.ChoixPossibles.Count];
                var avant = table.Jetons;
                var (resultat, _) = table.Miser(1 + i % 3, choix);
                if (resultat is not null) Assert.Equal(avant + resultat.Net, table.Jetons);
                Assert.True(table.Jetons >= 0);
            }
        }
        Assert.Equal(10, table.Historique.Count);
        Assert.Equal(["2", "10", "Valet", "Dame", "Roi", "As"], new[] { 2, 10, 11, 12, 13, 14 }.Select(Table.NomCarte));
    }

    [Fact]
    public void Le_registre_oublie_la_plus_ancienne_table_quand_il_est_plein()
    {
        var tables = new Tables(Outils.Paquet());
        var premiere = tables.Creer();
        for (var i = 0; i < 500; i++) tables.Creer();

        Assert.Null(tables.Trouver(premiere.Code));
        Assert.Null(tables.Trouver(null));
    }

    private static JeuxGodot Godot(string? dossier) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Casino:Godot"] = dossier }).Build(),
        new Dossier());

    [Fact]
    public void Les_jeux_Godot_sont_facultatifs() => Assert.False(Godot(null).Disponible && !Directory.Exists(Godot(null).Dossier));

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.NotFound)]
    public async Task Les_jeux_Godot_ne_sont_servis_que_s_ils_sont_construits(bool construits, HttpStatusCode attendu)
    {
        var dossier = Directory.CreateTempSubdirectory("godot").FullName;
        if (construits) File.WriteAllText(Path.Combine(dossier, "index.html"), "<p>jeu</p>");
        using var serveur = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Casino:Godot", dossier);
            b.UseSetting("CASINO_INTEGRATION", "http://frise.test");
        });

        using var reponse = await serveur.CreateClient().GetAsync("/godot/index.html");

        Assert.Equal(attendu, reponse.StatusCode);
        Directory.Delete(dossier, true);
    }

    [Fact]
    public async Task En_production_le_serveur_redirige_vers_https_et_repond()
    {
        using var serveur = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Production"));
        var client = serveur.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        using var page = await client.GetAsync("/");
        using var erreur = await client.GetAsync("/Error");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Request ID", await erreur.Content.ReadAsStringAsync());
    }
}
