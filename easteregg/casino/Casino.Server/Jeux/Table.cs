using System.Security.Cryptography;

namespace Casino.Server.Jeux;

/// <param name="Tirage">Valeurs tirées, utilisées par l'affichage (numéro, symboles ou carte).</param>
/// <param name="Net">Variation du solde de jetons.</param>
public record Resultat(int Numero, string Jeu, string Choix, int Mise, int Net, int[] Tirage, string Texte);

/// <summary>Une partie. Les règles et le hasard sont uniquement côté serveur.</summary>
public class Table(string code, Paquet paquet)
{
    public const int JetonsDeDepart = 100;
    public const int MiseMax = 25;

    private static readonly int[] Rouges = [1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36];
    private static readonly string[] Symboles = ["🍒", "🍋", "🔔", "⭐", "7️⃣"];

    private readonly object verrou = new();
    private readonly List<Resultat> historique = [];
    private int numero;

    public string Code { get; } = code;
    public int Jetons { get; private set; } = JetonsDeDepart;
    public Jeu? JeuActif { get; private set; }
    public int Carte { get; private set; } = Tirer(2, 15);
    public Resultat? Dernier { get; private set; }

    /// <summary>La main en cours survit à un changement de jeu : on ne peut pas fuir une mauvaise carte.</summary>
    public DuelBluff Duel { get; } = new();
    public int JetonsIa { get; private set; } = JetonsDeDepart;

    /// <summary>La manche en cours survit à un changement de jeu.</summary>
    public CroupierMenteur Menteur { get; } = new(paquet);

    public IReadOnlyList<string> ChoixPossibles => JeuActif?.Id switch
    {
        "duel" => Duel.Choix,
        "menteur" => Menteur.Terminee ? ["distribuer"] : CroupierMenteur.Lettres,
        _ => JeuActif?.Choix ?? [],
    };

    /// <summary>Solde minimal pour continuer le jeu en cours.</summary>
    public int Minimum => JeuActif?.Id == "duel" ? DuelBluff.Enjeu : 1;
    public DateTime Activite { get; private set; } = DateTime.UtcNow;

    /// <summary>Le joueur doit l'activer pour qu'une IA externe (MCP) puisse miser ses jetons.</summary>
    public bool MiseIaAutorisee { get; private set; }

    /// <summary>Dernière action d'une IA externe, affichée au joueur.</summary>
    public string? AnnonceIa { get; private set; }

    public event Action? Change;

    public IReadOnlyList<Resultat> Historique
    {
        get { lock (verrou) return historique.ToArray(); }
    }

    public static string NomCarte(int valeur) => valeur switch { 11 => "Valet", 12 => "Dame", 13 => "Roi", 14 => "As", _ => valeur.ToString() };

    public bool Lancer(string? id)
    {
        if (Catalogue.Trouver(id) is not { } jeu) return false;
        lock (verrou)
        {
            JeuActif = jeu;
            Dernier = null;
            if (jeu.Id == "duel" && Duel.Phase == PhaseDuel.Fini) Duel.Distribuer();
            if (jeu.Id == "menteur" && Menteur.Terminee) Menteur.Distribuer();
            Activite = DateTime.UtcNow;
        }
        Change?.Invoke();
        return true;
    }

    private (Resultat?, string?) JouerDuel(string choix)
    {
        if (Duel.Phase != PhaseDuel.Reponse && Jetons < DuelBluff.Enjeu) return (null, $"Il faut au moins {DuelBluff.Enjeu} jetons pour une main.");
        if (choix == "distribuer")
        {
            if (JetonsIa < DuelBluff.Enjeu) JetonsIa = JetonsDeDepart;
            Dernier = null;
        }
        if (Duel.Jouer(choix) is not { } fin) return (null, null);
        JetonsIa -= fin.Net;
        var texte = fin.Texte + (fin.Net > 0 ? $" Gagné : +{fin.Net}." : fin.Net == 0 ? " Égalité." : $" Perdu : {fin.Net}.");
        return (Enregistrer("duel", choix, Math.Abs(fin.Net), fin.Net, fin.Cartes, texte), null);
    }

    private Resultat Enregistrer(string jeu, string choix, int mise, int net, int[] tirage, string texte)
    {
        Jetons += net;
        var resultat = new Resultat(++numero, jeu, choix, mise, net, tirage, texte);
        Dernier = resultat;
        historique.Insert(0, resultat);
        if (historique.Count > 10) historique.RemoveAt(10);
        return resultat;
    }

