using Godot;

/// <summary>Une carte à deux côtés. Voir scenes/composants/carte3d.tscn.</summary>
public partial class Carte3D : Node3D
{
	private static readonly Color Ivoire = new("f5f0e1"), Encre = new("17202a");

	private Node3D pivot;
	private MeshInstance3D fond;
	private Label3D valeur, coinHaut, coinBas, mention, symboleDos;
	private StandardMaterial3D matiere;

	public override void _Ready()
	{
		pivot = GetNode<Node3D>("Pivot");
		fond = GetNode<MeshInstance3D>("Pivot/Face/Fond");
		valeur = GetNode<Label3D>("Pivot/Face/Valeur");
		coinHaut = GetNode<Label3D>("Pivot/Face/CoinHaut");
		coinBas = GetNode<Label3D>("Pivot/Face/CoinBas");
		mention = GetNode<Label3D>("Pivot/Face/Mention");
		symboleDos = GetNode<Label3D>("Pivot/Dos/Symbole");
		// Chaque carte a sa propre matière pour pouvoir changer de couleur.
		matiere = new StandardMaterial3D { AlbedoColor = Ivoire, Roughness = 0.5f };
		fond.MaterialOverride = matiere;
	}

	/// <summary>Carte à jouer, de 2 à 14 (as).</summary>
	public void Montrer(int carte)
	{
		var nom = carte switch { 11 => "V", 12 => "D", 13 => "R", 14 => "A", _ => carte.ToString() };
		Ecrire(nom, "", Ivoire, Encre);
		coinHaut.Text = coinBas.Text = nom;
	}

	public void Ecrire(string grand, string petit, Color couleurFond, Color encre)
	{
		valeur.Text = grand;
		mention.Text = petit;
		coinHaut.Text = coinBas.Text = "";
		valeur.Position = new Vector3(0, petit.Length > 0 ? 0.25f : 0.05f, valeur.Position.Z);
		foreach (var texte in new[] { valeur, coinHaut, coinBas, mention }) texte.Modulate = encre;
		matiere.AlbedoColor = couleurFond;
	}

	public void Dos(string symbole) => symboleDos.Text = symbole;

	/// <summary>0 : dos visible. 1 : face visible. La carte se soulève pendant qu'elle tourne.</summary>
	public void Tourner(float progression)
	{
		pivot.Rotation = new Vector3(0, Mathf.Pi * (1 - progression), 0);
		pivot.Position = new Vector3(0, 0, Mathf.Sin(progression * Mathf.Pi) * 0.8f);
	}
}
