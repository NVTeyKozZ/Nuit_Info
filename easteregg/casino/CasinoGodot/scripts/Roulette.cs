using Godot;

public partial class Roulette : Jeu
{
    // Ordre des numéros sur une roue européenne.
    private static readonly int[] Ordre = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
    private static readonly int[] Rouges = [1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36];
    private static readonly Vector2 Centre = new(320, 162);
    private const float Pas = Mathf.Tau / 37;

    public override void _Draw()
    {
        // La roue tourne et s'arrête avec le numéro tiré en haut, sous la bille.
        var cible = Tirage.Length > 0 ? -System.Array.IndexOf(Ordre, Tirage[0]) * Pas : 0;
        var angle = cible - (1 - Avancement) * Mathf.Tau * 4;

        DrawCircle(Centre, 150, new Color("8a5a2b"));
        for (var i = 0; i < 37; i++)
        {
            var milieu = angle + i * Pas - Mathf.Pi / 2;
            var n = Ordre[i];
            var couleur = n == 0 ? new Color("1e8449") : System.Array.IndexOf(Rouges, n) >= 0 ? new Color("c0392b") : new Color("17202a");
            var points = new Vector2[8];
            points[0] = Centre;
            for (var k = 0; k <= 6; k++)
                points[k + 1] = Centre + Vector2.FromAngle(milieu - Pas / 2 + Pas * k / 6) * 140;
            DrawColoredPolygon(points, couleur);
            DrawSetTransform(Centre + Vector2.FromAngle(milieu) * 124, milieu + Mathf.Pi / 2, Vector2.One);
            Texte(n.ToString(), Vector2.Zero, 12, Colors.White);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        DrawCircle(Centre, 70, new Color("d4ac6e"));

        // La bille tourne en sens inverse puis se loge en haut.
        var bille = -Mathf.Pi / 2 + (1 - Avancement) * Mathf.Tau * 6;
        DrawCircle(Centre + Vector2.FromAngle(bille) * 103, 8, Colors.White);

        Texte(Termine && Tirage.Length > 0 ? Tirage[0].ToString() : "?", Centre, 48, new Color("17202a"));
        Bilan();
    }
}
