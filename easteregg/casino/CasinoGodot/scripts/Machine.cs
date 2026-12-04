using Godot;

/// <summary>Machine à sous : chaque rouleau porte deux fois les cinq symboles, dans l'ordre du serveur.</summary>
public partial class Machine : Jeu
{
	private const float Pas = Mathf.Tau / 10;

	private readonly Node3D[] tambours = new Node3D[3];
	private Node3D levier;
	private Label3D enseigne;

	protected override void Initialiser()
	{
		for (var i = 0; i < 3; i++) tambours[i] = GetNode<Node3D>($"Rouleau{i}/Tambour");
		levier = GetNode<Node3D>("Levier");
		enseigne = GetNode<Label3D>("Caisse/Enseigne");
	}

	protected override void Animer()
	{
		for (var i = 0; i < 3; i++)
		{
			// Les rouleaux s'arrêtent l'un après l'autre, de gauche à droite.
			var reste = 1 - Mathf.Clamp(Temps / (Duree * (0.6f + i * 0.2f)), 0, 1);
			var arret = Joue ? Tirage[i] : i;
			tambours[i].Rotation = new Vector3(-arret * Pas + reste * reste * Mathf.Tau * 4, 0, 0);
		}

		// Le levier est tiré vers le joueur au départ.
		var traction = Joue ? Mathf.Sin(Mathf.Clamp(Temps / 0.6f, 0, 1) * Mathf.Pi) : 0;
		levier.Rotation = new Vector3(traction * 1.1f, 0, 0);

		var gagne = Joue && Termine && Net > 0;
		enseigne.Modulate = gagne && Mathf.PosMod(Horloge * 4, 1) < 0.5f ? Colors.White : new Color("f1c40f");
		enseigne.Scale = Vector3.One * (gagne ? 1 + Mathf.Abs(Mathf.Sin(Horloge * 6)) * 0.12f : 1);
	}
}
