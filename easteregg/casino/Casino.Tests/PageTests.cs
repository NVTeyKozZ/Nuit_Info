using Bunit;
using Casino.Server;
using Casino.Server.Components.Pages;
using Casino.Server.IA;
using Casino.Server.Jeux;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace Casino.Tests;

/// <summary>La page du casino, jouée sans navigateur.</summary>
public class PageTests : BunitContext
{
    private readonly string godot = Directory.CreateTempSubdirectory("page").FullName;
    private readonly Tables tables = new(Outils.Paquet());

    private IRenderedComponent<Home> Ouvrir(bool avecGodot = false, bool interactif = true)
    {
        if (avecGodot) File.WriteAllText(Path.Combine(godot, "index.html"), "x");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Casino:Godot"] = godot,
            ["Casino:Modele"] = "modele-absent.gguf",
        }).Build();
        Services.AddSingleton(tables);
        Services.AddSingleton(new Croupier(config, new Dossier(), NullLogger<Croupier>.Instance));
        Services.AddSingleton(new JeuxGodot(config, new Dossier()));
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo(interactif ? "Server" : "Static", interactif));
        return Render<Home>();
    }

    private static Table TableDe(IRenderedComponent<Home> page, Tables tables) => tables.Trouver(page.Find("header code").TextContent)!;

    private static void Dire(IRenderedComponent<Home> page, string message)
    {
        page.Find("form input").Input(message);
        page.Find("form").Submit();
    }

    private static void Choisir(IRenderedComponent<Home> page, string jeu) => page.Find("select").Change(jeu);

    private static void Cliquer(IRenderedComponent<Home> page, string texte) =>
        page.FindAll("button").First(b => b.TextContent.Trim() == texte).Click();

    [Fact]
    public void Le_pre_rendu_ne_cree_pas_de_table()
    {
        var page = Ouvrir(interactif: false);

        Assert.True(page.Find("select").HasAttribute("disabled"));
        Assert.Equal("", page.Find("header code").TextContent);
        Choisir(page, "roulette");
        page.Find("input[type=checkbox]").Change(true);
        Dire(page, "bonjour");
        Assert.Single(page.FindAll(".discussion p"));
    }

    [Fact]
    public void On_discute_et_le_croupier_lance_un_jeu()
    {
        var page = Ouvrir();

        Dire(page, "   ");
        Dire(page, "bonjour");
        Dire(page, "la roulette");

        page.WaitForAssertion(() => Assert.Equal("Roulette", page.Find(".jeu h2").TextContent));
        Assert.Equal(5, page.FindAll(".discussion p").Count);
    }

    [Theory]
    [InlineData("mise 5 sur rouge", false, "sans votre accord")]
    [InlineData("mise sur rouge", true, "Précisez")]
    [InlineData("mise 5", true, "Précisez")]
    [InlineData("mise 99 sur rouge", true, "entre 1 et 25")]
    [InlineData("mise 5 sur rouge", true, "J'ai misé 5")]
    public void Les_mises_dictees_demandent_un_accord_et_des_precisions(string message, bool accord, string attendu)
    {
        var page = Ouvrir();
        if (accord) page.Find("input[type=checkbox]").Change(true);

        Dire(page, message);
        Dire(page, "mise 1 sur noir");

        page.WaitForAssertion(() => Assert.Contains(attendu, page.Find(".discussion").TextContent), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Chaque_jeu_s_affiche_et_se_joue_aux_boutons()
    {
        var page = Ouvrir();

        Choisir(page, "roulette");
        page.Find("input[type=number]").Change("3");
        Cliquer(page, "rouge");
        Assert.Contains("La bille tombe", page.Find(".jeu").TextContent);

        Choisir(page, "cartes");
        Assert.Contains("Carte actuelle", page.Find(".jeu").TextContent);

        Choisir(page, "menteur");
        Assert.Equal(3, page.FindAll(".affirmations li").Count);
        Assert.Contains("Quelle carte ment", page.Find(".jeu").TextContent);
        Cliquer(page, "A");
        Assert.NotEmpty(page.FindAll("li.fausse"));
        Assert.Equal(2, page.FindAll("li.vraie").Count);

        Choisir(page, "duel");
        Assert.Contains("Jetons de l’IA", page.Find(".jeu").TextContent);
        Cliquer(page, "miser");
        Assert.Contains("Vous :", page.Find(".jeu").TextContent);

        Choisir(page, "");
        Assert.Empty(page.FindAll(".jeu"));
    }

    [Fact]
    public void Un_joueur_a_sec_peut_recharger_et_voit_les_annonces_de_l_IA()
    {
        var page = Ouvrir();
        var table = TableDe(page, tables);
        page.InvokeAsync(() =>
        {
            table.Lancer("roulette");
            for (var i = 0; i < 2000 && table.Jetons > 0; i++) table.Miser(Math.Min(Table.MiseMax, table.Jetons), "vert");
            table.Annoncer("Une IA est passée.");
        });
        page.WaitForAssertion(() => Assert.Contains("Une IA est passée", page.Markup));

        Cliquer(page, "Recharger mes jetons fictifs");

        page.WaitForAssertion(() => Assert.Equal(Table.JetonsDeDepart, table.Jetons));
    }

    [Fact]
    public void Les_jeux_Godot_recoivent_l_etat_de_la_table_une_fois_par_changement()
    {
        var page = Ouvrir(avecGodot: true);

        Assert.NotEmpty(page.FindAll("iframe#godot"));
        Choisir(page, "duel");
        Choisir(page, "roulette");
        Cliquer(page, "rouge");
        page.Render();

        Assert.Equal(4, JSInterop.Invocations["casino.envoyer"].Count);
        Assert.NotEmpty(page.FindAll("p.revele"));
    }

    [Fact]
    public void Avec_Godot_la_mise_dictee_attend_l_animation_et_une_deconnexion_est_toleree()
    {
        var page = Ouvrir(avecGodot: true);
        JSInterop.SetupVoid("casino.envoyer", _ => true).SetException(new JSDisconnectedException("parti"));
        page.Find("input[type=checkbox]").Change(true);

        Dire(page, "mise 2 sur la machine");

        page.WaitForAssertion(() => Assert.Contains("J'ai misé 2", page.Markup), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Quitter_la_page_interrompt_une_annonce_en_attente()
    {
        var page = Ouvrir(avecGodot: true);
        page.Find("input[type=checkbox]").Change(true);
        Dire(page, "mise 2 sur la machine");
        Dire(page, "bonjour"); // ignoré tant que le croupier n'a pas fini

        page.Instance.Dispose();
        await Task.Delay(100);

        Assert.DoesNotContain("J'ai misé", page.Markup);
    }

    [Fact]
    public void Les_pages_d_erreur_s_affichent()
    {
        Assert.Contains("Not Found", Render<NotFound>().Markup);
        Assert.DoesNotContain("Request ID", Render<Error>().Markup);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(godot)) Directory.Delete(godot, true);
    }
}
