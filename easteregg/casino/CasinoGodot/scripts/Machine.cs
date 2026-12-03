using Godot;

public partial class Machine : Jeu
{
    private const int NombreSymboles = 5;
    private const float HauteurSymbole = 90;

    public override void _Draw()
    {
        DrawRect(new Rect2(110, 55, 420, 240), new Color("c0392b"));
        DrawRect(new Rect2(110, 55, 420, 240), new Color("f1c40f"), false, 6);
        Texte("JACKPOT", new Vector2(320, 82), 30, new Color("f1c40f"));

        for (var rouleau = 0; rouleau < 3; rouleau++)
        {
            var centre = new Vector2(190 + rouleau * 130, 190);
            DrawRect(new Rect2(centre - new Vector2(55, 75), new Vector2(110, 150)), new Color("f5f0e1"));

            // Les rouleaux s'arrêtent l'un après l'autre, de gauche à droite.
            var fin = Duree * (0.6f + rouleau * 0.2f);
            var reste = 1 - Mathf.Clamp(Temps / fin, 0, 1);
            var arret = Tirage.Length == 3 ? Tirage[rouleau] : rouleau;
            var position = arret + reste * reste * 25;
            var entier = Mathf.FloorToInt(position);
            var decalage = (position - entier) * HauteurSymbole;
            for (var k = 0; k <= 1; k++)
            {
                var y = decalage - k * HauteurSymbole;
                // Les symboles s'estompent en quittant la fenêtre du rouleau.
                var opacite = Mathf.Clamp(1 - Mathf.Abs(y) / (HauteurSymbole * 0.65f), 0, 1);
                if (opacite > 0) Symbole(Mathf.PosMod(entier + k, NombreSymboles), centre + new Vector2(0, y * 0.6f), opacite);
            }
        }
        Bilan();
    }

    // Même ordre que les symboles du serveur : cerise, citron, cloche, étoile, sept.
    private void Symbole(int n, Vector2 c, float a)
    {
        Color Teinte(string hexa) => new(new Color(hexa), a);
        switch (n)
        {
            case 0:
                DrawLine(c + new Vector2(-15, 10), c + new Vector2(8, -30), Teinte("1e8449"), 4);
                DrawLine(c + new Vector2(17, 12), c + new Vector2(8, -30), Teinte("1e8449"), 4);
                DrawCircle(c + new Vector2(-15, 14), 16, Teinte("c0392b"));
                DrawCircle(c + new Vector2(18, 18), 16, Teinte("a93226"));
                break;
            case 1:
                DrawSetTransform(c, -0.4f, new Vector2(1.35f, 1));
                DrawCircle(Vector2.Zero, 25, Teinte("f4d03f"));
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                break;
            case 2:
                DrawCircle(c + new Vector2(0, -10), 20, Teinte("d4a017"));
                DrawColoredPolygon([c + new Vector2(-20, -10), c + new Vector2(20, -10), c + new Vector2(30, 22), c + new Vector2(-30, 22)], Teinte("d4a017"));
                DrawCircle(c + new Vector2(0, 28), 7, Teinte("7d6608"));
                break;
            case 3:
                var points = new Vector2[10];
                for (var i = 0; i < 10; i++)
                    points[i] = c + Vector2.FromAngle(-Mathf.Pi / 2 + i * Mathf.Pi / 5) * (i % 2 == 0 ? 36 : 15);
                DrawColoredPolygon(points, Teinte("2e86c1"));
                break;
            default:
                Texte("7", c, 76, Teinte("c0392b"));
                break;
        }
    }
}
