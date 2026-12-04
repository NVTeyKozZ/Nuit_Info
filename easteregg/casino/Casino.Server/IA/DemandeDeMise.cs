using System.Text.RegularExpressions;

namespace Casino.Server.IA;

public record Mise(int? Montant, string? Jeu, string? Choix);

/// <summary>
/// Reconnaît un ordre de mise dans un message. Volontairement sans modèle : le montant et le choix
/// doivent venir mot pour mot du joueur, un petit modèle pourrait les inventer.
/// </summary>
public static partial class DemandeDeMise
{
    [GeneratedRegex(@"\b(mise[sz]?|miser|parie[sz]?|parier)\b")]
    private static partial Regex Ordre();

    // Les questions et les refus ne déclenchent jamais de mise.
    [GeneratedRegex(@"\?|\b(pas|jamais|combien|chances?|si)\b")]
    private static partial Regex Hesitation();

    [GeneratedRegex(@"(?<![\w-])\d+(?![\w.,])|(?<![\w-])\d+(?=[.,](\s|$))")]
    private static partial Regex Nombre();

    [GeneratedRegex(@"\b(rouge|noir|vert|haut|bas|machine|rouleaux)\b")]
    private static partial Regex Cible();

    public static Mise? Lire(string message)
    {
        var m = message.ToLowerInvariant();
        if (!Ordre().IsMatch(m) || Hesitation().IsMatch(m)) return null;

        var nombres = Nombre().Matches(m);
        int? montant = nombres.Count == 1 && int.TryParse(nombres[0].Value, out var n) ? n : null;

        var cibles = Cible().Matches(m).Select(c => c.Value switch
        {
            "rouge" or "noir" or "vert" => (Jeu: "roulette", Choix: c.Value),
            "haut" or "bas" => (Jeu: "cartes", Choix: c.Value),
            _ => (Jeu: "machine", Choix: "lancer"),
        }).Distinct().ToArray();

        return cibles.Length == 1 ? new(montant, cibles[0].Jeu, cibles[0].Choix) : new(montant, null, null);
    }
}
