using Casino.Server.Jeux;

namespace Casino.Tests;

public class DuelTests
{
    // Le tirage donne d'abord la carte du joueur, puis celle de l'IA ; le hasard est neutralisé.
    private static DuelBluff Main(int joueur, int ia)
    {
        var duel = new DuelBluff(Outils.Cartes(joueur, ia), new OpposantIA(() => 0.5));
        duel.Distribuer();
        return duel;
    }

    [Fact]
    public void IaFaibleSeCoucheFaceAUneMise() => Assert.Equal(DuelBluff.Entree, Main(14, 2).Jouer("miser")!.Value.Net);

    [Fact]
    public void IaForteSuitEtGagne() => Assert.Equal(-DuelBluff.Enjeu, Main(2, 14).Jouer("miser")!.Value.Net);

    [Fact]
    public void SeCoucherCouteLEntree()
    {
        var duel = Main(3, 14);

        Assert.Null(duel.Jouer("passer"));
        Assert.Equal(PhaseDuel.Reponse, duel.Phase);
        Assert.Equal(-DuelBluff.Entree, duel.Jouer("coucher")!.Value.Net);
    }

    [Fact]
    public void SuivreRevelleLesDeuxCartes()
    {
        var duel = Main(3, 14);
        duel.Jouer("passer");

        var fin = duel.Jouer("suivre")!.Value;

        Assert.Equal([3, 14], fin.Cartes);
        Assert.Equal(-DuelBluff.Enjeu, fin.Net);
        Assert.Equal(["distribuer"], duel.Choix);
    }

    [Fact]
    public void ChoixHorsPhaseRefuse() => Assert.Throws<ArgumentException>(() => Main(5, 5).Jouer("suivre"));

    [Fact]
    public void IaSuitDavantageUnJoueurQuiBluffe()
    {
        var bluffeur = new OpposantIA(() => 0.5);
        var prudent = new OpposantIA(() => 0.5);
        for (var i = 0; i < 30; i++)
        {
            bluffeur.ObserverOuverture(3, true);
            prudent.ObserverOuverture(3, false);
        }

        Assert.True(bluffeur.Repondre(7).Chances > prudent.Repondre(7).Chances);
    }

    [Fact]
    public void MainEnCoursConserveeQuandOnChangeDeJeu()
    {
        var table = Outils.Table();
        table.Lancer("duel");
        var carte = table.Duel.CarteJoueur;
        table.Lancer("roulette");
        table.Lancer("duel");

        Assert.Equal(carte, table.Duel.CarteJoueur);
    }

    [Fact]
    public void JetonsPassentDunJoueurALAutre()
    {
        var table = Outils.Table();
        table.Lancer("duel");
        for (var i = 0; i < 6; i++) table.Miser(0, table.ChoixPossibles[0]);

        Assert.Equal(2 * Table.JetonsDeDepart, table.Jetons + table.JetonsIa);
    }
}
