using Godot;

/// <summary>
/// Base d'une scène de jeu. Le serveur a déjà tiré le résultat : la scène ne fait que l'animer.
/// </summary>
public abstract partial class Jeu : Node2D
{
    protected const float Duree = 2.5f;

    /// <summary>Temps écoulé depuis le début de l'animation.</summary>
    protected float Temps = Duree;

    protected int[] Tirage = [];
    protected int Net;

    protected bool Termine => Temps >= Duree;

    /// <summary>Avancement de 0 à 1, avec un ralentissement à la fin.</summary>
    protected float Avancement => 1 - Mathf.Pow(1 - Mathf.Clamp(Temps / Duree, 0, 1), 3);

    public void Jouer(int[] tirage, int net)
    {
        Tirage = tirage;
        Net = net;
        Temps = 0;
    }

    /// <summary>Carte visible avant de miser, pour le jeu de cartes.</summary>
    public virtual void Preparer(int carte) { }

    public override void _Process(double delta)
    {
        if (Temps < Duree) Temps += (float)delta;
        QueueRedraw();
    }

    protected void Texte(string texte, Vector2 centre, int taille, Color couleur)
    {
        var police = ThemeDB.FallbackFont;
        var largeur = police.GetStringSize(texte, HorizontalAlignment.Left, -1, taille).X;
        DrawString(police, centre + new Vector2(-largeur / 2, taille * 0.35f), texte, HorizontalAlignment.Left, -1, taille, couleur);
    }

    protected void Bilan()
    {
        if (!Termine || Tirage.Length == 0) return;
        var (texte, couleur) = Net > 0 ? ($"+{Net} jetons", Colors.Gold)
            : Net == 0 ? ("Mise remboursée", Colors.White)
            : ($"{Net} jetons", new Color("ff7b6b"));
        Texte(texte, new Vector2(320, 338), 26, couleur);
    }

    /// <summary>Valeur 0 : dos de la carte.</summary>
    protected void DessinerCarte(Vector2 centre, int valeur, float largeur)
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
