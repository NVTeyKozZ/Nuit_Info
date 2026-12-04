using Godot;

/// <summary>
/// Base d'une scène de jeu. Le décor et les objets sont des nodes de la scène ; le script les anime.
/// Le serveur a déjà tiré le résultat : la scène ne fait que le montrer.
/// </summary>
public abstract partial class Jeu : Node3D
{
	protected const float Duree = 2.5f;

	/// <summary>Temps écoulé depuis le début de l'animation.</summary>
	protected float Temps = Duree;

	/// <summary>Temps total, pour les petits mouvements au repos.</summary>
	protected float Horloge;

	protected int[] Tirage = [];
	protected int Net;

	protected Label Titre;
	private Label bilan;

	protected bool Termine => Temps >= Duree;
	protected bool Joue => Tirage.Length > 0;

	/// <summary>Avancement de 0 à 1, avec un ralentissement à la fin.</summary>
	protected float Avancement => 1 - Mathf.Pow(1 - Mathf.Clamp(Temps / Duree, 0, 1), 3);

	/// <summary>Part de l'animation entre deux instants donnés en fraction de la durée, adoucie.</summary>
	protected float Etape(float debut, float fin) => Mathf.SmoothStep(debut, fin, Temps / Duree);

	public override void _Ready()
	{
		Titre = GetNode<Label>("Interface/Titre");
		bilan = GetNode<Label>("Interface/Bilan");
		GetNode<Camera3D>("Camera").MakeCurrent();
		Initialiser();
		Rafraichir();
	}

	public void Jouer(int[] tirage, int net)
	{
		Tirage = tirage;
		Net = net;
		Temps = 0;
		Rafraichir();
	}

	/// <summary>Nouvelle manche, avec la carte visible pour les jeux de cartes.</summary>
	public virtual void Preparer(int carte) { }

	/// <summary>Récupère les nodes de la scène.</summary>
	protected abstract void Initialiser();

	/// <summary>Place les nodes selon l'instant présent.</summary>
	protected abstract void Animer();

	public override void _Process(double delta)
	{
		Horloge += (float)delta;
		if (Temps < Duree) Temps += (float)delta;
		Rafraichir();
	}

	private void Rafraichir()
	{
		Animer();
		bilan.Visible = Termine && Joue;
		if (!bilan.Visible) return;
		var (texte, couleur) = Net > 0 ? ($"+{Net} jetons", Colors.Gold)
			: Net == 0 ? ("Mise remboursée", Colors.White)
			: ($"{Net} jetons", new Color("ff7b6b"));
		bilan.Text = texte;
		bilan.AddThemeColorOverride("font_color", couleur);
	}
}
