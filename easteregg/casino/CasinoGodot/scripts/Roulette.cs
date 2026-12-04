using Godot;

/// <summary>
/// Roulette en 3D, entièrement construite par le code. Le plateau est dans le plan XZ ;
/// les textes de résultat sont dessinés en 2D par-dessus.
/// </summary>
public partial class Roulette : Jeu
{
	// Ordre des numéros sur une roue européenne.
	private static readonly int[] Ordre = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
	private static readonly int[] Rouges = [1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36];
	private const float Pas = Mathf.Tau / 37;

	private static readonly Color Bois = new("6e3f1c"), Or = new("d4af37");

	private Node3D plateau;
	private MeshInstance3D bille;
	private float repos;

	private static Color Teinte(int n) =>
		n == 0 ? new Color("1e8449") : System.Array.IndexOf(Rouges, n) >= 0 ? new Color("c0392b") : new Color("17202a");

	/// <summary>Point à la distance donnée : angle 0 au fond, Pi vers le joueur.</summary>
	private static Vector3 Point(float angle, float rayon, float hauteur) =>
		new(Mathf.Sin(angle) * rayon, hauteur, -Mathf.Cos(angle) * rayon);

	public override void _Ready()
	{
		var monde = new Node3D();
		AddChild(monde);

		var camera = new Camera3D { Fov = 40, Current = true };
		monde.AddChild(camera);
		camera.LookAtFromPosition(new Vector3(0, 6.4f, 6.6f), new Vector3(0, -0.2f, 0.35f), Vector3.Up);

		monde.AddChild(new WorldEnvironment
		{
			Environment = new Godot.Environment
			{
				BackgroundMode = Godot.Environment.BGMode.Color,
				BackgroundColor = new Color("08291f"),
				AmbientLightSource = Godot.Environment.AmbientSource.Color,
				AmbientLightColor = Colors.White,
				AmbientLightEnergy = 0.55f,
			},
		});
		monde.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, -35, 0), LightEnergy = 0.9f });

		// Cuvette fixe.
		Cylindre(monde, 3.55f, 3.25f, 0.5f, -0.4f, Bois);
		Anneau(monde, 3.18f, 3.5f, -0.06f, Bois);
		Tore(monde, 3.42f, 3.62f, -0.1f, Or, 0.8f);

		// Plateau tournant : cases, numéros, séparateurs et tourniquet.
		plateau = new Node3D();
		monde.AddChild(plateau);
		for (var i = 0; i < 37; i++)
		{
			var angle = i * Pas;
			var couleur = Teinte(Ordre[i]);
			Secteur(plateau, angle, 2.55f, 3.12f, 0.06f, couleur);
			Secteur(plateau, angle, 1.95f, 2.55f, -0.06f, couleur.Darkened(0.25f));
			plateau.AddChild(new Label3D
			{
				Text = Ordre[i].ToString(),
				FontSize = 48,
				PixelSize = 0.0048f,
				OutlineSize = 0,
				Position = Point(angle, 2.84f, 0.075f),
				Rotation = new Vector3(-Mathf.Pi / 2, -angle, 0),
			});
			var separateur = Maille(plateau, new BoxMesh { Size = new Vector3(0.03f, 0.14f, 0.6f) }, Or, 0.8f);
			separateur.Position = Point(angle + Pas / 2, 2.25f, 0);
			separateur.Rotation = new Vector3(0, -(angle + Pas / 2), 0);
		}
		Tore(plateau, 1.9f, 2.0f, 0.02f, Or, 0.8f);
		Cylindre(plateau, 1.1f, 1.95f, 0.35f, 0.08f, new Color("8a5a2b"));
		Cylindre(plateau, 0.3f, 0.55f, 0.35f, 0.42f, Or);
		Cylindre(plateau, 0.1f, 0.14f, 0.45f, 0.75f, Or);
		for (var k = 0; k < 4; k++)
		{
			var bras = Maille(plateau, new BoxMesh { Size = new Vector3(0.09f, 0.09f, 0.75f) }, Or, 0.8f);
			bras.Position = Point(k * Mathf.Pi / 2, 0.38f, 0.85f);
			bras.Rotation = new Vector3(0, -k * Mathf.Pi / 2, 0);
			Maille(plateau, new SphereMesh { Radius = 0.12f, Height = 0.24f }, Or, 0.8f).Position = Point(k * Mathf.Pi / 2, 0.78f, 0.85f);
		}

		bille = Maille(monde, new SphereMesh { Radius = 0.14f, Height = 0.28f }, new Color("f8f9f9"), 0.2f);
		Animer();
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		if (Tirage.Length == 0) repos += (float)delta * 0.25f;
		Animer();
	}

	private void Animer()
	{
		bille.Visible = Tirage.Length > 0;
		if (Tirage.Length == 0)
		{
			plateau.Rotation = new Vector3(0, repos, 0);
			return;
		}

		// La case gagnante s'arrête face au joueur (angle Pi), sous la bille.
        var cible = System.Array.IndexOf(Ordre, Tirage[0]) * Pas - Mathf.Pi;
        plateau.Rotation = new Vector3(0, cible - (1 - Avancement) * Mathf.Tau * 3, 0);

        // La bille tourne en sens inverse sur le bord, puis tombe en rebondissant dans la case.
        var t = Mathf.Clamp(Temps / Duree, 0, 1);
        var chute = Mathf.SmoothStep(0.5f, 0.88f, t);
        var rebond = Mathf.Abs(Mathf.Sin(chute * Mathf.Pi * 4)) * (1 - chute) * 0.45f;
        var angle = Mathf.Pi + (1 - Avancement) * Mathf.Tau * 5;
        bille.Position = Point(angle, Mathf.Lerp(3.3f, 2.25f, chute), Mathf.Lerp(0.2f, 0.08f, chute) + rebond);
    }

    public override void _Draw()
    {
        if (Termine && Tirage.Length > 0)
        {
            DrawCircle(new Vector2(64, 60), 42, Or);
            DrawCircle(new Vector2(64, 60), 37, Teinte(Tirage[0]));
            Texte(Tirage[0].ToString(), new Vector2(64, 60), 40, Colors.White);
        }
		// La roue occupe le bas de la scène : le gain s'affiche dans le coin.
		Bilan(new Vector2(558, 36));
	}

	private static MeshInstance3D Maille(Node3D parent, Mesh maille, Color couleur, float metal = 0)
	{
		var instance = new MeshInstance3D
		{
			Mesh = maille,
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = couleur,
				Metallic = metal * 0.6f,
				Roughness = 0.45f,
				CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			},
		};
		parent.AddChild(instance);
		return instance;
	}

	private static void Cylindre(Node3D parent, float haut, float bas, float hauteur, float y, Color couleur) =>
		Maille(parent, new CylinderMesh { TopRadius = haut, BottomRadius = bas, Height = hauteur, RadialSegments = 72 }, couleur,
			couleur == Or ? 0.8f : 0).Position = new Vector3(0, y, 0);

	private static void Tore(Node3D parent, float interieur, float exterieur, float y, Color couleur, float metal) =>
		Maille(parent, new TorusMesh { InnerRadius = interieur, OuterRadius = exterieur, Rings = 72, RingSegments = 12 }, couleur, metal)
			.Position = new Vector3(0, y, 0);

	private static void Anneau(Node3D parent, float interieur, float exterieur, float y, Color couleur)
	{
		for (var i = 0; i < 37; i++) Secteur(parent, i * Pas, interieur, exterieur, y, couleur);
	}

	/// <summary>Portion d'anneau plate, de la largeur d'une case.</summary>
	private static void Secteur(Node3D parent, float milieu, float interieur, float exterieur, float y, Color couleur)
	{
		const int Segments = 4;
		var outil = new SurfaceTool();
		outil.Begin(Mesh.PrimitiveType.Triangles);
		outil.SetNormal(Vector3.Up);
		for (var k = 0; k < Segments; k++)
		{
			var a = milieu - Pas / 2 + Pas * k / Segments;
			var b = milieu - Pas / 2 + Pas * (k + 1) / Segments;
			foreach (var sommet in new[] { Point(a, interieur, y), Point(a, exterieur, y), Point(b, exterieur, y), Point(a, interieur, y), Point(b, exterieur, y), Point(b, interieur, y) })
				outil.AddVertex(sommet);
		}
		Maille(parent, outil.Commit(), couleur);
	}
}
