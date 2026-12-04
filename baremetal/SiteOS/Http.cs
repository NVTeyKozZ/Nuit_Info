using System.Text;

namespace SiteOS;

/// <summary>Le strict minimum de HTTP : GET et HEAD, une requête par connexion.</summary>
public static class Http
{
    public static byte[] Repondre(string requete)
    {
        string[] ligne = requete.Split('\r')[0].Split(' ');
        if (ligne.Length < 2) return Texte("400 Bad Request", "Requête incompréhensible.", true);

        bool avecCorps = ligne[0] == "GET";
        if (!avecCorps && ligne[0] != "HEAD") return Texte("405 Method Not Allowed", "Seulement GET et HEAD.", true);

        string chemin = Uri.UnescapeDataString(ligne[1].Split('?')[0]);
        // Pour les surveillances automatiques (Docker, hébergeur).
        if (chemin == "/sante") return Texte("200 OK", "ok", avecCorps);

        // Depuis un terminal, les adresses courtes répondent en texte ; les fichiers restent accessibles.
        if (VientDUnTerminal(requete) && Terminal.Repondre(chemin, Entete(requete, "Host")) is { } reponse)
            return Assembler(reponse.Trouve ? "200 OK" : "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(reponse.Texte), avecCorps);

        byte[]? contenu = Site.Trouver(chemin);
        if (contenu is null) return Texte("404 Not Found", "Faites vos jeux, rien ne va plus : page introuvable.", avecCorps);

        return Assembler("200 OK", Type(chemin), contenu, avecCorps);
    }

    private static bool VientDUnTerminal(string requete)
    {
        string agent = Entete(requete, "User-Agent").ToLowerInvariant();
        return agent.StartsWith("curl/") || agent.StartsWith("wget");
    }

    private static string Entete(string requete, string nom)
    {
        foreach (string ligne in requete.Split("\r\n"))
        {
            if (ligne.Length > nom.Length && ligne[nom.Length] == ':' && ligne.Substring(0, nom.Length).ToLowerInvariant() == nom.ToLowerInvariant())
                return ligne.Substring(nom.Length + 1).Trim();
        }
        return "";
    }

    private static string Type(string chemin)
    {
        if (chemin == "/" || chemin.EndsWith(".html")) return "text/html; charset=utf-8";
        if (chemin.EndsWith(".css")) return "text/css; charset=utf-8";
        if (chemin.EndsWith(".js")) return "text/javascript; charset=utf-8";
        if (chemin.EndsWith(".json")) return "application/json; charset=utf-8";
        if (chemin.EndsWith(".md")) return "text/markdown; charset=utf-8";
        if (chemin.EndsWith(".png")) return "image/png";
        return "application/octet-stream";
    }

    private static byte[] Texte(string statut, string message, bool avecCorps) =>
        Assembler(statut, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(message + "\n"), avecCorps);

    private static byte[] Assembler(string statut, string type, byte[] contenu, bool avecCorps)
    {
        byte[] entete = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {statut}\r\nContent-Type: {type}\r\nContent-Length: {contenu.Length}\r\n" +
            "Server: SiteOS (Cosmos)\r\nX-Content-Type-Options: nosniff\r\nVary: User-Agent\r\n" +
            // Le navigateur redemande toujours : après une reconstruction, pas d'ancienne page.
            "Cache-Control: no-cache\r\nConnection: close\r\n\r\n");
        var reponse = new byte[entete.Length + (avecCorps ? contenu.Length : 0)];
        Array.Copy(entete, reponse, entete.Length);
        if (avecCorps) Array.Copy(contenu, 0, reponse, entete.Length, contenu.Length);
        return reponse;
    }
}
