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
}
