using Casino.Server.Jeux;

namespace Casino.Tests;

internal static class Outils
{
    /// <summary>Paquet minimal : quatre cartes vraies et deux bluffs, thèmes tous différents.</summary>
    public static Paquet Paquet() => new("test",
    [
        new("a", true, "vrai A", ""), new("b", true, "vrai B", ""),
        new("c", true, "vrai C", ""), new("d", true, "vrai D", ""),
        new("x", false, "faux X", "inventé X"), new("y", false, "faux Y", "inventé Y"),
    ]);

    public static Table Table() => new("TEST", Paquet());

    /// <summary>Distribue les cartes dans l'ordre donné.</summary>
    public static Func<int> Cartes(params int[] valeurs)
    {
        var file = new Queue<int>(valeurs);
        return file.Dequeue;
    }
}
