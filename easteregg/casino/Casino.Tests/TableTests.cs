using Casino.Server.Jeux;

namespace Casino.Tests;

public class TableTests
{
    [Fact]
    public void JeuInconnuRefuse() => Assert.False(Outils.Table().Lancer("poker"));

    [Fact]
    public void MiseSansJeuRefusee() => Assert.NotNull(Outils.Table().Miser(5, "rouge").Erreur);

    [Theory]
    [InlineData(0, "rouge")]
    [InlineData(-5, "rouge")]
    [InlineData(26, "rouge")]
    [InlineData(5, "bleu")]
    [InlineData(5, null)]
    public void MiseInvalideNeCouteRien(int mise, string? choix)
    {
        var table = Outils.Table();
        table.Lancer("roulette");

        Assert.NotNull(table.Miser(mise, choix).Erreur);
        Assert.Equal(Table.JetonsDeDepart, table.Jetons);
    }

    [Theory]
    [InlineData("roulette", "rouge")]
    [InlineData("machine", "lancer")]
    public void SoldeSuitLeResultat(string jeu, string choix)
    {
        var table = Outils.Table();
        table.Lancer(jeu);
        for (var i = 0; i < 50 && table.Jetons >= 1; i++)
        {
            var avant = table.Jetons;
            var resultat = table.Miser(1, choix).Resultat!;
            Assert.Equal(avant + resultat.Net, table.Jetons);
        }
    }

    [Fact]
    public void PlusHautOuPlusBasCompareLesCartes()
    {
        var table = Outils.Table();
        table.Lancer("cartes");
        for (var i = 0; i < 50 && table.Jetons >= 1; i++)
        {
            var choix = table.Carte < 8 ? "haut" : "bas";
            var resultat = table.Miser(1, choix).Resultat!;
            var gagne = choix == "haut" ? resultat.Tirage[1] > resultat.Tirage[0] : resultat.Tirage[1] < resultat.Tirage[0];
            Assert.Equal(gagne, resultat.Net >= 0);
            Assert.Equal(resultat.Tirage[1], table.Carte);
        }
    }

    [Fact]
    public void HistoriqueLimiteADix()
    {
        var table = Outils.Table();
        table.Lancer("machine");
        for (var i = 0; i < 15; i++) table.Miser(1, "lancer");

        Assert.Equal(10, table.Historique.Count);
    }

    [Fact]
    public void QuitterRevientAuMenu()
    {
        var table = Outils.Table();
        table.Lancer("roulette");
        table.Quitter();

        Assert.Null(table.JeuActif);
        Assert.Empty(table.ChoixPossibles);
    }

    [Fact]
    public void RechargeRefuseeTantQuIlResteDesJetons()
    {
        var table = Outils.Table();
        table.Lancer("roulette");
        table.Miser(5, "rouge");
        var solde = table.Jetons;
        table.Recharger();

        Assert.Equal(solde, table.Jetons);
    }

    [Fact]
    public void CodesDeTableUniquesEtInsensiblesALaCasse()
    {
        var tables = new Tables(Outils.Paquet());
        var premiere = tables.Creer();

        Assert.NotEqual(premiere.Code, tables.Creer().Code);
        Assert.Same(premiere, tables.Trouver($" {premiere.Code.ToLowerInvariant()} "));
        Assert.Null(tables.Trouver(null));
    }
}
