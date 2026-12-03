using System.Text.Json;

namespace Casino.Server.Jeux;

public record CarteAffirmation(string Theme, bool Vrai, string Texte, string Explication);

public record Paquet(string Sujet, CarteAffirmation[] Cartes)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Paquet Charger(string chemin)
    {
        var paquet = JsonSerializer.Deserialize<Paquet>(File.ReadAllText(chemin), Options)
            ?? throw new InvalidDataException($"Paquet vide : {chemin}");
        if (paquet.Cartes.Count(c => !c.Vrai) < 1 || paquet.Cartes.Where(c => c.Vrai).Select(c => c.Theme).Distinct().Count() < 3)
            throw new InvalidDataException("Il faut au moins un bluff et des cartes vraies sur trois thèmes différents.");
        return paquet;
    }
}

/// <summary>
/// Le croupier menteur : trois affirmations, une seule fausse. L'adversaire choisit le bluff d'après vos
/// erreurs, le place là où vous regardez le moins, et donne un conseil qui peut être un piège.
/// Les cartes sont écrites à l'avance : aucun fait n'est inventé en direct.
/// </summary>
public class CroupierMenteur(Paquet paquet, Func<double>? hasard = null)
{
    public static readonly string[] Lettres = ["A", "B", "C"];

    private readonly Func<double> hasard = hasard ?? Random.Shared.NextDouble;
    private readonly Dictionary<string, int> erreurs = [];
    private readonly Queue<int> accusations = new();
    private readonly Queue<CarteAffirmation> recentes = new();
    private readonly Queue<bool> conseilsSuivis = new();

    public CarteAffirmation[] Main { get; private set; } = [];
    public int Bluff { get; private set; }
    public int Conseil { get; private set; }
    public bool Terminee { get; private set; } = true;
    public string Sujet => paquet.Sujet;

    public string Parole => $"À votre place, je me méfierais de la carte {Lettres[Conseil]}… ou pas.";

    /// <summary>Part des derniers conseils suivis. Au hasard, on suit une fois sur trois : c'est l'a priori.</summary>
    public double Confiance => (conseilsSuivis.Count(suivi => suivi) + 1.0) / (conseilsSuivis.Count + 3.0);

    public void Distribuer()
    {
        var mensonge = Choisir(paquet.Cartes.Where(c => !c.Vrai), c => 1 + 2 * erreurs.GetValueOrDefault(c.Theme));
        var vraies = new List<CarteAffirmation>();
        while (vraies.Count < 2)
        {
            // Thèmes tous différents : sinon deux cartes qui se contredisent désigneraient le bluff.
            vraies.Add(Choisir(paquet.Cartes.Where(c => c.Vrai && c.Theme != mensonge.Theme && vraies.All(v => v.Theme != c.Theme)), _ => 1));
        }

        // Le bluff va de préférence à la place que vous accusez le moins, sans que ce soit certain.
        // Seules les 8 dernières accusations comptent, pour qu'aucune place ne devienne jamais sûre.
        Bluff = Tirer([.. Enumerable.Range(0, 3).Select(i => 1.0 / (1 + accusations.Count(a => a == i) * 0.2))]);
        var main = vraies.ToList();
        main.Insert(Bluff, mensonge);
        Main = [.. main];

        // Neutre au départ (le conseil désigne le bluff une fois sur trois). Si vous le suivez, il devient
        // un piège ; si vous le fuyez, il dit plus souvent la vérité.
        var ditVrai = hasard() < Math.Clamp(2.0 / 3 - Confiance, 0.1, 0.57);
        Conseil = ditVrai ? Bluff : (Bluff + (hasard() < 0.5 ? 1 : 2)) % 3;
        Terminee = false;
    }

    /// <summary>Le joueur accuse une carte. Retourne vrai s'il a trouvé le bluff.</summary>
    public bool Accuser(int position)
    {
        if (Terminee) throw new InvalidOperationException("La manche est terminée.");
        accusations.Enqueue(position);
        if (accusations.Count > 8) accusations.Dequeue();
        conseilsSuivis.Enqueue(position == Conseil);
        if (conseilsSuivis.Count > 8) conseilsSuivis.Dequeue();
        var trouve = position == Bluff;
        var theme = Main[Bluff].Theme;
        erreurs[theme] = trouve ? Math.Max(0, erreurs.GetValueOrDefault(theme) - 1) : erreurs.GetValueOrDefault(theme) + 1;
        foreach (var c in Main) recentes.Enqueue(c);
        while (recentes.Count > paquet.Cartes.Length / 3) recentes.Dequeue();
        Terminee = true;
        return trouve;
    }

    private CarteAffirmation Choisir(IEnumerable<CarteAffirmation> candidates, Func<CarteAffirmation, double> poids)
    {
        var liste = candidates.ToArray();
        // Les cartes vues récemment reviennent beaucoup moins.
        return liste[Tirer([.. liste.Select(c => poids(c) * (recentes.Contains(c) ? 0.1 : 1))])];
    }

    private int Tirer(double[] poids)
    {
        var reste = hasard() * poids.Sum();
        for (var i = 0; i < poids.Length; i++)
            if ((reste -= poids[i]) < 0) return i;
        return poids.Length - 1;
    }
}
