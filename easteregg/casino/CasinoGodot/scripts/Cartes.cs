using Godot;

public partial class Cartes : Jeu
{
	private Carte3D gauche, droite;
	private int carte = 7;

	protected override void Initialiser()
	{
		gauche = GetNode<Carte3D>("CarteGauche");
		droite = GetNode<Carte3D>("CarteDroite");
		droite.Dos("?");
	}

	public override void Preparer(int valeur)
	{
		carte = valeur;
		Tirage = [];
	}

	protected override void Animer()
	{
		gauche.Montrer(Joue ? Tirage[0] : carte);
		gauche.Tourner(1);
		if (Joue) droite.Montrer(Tirage[1]);
		droite.Tourner(Joue ? Etape(0.25f, 0.85f) : 0);
		// Au repos, la carte cachée oscille doucement.
		droite.Rotation = new Vector3(0, 0, Joue ? 0 : Mathf.Sin(Horloge * 2) * 0.04f);
	}
}
