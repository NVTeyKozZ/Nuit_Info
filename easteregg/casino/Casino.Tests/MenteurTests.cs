using Casino.Server.Jeux;

namespace Casino.Tests;

public class MenteurTests
{
    [Fact]
    public void UneMainContientUnSeulBluffEtTroisThemes()
    {
        var croupier = new CroupierMenteur(Outils.Paquet(), new Random(1).NextDouble);
        for (var i = 0; i < 200; i++)
        {
            croupier.Distribuer();

            Assert.Equal(croupier.Main[croupier.Bluff], Assert.Single(croupier.Main, c => !c.Vrai));
            Assert.Equal(3, croupier.Main.Select(c => c.Theme).Distinct().Count());
            croupier.Accuser(i % 3);
        }
    }

    [Fact]
    public void OnNeRejouePasUneMancheTerminee()
    {
        var croupier = new CroupierMenteur(Outils.Paquet());
        croupier.Distribuer();
        croupier.Accuser(0);

        Assert.Throws<InvalidOperationException>(() => croupier.Accuser(0));
    }

    [Fact]
    public void SuivreLeConseilLeTransformeEnPiege()
    {
        var croupier = new CroupierMenteur(Outils.Paquet(), new Random(2).NextDouble);
        var pieges = 0;
        for (var i = 0; i < 500; i++)
        {
            croupier.Distribuer();
            if (croupier.Conseil != croupier.Bluff) pieges++;
            croupier.Accuser(croupier.Conseil);
        }

        Assert.InRange(pieges, 400, 500);
    }

    [Theory]
    [InlineData(true, 10)]
    [InlineData(false, -5)]
    public void TrouverLeBluffPaieDeuxPourUn(bool trouve, int net)
    {
        var table = Outils.Table();
        table.Lancer("menteur");
        var position = trouve ? table.Menteur.Bluff : (table.Menteur.Bluff + 1) % 3;

        Assert.Equal(net, table.Miser(5, CroupierMenteur.Lettres[position]).Resultat!.Net);
    }
}
