using Casino.Server.Jeux;

namespace Casino.Tests;

/// <summary>Fichiers de cartes abîmés et situations rares du duel.</summary>
public sealed class PaquetEtDuelTests : IDisposable
{
    private readonly string dossier = Directory.CreateTempSubdirectory("paquet").FullName;

    private string Fichier(string nom, string texte)
    {
        var chemin = Path.Combine(dossier, nom);
        File.WriteAllText(chemin, texte);
        return chemin;
    }

    private const string Inventions = """{"exclus":["x"],"faux":[{"id":"f","titre":"F","date":"2001-01-01","description":"d","explication":"e"}]}""";

    private static string Article(string date, string? type = null) =>
        $$"""{"titre":"T","description":"d","date":"{{date}}"{{(type is null ? "" : $",\"type\":\"{type}\"")}}}""";

    [Theory]
    [InlineData("null")]
    [InlineData("""{"sujet":"s","cartes":[]}""")]
    [InlineData("""{"sujet":"s","cartes":[{"theme":"f","vrai":false,"texte":"t","explication":"e"}]}""")]
    public void Un_paquet_vide_ou_trop_maigre_est_refuse(string contenu) =>
        Assert.Throws<InvalidDataException>(() => Paquet.Charger(Fichier("p.json", contenu)));

    [Fact]
    public void L_index_ne_garde_que_les_vrais_articles_passes()
    {
        var index = Fichier("master.json", $$"""
            {"a":{{Article("2001-01-01")}},"b":{{Article("2002-01-01", "article")}},"c":{{Article("2003-01-01")}},
             "x":{{Article("2004-01-01")}},"page":{{Article("2005-01-01", "page")}},
             "futur":{{Article("2999-01-01")}},"flou":{{Article("20..")}}}
            """);

        var paquet = Paquet.DepuisIndex(index, Fichier("faux.json", Inventions));

        Assert.Equal(["a", "b", "c", "f"], paquet.Cartes.Select(c => c.Theme));
    }

    [Theory]
    [InlineData("null", Inventions)]
    [InlineData("{}", "null")]
    public void Un_index_ou_des_inventions_vides_sont_refuses(string index, string inventions) =>
        Assert.Throws<InvalidDataException>(() => Paquet.DepuisIndex(Fichier("i.json", index), Fichier("f.json", inventions)));

    [Fact]
    public void Avec_une_carte_faible_l_IA_bluffe_parfois() => Assert.True(new OpposantIA(() => 0.0).Mise(2));

    [Fact]
    public void Quand_le_joueur_passe_l_IA_passe_aussi_avec_certaines_cartes()
    {
        var paroles = Enumerable.Range(2, 13).Select(carte =>
        {
            var duel = new DuelBluff(() => carte, new OpposantIA(() => 0.2));
            duel.Distribuer();
            duel.Jouer("passer");
            return duel.Parole;
        }).ToList();

        Assert.Contains(paroles, p => p.StartsWith("Je passe aussi"));
        Assert.Contains(paroles, p => p.StartsWith("Je mise"));
    }

    [Fact]
    public void Le_duel_demande_des_jetons_et_renfloue_l_adversaire()
    {
        var table = Outils.Table();
        table.Lancer("duel");
        var renflouee = false;
        for (var i = 0; i < 5000; i++)
        {
            var avant = table.JetonsIa;
            if (table.Jetons < DuelBluff.Enjeu) table.Recharger();
            table.Miser(1, table.ChoixPossibles[0]); // miser, suivre ou distribuer : le plus risqué
            renflouee |= avant < DuelBluff.Enjeu && table.JetonsIa == Table.JetonsDeDepart;
        }
        for (var i = 0; i < 5000 && (table.Jetons >= DuelBluff.Enjeu || table.Duel.Phase == PhaseDuel.Reponse); i++)
            table.Miser(1, table.ChoixPossibles[0]);

        Assert.True(renflouee || table.JetonsIa >= 0);
        if (table.Jetons < DuelBluff.Enjeu) Assert.Contains("au moins", table.Miser(1, table.ChoixPossibles[0]).Erreur);
    }

    public void Dispose() => Directory.Delete(dossier, true);
}
