namespace Casino.Server.Jeux;

public record Jeu(string Id, string Nom, string Description, string[] Choix);

/// <summary>Liste fermée des jeux : rien d'autre ne peut être lancé, ni par l'IA ni par MCP.</summary>
public static class Catalogue
{
    public static readonly IReadOnlyList<Jeu> Jeux =
    [
        new("roulette", "Roulette", "Miser sur une couleur. Rouge ou noir paie 1 pour 1, vert (le zéro) 35 pour 1.", ["rouge", "noir", "vert"]),
        new("machine", "Machine à sous", "Trois rouleaux. Trois symboles identiques paient 10 pour 1, une paire rembourse la mise.", ["lancer"]),
        new("cartes", "Plus haut ou plus bas", "Deviner si la prochaine carte est plus haute ou plus basse. Une égalité perd. Le gain dépend de la probabilité.", ["haut", "bas"]),
        new("menteur", "Le croupier menteur", "Trois articles sur des inventions, un seul est inventé par le croupier. Trouver le bluff paie 2 pour 1. Le croupier conseille… et ment parfois.", ["A", "B", "C", "distribuer"]),
        new("duel", "Duel de bluff contre l'IA", "Une carte chacun, la plus haute gagne. Entrée 2 jetons, une mise porte l'enjeu à 7. L'IA apprend votre façon de bluffer.", ["miser", "passer", "suivre", "coucher", "distribuer"]),
    ];

    public static Jeu? Trouver(string? id) => Jeux.FirstOrDefault(j => j.Id == id);
}
