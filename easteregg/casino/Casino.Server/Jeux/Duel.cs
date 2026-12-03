namespace Casino.Server.Jeux;

public enum PhaseDuel { Ouverture, Reponse, Fini }

/// <summary>
/// L'adversaire du duel de bluff. Il ne reçoit jamais la carte du joueur pendant une main :
/// seulement la sienne, et ce qu'il a appris des mains terminées (cartes alors révélées).
/// </summary>
public class OpposantIA(Func<double>? hasard = null)
{
    private const double Prudence = 3; // poids de l'a priori, en nombre de mains
    private readonly Func<double> hasard = hasard ?? Random.Shared.NextDouble;

    // Par tranche de carte du joueur : faible (2-6), moyenne (7-10), forte (11-14).
    private readonly int[] ouvertures = new int[3], mises = new int[3], defis = new int[3], abandons = new int[3];

    private static int Tranche(int carte) => carte <= 6 ? 0 : carte <= 10 ? 1 : 2;

    private double ProbaMise(int carte)
    {
        var t = Tranche(carte);
        return (mises[t] + Prudence * new[] { 0.2, 0.45, 0.85 }[t]) / (ouvertures[t] + Prudence);
    }

    private double ProbaAbandon(int carte)
    {
        var t = Tranche(carte);
        return (abandons[t] + Prudence * new[] { 0.8, 0.5, 0.15 }[t]) / (defis[t] + Prudence);
    }

    private static double Avantage(int mienne, int sienne) => Math.Sign(mienne - sienne);

    /// <summary>Le joueur a misé : suivre rapporte en moyenne plus que perdre la mise d'entrée ?</summary>
    public (bool Suit, double Chances) Repondre(int maCarte)
    {
        double total = 0, victoires = 0;
        for (var v = 2; v <= 14; v++)
        {
            var poids = ProbaMise(v);
            total += poids;
            victoires += poids * (Avantage(maCarte, v) + 1) / 2;
        }
        var chances = victoires / total;
        var gainSiSuit = (2 * chances - 1) * DuelBluff.Enjeu;
        // Un peu de hasard quand les deux options se valent, pour rester imprévisible.
        var suit = gainSiSuit + (hasard() - 0.5) > -DuelBluff.Entree;
        return (suit, chances);
    }

    /// <summary>Le joueur a passé : miser (valeur ou bluff) ou montrer les cartes ?</summary>
    public bool Mise(int maCarte)
    {
        double total = 0, enMisant = 0, enPassant = 0;
        for (var v = 2; v <= 14; v++)
        {
            var poids = 1 - ProbaMise(v);
            var abandon = ProbaAbandon(v);
            total += poids;
            enMisant += poids * (abandon * DuelBluff.Entree + (1 - abandon) * Avantage(maCarte, v) * DuelBluff.Enjeu);
            enPassant += poids * Avantage(maCarte, v) * DuelBluff.Entree;
        }
        if (maCarte <= 5 && hasard() < 0.12) return true; // bluff gratuit de temps en temps
        return (enMisant - enPassant) / total + (hasard() - 0.5) > 0;
    }

    public void ObserverOuverture(int carteJoueur, bool aMise)
    {
        ouvertures[Tranche(carteJoueur)]++;
        if (aMise) mises[Tranche(carteJoueur)]++;
    }

    public void ObserverReponse(int carteJoueur, bool aAbandonne)
    {
        defis[Tranche(carteJoueur)]++;
        if (aAbandonne) abandons[Tranche(carteJoueur)]++;
    }

    /// <summary>Ce que l'IA croit du bluff du joueur : à quelle fréquence il mise avec une carte faible.</summary>
    public string Lecture() => ouvertures[0] == 0
        ? "Je ne vous connais pas encore."
        : $"Avec une carte faible, je pense que vous misez {ProbaMise(2):P0} du temps.";
}

/// <summary>Une carte chacun. Entrée de 2 jetons, une mise porte l'enjeu à 7.</summary>
public class DuelBluff(Func<int>? tirage = null, OpposantIA? ia = null)
{
    public const int Entree = 2;
    public const int Enjeu = 7;

    private readonly Func<int> tirage = tirage ?? (() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(2, 15));
    private readonly OpposantIA ia = ia ?? new OpposantIA();
    private int carteIA;

    public PhaseDuel Phase { get; private set; } = PhaseDuel.Fini;
    public int CarteJoueur { get; private set; }
    public string Parole { get; private set; } = "";

    public string[] Choix => Phase switch
    {
        PhaseDuel.Ouverture => ["miser", "passer"],
        PhaseDuel.Reponse => ["suivre", "coucher"],
        _ => ["distribuer"],
    };

    public void Distribuer()
    {
        CarteJoueur = tirage();
        carteIA = tirage();
        Phase = PhaseDuel.Ouverture;
        Parole = "À vous : misez ou passez.";
    }

    /// <summary>Joue un choix valide. Retourne le bilan quand la main est terminée, sinon null.</summary>
    public (int Net, int[] Cartes, string Texte)? Jouer(string choix)
    {
        if (!Choix.Contains(choix)) throw new ArgumentException("Choix invalide pour cette phase.", nameof(choix));
        switch (choix)
        {
            case "distribuer":
                Distribuer();
                return null;
            case "miser":
            {
                var (suit, chances) = ia.Repondre(carteIA);
                ia.ObserverOuverture(CarteJoueur, true);
                return suit
                    ? Abattre(Enjeu, $"Je suis : j'estimais mes chances à {chances:P0}.")
                    : Finir(Entree, $"Je me couche : mes chances me semblaient de {chances:P0}.");
            }
            case "passer":
            {
                var mise = ia.Mise(carteIA);
                ia.ObserverOuverture(CarteJoueur, false);
                if (!mise) return Abattre(Entree, "Je passe aussi.");
                Phase = PhaseDuel.Reponse;
                Parole = "Je mise ! Suivez-vous, ou vous couchez-vous ?";
                return null;
            }
            case "suivre":
                ia.ObserverReponse(CarteJoueur, false);
                return Abattre(Enjeu, "Voyons les cartes.");
            default:
                ia.ObserverReponse(CarteJoueur, true);
                return Finir(-Entree, "Vous vous couchez.");
        }
    }

    private (int, int[], string) Abattre(int enjeu, string parole) => Finir(Math.Sign(CarteJoueur - carteIA) * enjeu, parole);

    // Les deux cartes sont toujours révélées à la fin, même après un abandon.
    private (int, int[], string) Finir(int net, string parole)
    {
        Phase = PhaseDuel.Fini;
        Parole = $"{parole} {ia.Lecture()}";
        return (net, [CarteJoueur, carteIA], $"Vous : {Table.NomCarte(CarteJoueur)}, IA : {Table.NomCarte(carteIA)}. {Parole}");
    }
}
