using Casino.Server.IA;

namespace Casino.Tests;

public class DemandeDeMiseTests
{
    [Theory]
    [InlineData("mise 5 sur rouge", 5, "roulette", "rouge")]
    [InlineData("Je mise 12 jetons sur le noir.", 12, "roulette", "noir")]
    [InlineData("parie 3 sur haut", 3, "cartes", "haut")]
    [InlineData("mise 2 sur la machine", 2, "machine", "lancer")]
    public void OrdreComplet(string message, int montant, string jeu, string choix) =>
        Assert.Equal(new Mise(montant, jeu, choix), DemandeDeMise.Lire(message));

    [Theory]
    [InlineData("ne mise pas 5 sur noir")]
    [InlineData("tu mises 5 sur rouge ?")]
    [InlineData("quelles chances si je mise 5 sur rouge")]
    [InlineData("je veux jouer à la roulette")]
    public void QuestionOuRefusNeMisePas(string message) => Assert.Null(DemandeDeMise.Lire(message));

    [Fact]
    public void MontantAbsentResteInconnu() => Assert.Null(DemandeDeMise.Lire("mise sur noir")!.Montant);

    [Fact]
    public void DeuxChoixRestentAmbigus() => Assert.Null(DemandeDeMise.Lire("mise 5 sur rouge ou noir")!.Choix);
}
