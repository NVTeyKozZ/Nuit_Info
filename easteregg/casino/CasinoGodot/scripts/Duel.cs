using Godot;

/// <summary>Duel de bluff : la carte de l'IA reste cachée jusqu'à la fin de la main.</summary>
public partial class Duel : Jeu
{
    private int carte;

    public override void Preparer(int valeur)
    {
        carte = valeur;
        Tirage = [];
    }

    public override void _Draw()
    {
        var fini = Tirage.Length == 2;
        var retournement = fini ? Mathf.Clamp(Temps / (Duree * 0.5f), 0, 1) : 0;
        var face = retournement > 0.5f;
        var largeur = fini ? Mathf.Abs(Mathf.Cos(retournement * Mathf.Pi)) : 1;

        Texte("Vous", new Vector2(220, 45), 26, new Color("f5f0e1"));
        Texte("L'IA", new Vector2(420, 45), 26, new Color("f1c40f"));
        DessinerCarte(new Vector2(220, 175), fini ? Tirage[0] : carte, 1);
        DessinerCarte(new Vector2(420, 175), face ? Tirage[1] : 0, largeur);
        Bilan();
    }
}
