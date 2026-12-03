using Godot;

public partial class Cartes : Jeu
{
    private int carte = 7;

    public override void Preparer(int valeur)
    {
        carte = valeur;
        Tirage = [];
    }

    public override void _Draw()
    {
        var joue = Tirage.Length == 2;
        DessinerCarte(new Vector2(220, 170), joue ? Tirage[0] : carte, 1);

        // La seconde carte se retourne : sa largeur passe par zéro, puis la face apparaît.
        var retournement = joue ? Mathf.Clamp(Temps / Duree, 0, 1) : 0;
        var face = retournement > 0.7f;
        var largeur = joue ? Mathf.Abs(Mathf.Cos(Mathf.Clamp((retournement - 0.4f) / 0.6f, 0, 1) * Mathf.Pi)) : 1;
        DessinerCarte(new Vector2(420, 170), face ? Tirage[1] : 0, largeur);

        Texte("Plus haut ou plus bas ?", new Vector2(320, 35), 26, new Color("f5f0e1"));
        Bilan();
    }
}
