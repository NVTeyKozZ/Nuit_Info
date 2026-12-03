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
        Carte(new Vector2(220, 170), joue ? Tirage[0] : carte, 1);

        // La seconde carte se retourne : sa largeur passe par zéro, puis la face apparaît.
        var retournement = joue ? Mathf.Clamp(Temps / Duree, 0, 1) : 0;
        var face = retournement > 0.7f;
        var largeur = joue ? Mathf.Abs(Mathf.Cos(Mathf.Clamp((retournement - 0.4f) / 0.6f, 0, 1) * Mathf.Pi)) : 1;
        Carte(new Vector2(420, 170), face ? Tirage[1] : 0, largeur);

        Texte("Plus haut ou plus bas ?", new Vector2(320, 35), 26, new Color("f5f0e1"));
        Bilan();
    }

    /// <summary>Valeur 0 : dos de la carte.</summary>
    private void Carte(Vector2 centre, int valeur, float largeur)
    {
        DrawSetTransform(centre, 0, new Vector2(Mathf.Max(largeur, 0.02f), 1));
        var cadre = new Rect2(-65, -95, 130, 190);
        if (valeur == 0)
        {
            DrawRect(cadre, new Color("c0392b"));
            DrawRect(cadre.Grow(-10), new Color("f1c40f"), false, 3);
            Texte("?", Vector2.Zero, 70, new Color("f5f0e1"));
        }
        else
        {
            var nom = valeur switch { 11 => "V", 12 => "D", 13 => "R", 14 => "A", _ => valeur.ToString() };
            DrawRect(cadre, new Color("f5f0e1"));
            Texte(nom, Vector2.Zero, 72, new Color("17202a"));
            Texte(nom, new Vector2(-42, -70), 22, new Color("17202a"));
            Texte(nom, new Vector2(42, 70), 22, new Color("17202a"));
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
