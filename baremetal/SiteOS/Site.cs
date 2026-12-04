using System.IO;
using System.Reflection;

namespace SiteOS;

/// <summary>Les fichiers du site, embarqués dans le noyau. Seuls ceux-là peuvent être servis.</summary>
public static class Site
{
    private const string Prefixe = "site/";
    private static readonly Dictionary<string, byte[]> Fichiers = new();

    public static int Nombre => Fichiers.Count;

    public static void Charger()
    {
        Assembly assemblage = typeof(Site).Assembly;
        foreach (string nom in assemblage.GetManifestResourceNames())
        {
            if (!nom.StartsWith(Prefixe)) continue;
            using Stream flux = assemblage.GetManifestResourceStream(nom)!;
            var contenu = new byte[flux.Length];
            flux.ReadExactly(contenu);
            Fichiers["/" + nom.Substring(Prefixe.Length)] = contenu;
        }
    }

    public static byte[]? Trouver(string chemin) =>
        Fichiers.TryGetValue(chemin == "/" ? "/index.html" : chemin, out byte[]? contenu) ? contenu : null;
}
