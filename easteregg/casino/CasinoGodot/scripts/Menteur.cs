using Godot;

/// <summary>Le croupier menteur : les textes sont dans la page, la scène retourne les trois cartes.</summary>
public partial class Menteur : Jeu
{
	private static readonly string[] Lettres = ["A", "B", "C"];

	private readonly Carte3D[] cartes = new Carte3D[3];
	private Node3D marqueur;

	protected override void Initialiser()
	{
		for (var i = 0; i < 3; i++)
		{
			cartes[i] = GetNode<Carte3D>($"Carte{i}");
			cartes[i].Dos(Lettres[i]);
		}
		marqueur = GetNode<Node3D>("Marqueur");
	}

	public override void Preparer(int valeur) => Tirage = [];

	protected override void Animer()
	{
		Titre.Text = Joue && Termine ? "Le voilà, mon mensonge." : "L'une de nous trois ment…";
		for (var i = 0; i < 3; i++)
		{
			var bluff = Joue && i == Tirage[1];
			cartes[i].Ecrire(Lettres[i], !Joue ? "" : bluff ? "BLUFF" : "VRAI",
				bluff ? new Color("922b21") : new Color("1e8449"), new Color("f5f0e1"));
			// Les cartes se retournent l'une après l'autre.
			cartes[i].Tourner(Joue ? Etape(i * 0.2f, i * 0.2f + 0.5f) : 0);
			var tremble = bluff && Termine ? Mathf.Sin(Horloge * 14) * 0.05f : 0;
			cartes[i].Rotation = new Vector3(0, 0, Joue ? tremble : Mathf.Sin(Horloge * 2 + i * 2) * 0.04f);
		}
		marqueur.Visible = Joue;
		if (Joue) marqueur.Position = new Vector3((Tirage[0] - 1) * 1.75f, -1.12f + Mathf.Sin(Horloge * 4) * 0.03f, 0.2f);
	}
}