    /// <summary>Retour au menu.</summary>
    public void Quitter()
    {
        lock (verrou)
        {
            JeuActif = null;
            Dernier = null;
        }
        Change?.Invoke();
    }

    public (Resultat? Resultat, string? Erreur) Miser(int mise, string? choix)
    {
        Resultat? resultat;
        string? refus = null;
        lock (verrou)
        {
            if (JeuActif is not { } jeu) return (null, "Aucun jeu n'est lancé à cette table.");
            if (choix is null || !ChoixPossibles.Contains(choix)) return (null, $"Choix invalide. Choix possibles : {string.Join(", ", ChoixPossibles)}.");
            if (jeu.Id == "duel") (resultat, refus) = JouerDuel(choix);
            else if (jeu.Id == "menteur" && choix == "distribuer")
            {
                Menteur.Distribuer();
                (resultat, Dernier) = (null, null);
            }
            else
            {
                if (mise < 1 || mise > MiseMax) return (null, $"La mise doit être comprise entre 1 et {MiseMax}.");
                if (mise > Jetons) return (null, $"Solde insuffisant : {Jetons} jeton(s).");

                int net;
                int[] tirage;
                string texte;
                switch (jeu.Id)
                {
                    case "menteur":
                    {
                        var accusee = Array.IndexOf(CroupierMenteur.Lettres, choix);
                        var trouve = Menteur.Accuser(accusee);
                        net = trouve ? mise * 2 : -mise;
                        tirage = [accusee, Menteur.Bluff];
                        var lettre = CroupierMenteur.Lettres[Menteur.Bluff];
                        texte = $"{(trouve ? "Démasqué !" : "Raté.")} Le bluff était la carte {lettre}. {Menteur.Main[Menteur.Bluff].Explication}";
                        break;
                    }
                    case "roulette":
                    {
                        var n = Tirer(0, 37);
                        var couleur = n == 0 ? "vert" : Rouges.Contains(n) ? "rouge" : "noir";
                        net = couleur != choix ? -mise : choix == "vert" ? mise * 35 : mise;
                        tirage = [n];
                        texte = $"La bille tombe sur le {n} {couleur}.";
                        break;
                    }
                    case "machine":
                    {
                        tirage = [Tirer(0, Symboles.Length), Tirer(0, Symboles.Length), Tirer(0, Symboles.Length)];
                        var differents = tirage.Distinct().Count();
                        net = differents == 1 ? mise * 10 : differents == 2 ? 0 : -mise;
                        texte = $"Les rouleaux affichent {string.Join(" ", tirage.Select(i => Symboles[i]))}.";
                        break;
                    }
                    default:
                    {
                        var avant = Carte;
                        var gagnantes = choix == "haut" ? 14 - avant : avant - 2;
                        if (gagnantes == 0) return (null, "Ce pari ne peut pas gagner avec cette carte.");
                        var apres = Tirer(2, 15);
                        var gagne = choix == "haut" ? apres > avant : apres < avant;
                        // Retour moyen de 95 % : le paiement est inversement proportionnel à la probabilité.
                        net = gagne ? Math.Max(0, (int)(mise * 13 * 0.95 / gagnantes) - mise) : -mise;
                        Carte = apres;
                        tirage = [avant, apres];
                        texte = $"{NomCarte(avant)}, puis {NomCarte(apres)}.";
                        break;
                    }
                }

                texte += net > 0 ? $" Gagné : +{net}." : net == 0 ? " Mise remboursée." : $" Perdu : {net}.";
                resultat = Enregistrer(jeu.Id, choix, mise, net, tirage, texte);
                refus = null;
            }
            if (refus is not null) return (null, refus);
            Activite = DateTime.UtcNow;
        }
        Change?.Invoke();
        return (resultat, null);
    }

    public void AutoriserMiseIa(bool autorisee)
    {
        lock (verrou) MiseIaAutorisee = autorisee;
        Change?.Invoke();
    }

    public void Annoncer(string texte)
    {
        lock (verrou) AnnonceIa = texte;
        Change?.Invoke();
    }

    public void Recharger()
    {
        lock (verrou)
        {
            if (Jetons >= Minimum) return;
            Jetons = JetonsDeDepart;
        }
        Change?.Invoke();
    }

    private static int Tirer(int min, int maxExclu) => RandomNumberGenerator.GetInt32(min, maxExclu);
}
