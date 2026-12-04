using Godot;

/// <summary>Le croupier menteur : les textes sont dans la page, la scène retourne les trois cartes.</summary>
public partial class Menteur : Jeu
{
    private static readonly string[] Lettres = ["A", "B", "C"];

    public override void Preparer(int valeur) => Tirage = [];

    public override void _Draw()
    {
        var joue = Tirage.Length == 2;
        Texte(joue && Termine ? "Le voilà, mon mensonge." : "L'une de nous trois ment…", new Vector2(320, 35), 26, new Color("f1c40f"));

        for (var i = 0; i < 3; i++)
        {
            var centre = new Vector2(150 + i * 170, 180);
            // Les cartes se retournent l'une après l'autre.
            var t = joue ? Mathf.Clamp((Temps / Duree - i * 0.2f) / 0.5f, 0, 1) : 0;
            var face = t > 0.5f;
            DrawSetTransform(centre, 0, new Vector2(joue ? Mathf.Max(Mathf.Abs(Mathf.Cos(t * Mathf.Pi)), 0.02f) : 1, 1));
            var cadre = new Rect2(-62, -90, 124, 180);
            var bluff = joue && i == Tirage[1];
            DrawRect(cadre, !face ? new Color("c0392b") : bluff ? new Color("922b21") : new Color("1e8449"));
            DrawRect(cadre.Grow(-8), new Color("f1c40f"), false, 3);
            Texte(Lettres[i], new Vector2(0, face ? -25 : 0), 66, new Color("f5f0e1"));
            if (face) Texte(bluff ? "BLUFF" : "VRAI", new Vector2(0, 45), 28, new Color("f5f0e1"));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            if (joue && i == Tirage[0])
            {
                DrawColoredPolygon([centre + new Vector2(0, 94), centre + new Vector2(8, 104), centre + new Vector2(-8, 104)], Colors.White);
                Texte("votre choix", centre + new Vector2(0, 118), 18, Colors.White);
            }
        }
        Bilan();
    }
}
