using Godot;
using System.Collections.Generic;

/// <summary>Charge la scène demandée par la page Blazor et lui transmet les tirages.</summary>
public partial class Principal : Node2D
{
    private static readonly Dictionary<string, string> Scenes = new()
    {
        ["roulette"] = "res://scenes/roulette.tscn",
    };

    private readonly bool web = OS.HasFeature("web");
    private string jeuActif = "";
    private Jeu scene;
    private int dernierNumero;
    private Label accueil;

    public override void _Ready()
    {
        accueil = new Label
        {
            Text = "♠  Choisissez un jeu  ♠",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(0, 160),
            Size = new Vector2(640, 40),
        };
        accueil.AddThemeFontSizeOverride("font_size", 30);
        AddChild(accueil);
        if (web) JavaScriptBridge.Eval("window.parent.postMessage({type:'casino-pret'}, location.origin)", true);
    }

    public override void _Process(double delta)
    {
        if (!web) return;
        var message = JavaScriptBridge.Eval("window.casinoFile.shift() || ''", true).AsString();
        if (message.Length > 0) Recevoir(message);
    }

    // Dans l'éditeur (hors navigateur) : touche 1 pour essayer la roulette.
    public override void _UnhandledKeyInput(InputEvent evenement)
    {
        if (web || evenement is not InputEventKey { Pressed: true, Keycode: Key.Key1 }) return;
        Afficher("roulette");
        scene.Jouer([(int)(GD.Randi() % 37)], 5);
    }

    private void Recevoir(string json)
    {
        var etat = Json.ParseString(json).AsGodotDictionary();
        var jeu = etat["jeu"].AsString();
        var nouveau = jeu != jeuActif;
        Afficher(jeu);
        if (scene is null) return;

        var resultat = etat["resultat"];
        if (resultat.VariantType == Variant.Type.Dictionary)
        {
            var r = resultat.AsGodotDictionary();
            var numero = r["numero"].AsInt32();
            if (!nouveau && numero == dernierNumero) return;
            dernierNumero = numero;
            var valeurs = r["tirage"].AsGodotArray();
            var tirage = new int[valeurs.Count];
            for (var i = 0; i < tirage.Length; i++) tirage[i] = valeurs[i].AsInt32();
            scene.Jouer(tirage, r["net"].AsInt32());
        }
        else scene.Preparer(etat["carte"].AsInt32());
    }

    private void Afficher(string jeu)
    {
        if (jeu == jeuActif) return;
        jeuActif = jeu;
        scene?.QueueFree();
        scene = null;
        if (Scenes.TryGetValue(jeu, out var chemin))
        {
            scene = GD.Load<PackedScene>(chemin).Instantiate<Jeu>();
            AddChild(scene);
        }
        accueil.Visible = scene is null;
    }
}
