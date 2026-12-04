using Godot;

/// <summary>Duel de bluff : la carte de l'IA reste cachée jusqu'à la fin de la main.</summary>
public partial class Duel : Jeu
{
	private Carte3D joueur, ia;
	private int carte = 7;

	protected override void Initialiser()
	{
		joueur = GetNode<Carte3D>("CarteJoueur");
		ia = GetNode<Carte3D>("CarteIA");
		ia.Dos("?");
	}

	public override void Preparer(int valeur)
	{
		carte = valeur;
		Tirage = [];
	}

	protected override void Animer()
	{
		joueur.Montrer(Joue ? Tirage[0] : carte);
		joueur.Tourner(1);
		if (Joue) ia.Montrer(Tirage[1]);
		ia.Tourner(Joue ? Etape(0, 0.5f) : 0);
		ia.Rotation = new Vector3(0, 0, Joue ? 0 : Mathf.Sin(Horloge * 2) * 0.04f);

		// La carte gagnante grandit, la perdante rapetisse.
		var effet = Joue && Net != 0 ? Etape(0.55f, 0.9f) * 0.12f * Mathf.Sign(Net) : 0;
		joueur.Scale = Vector3.One * (1 + effet);
		ia.Scale = Vector3.One * (1 - effet);
	}
}
