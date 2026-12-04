using Godot;

/// <summary>Roulette. Le plateau est dans le plan XZ ; angle 0 au fond, Pi vers le joueur.</summary>
public partial class Roulette : Jeu
{
	// Ordre des numéros sur une roue européenne, comme les cases de la scène.
	private static readonly int[] Ordre = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
	private static readonly int[] Rouges = [1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36];
	private const float Pas = Mathf.Tau / 37;

	private Node3D plateau, bille, cases;
	private Panel pastille;
	private Label numero;
	private StyleBoxFlat style;

	protected override void Initialiser()
	{
		plateau = GetNode<Node3D>("Plateau");
		cases = GetNode<Node3D>("Plateau/Cases");
		bille = GetNode<Node3D>("Bille");
		pastille = GetNode<Panel>("Interface/Pastille");
		numero = GetNode<Label>("Interface/Pastille/Numero");
		style = (StyleBoxFlat)pastille.GetThemeStylebox("panel").Duplicate();
		pastille.AddThemeStyleboxOverride("panel", style);
	}

	protected override void Animer()
	{
		bille.Visible = Joue;
		pastille.Visible = Joue && Termine;
		foreach (var enfant in cases.GetChildren()) ((Node3D)enfant).Position = Vector3.Zero;
		if (!Joue)
		{
			plateau.Rotation = new Vector3(0, Horloge * 0.25f, 0);
			return;
		}

		// La case gagnante s'arrête face au joueur, sous la bille.
		var cible = System.Array.IndexOf(Ordre, Tirage[0]) * Pas - Mathf.Pi;
		plateau.Rotation = new Vector3(0, cible - (1 - Avancement) * Mathf.Tau * 3, 0);

		// La bille tourne en sens inverse sur le bord, puis tombe en rebondissant dans la case.
		var chute = Etape(0.5f, 0.88f);
		var rebond = Mathf.Abs(Mathf.Sin(chute * Mathf.Pi * 4)) * (1 - chute) * 0.45f;
		var angle = Mathf.Pi + (1 - Avancement) * Mathf.Tau * 5;
		var rayon = Mathf.Lerp(3.3f, 2.25f, chute);
		bille.Position = new Vector3(Mathf.Sin(angle) * rayon, Mathf.Lerp(0.2f, 0.08f, chute) + rebond, -Mathf.Cos(angle) * rayon);

		if (!Termine) return;
		var saut = Mathf.Abs(Mathf.Sin(Horloge * 5)) * 0.1f;
		cases.GetNode<Node3D>($"Case{Tirage[0]:00}").Position = new Vector3(0, saut, 0);
		bille.Position += new Vector3(0, saut, 0);
		numero.Text = Tirage[0].ToString();
		style.BgColor = Tirage[0] == 0 ? new Color("1e8449") : System.Array.IndexOf(Rouges, Tirage[0]) >= 0 ? new Color("c0392b") : new Color("17202a");
	}
}
