using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Casino.Server.Jeux;

/// <summary>Registre des tables en mémoire. Le code d'une table sert de secret pour agir dessus.</summary>
public class Tables(Paquet paquet)
{
    private const int Maximum = 500;
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private readonly ConcurrentDictionary<string, Table> tables = new();

    public Table Creer()
    {
        // Évite qu'un visiteur remplisse la mémoire : la table la plus ancienne laisse sa place.
        while (tables.Count >= Maximum)
            tables.TryRemove(tables.Values.MinBy(t => t.Activite)!.Code, out _);

        Table table;
        do table = new Table(RandomNumberGenerator.GetString(Alphabet, 8), paquet);
        while (!tables.TryAdd(table.Code, table));
        return table;
    }

    public Table? Trouver(string? code) =>
        code is not null && tables.TryGetValue(code.Trim().ToUpperInvariant(), out var table) ? table : null;
}
