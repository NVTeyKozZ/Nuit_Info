using System.Text;

namespace SiteOS;

/// <summary>La frise pour curl : la liste, la recherche par mot-clé et les articles en Markdown.</summary>
public static class Terminal
{
    public record Reponse(bool Trouve, string Texte);

    private record Article(string Nom, string Annee, string Titre, string[] Mots);

    /// <summary>Null quand le chemin désigne un fichier du site : il est alors servi tel quel.</summary>
    public static Reponse? Repondre(string chemin, string hote)
    {
        hote = HoteSur(hote);
        string demande = chemin.Trim('/');
        if (demande.Length == 0) return Liste(Lire(), "La frise des inventions", hote);
        if (demande.StartsWith("tag/")) return Recherche(demande.Substring(4), hote);
        if (Site.Trouver(chemin) is not null) return null;

        if (demande.EndsWith(".md")) demande = demande.Substring(0, demande.Length - 3);
        foreach (Article article in Lire())
        {
            if (Simplifier(article.Nom) == Simplifier(demande) && Site.Trouver("/resource/" + article.Nom + ".md") is { } texte)
                return new Reponse(true, Encoding.UTF8.GetString(texte).TrimEnd() + "\n");
        }
        return new Reponse(false, $"Faites vos jeux, rien ne va plus : « {demande} » est introuvable.\nLa liste : curl {hote}\n");
    }

    private static Reponse Recherche(string mot, string hote)
    {
        string cherche = Simplifier(mot.TrimStart('#'));
        var trouves = new List<Article>();
        foreach (Article article in Lire())
        {
            foreach (string tag in article.Mots)
            {
                if (cherche.Length > 0 && Simplifier(tag).StartsWith(cherche))
                {
                    trouves.Add(article);
                    break;
                }
            }
        }
        if (trouves.Count == 0) return new Reponse(false, $"Rien sous le mot-clé « {mot} ».\nLa liste : curl {hote}\n");
        return Liste(trouves, "Mot-clé : " + mot, hote);
    }

    private static Reponse Liste(List<Article> articles, string titre, string hote)
    {
        var texte = new StringBuilder(titre).Append("\n\n");
        foreach (Article article in articles)
            texte.Append("  ").Append(article.Annee).Append("  ").Append(article.Titre.PadRight(34))
                 .Append(" curl ").Append(hote).Append('/').Append(article.Nom).Append('\n');
        texte.Append("\nChercher par mot-clé : curl ").Append(hote).Append("/tag/ia\n");
        return new Reponse(true, texte.ToString());
    }

    private static List<Article> Lire()
    {
        var articles = new List<Article>();
        byte[]? index = Site.Trouver("/resource/index.tsv");
        if (index is null) return articles;
        foreach (string ligne in Encoding.UTF8.GetString(index).Split('\n'))
        {
            string[] champs = ligne.Split('\t');
            if (champs.Length == 4) articles.Add(new Article(champs[0], champs[1], champs[2], champs[3].Split(',')));
        }
        return articles;
    }

    /// <summary>Minuscules et sans accents, à la main : le noyau n'a pas les tables de langues.</summary>
    private static string Simplifier(string mot)
    {
        const string accents = "àâäçéèêëîïôöùûüÀÂÄÇÉÈÊËÎÏÔÖÙÛÜ";
        const string simples = "aaaceeeeiioouuuaaaceeeeiioouuu";
        var resultat = new StringBuilder();
        foreach (char c in mot)
        {
            int i = accents.IndexOf(c);
            resultat.Append(i >= 0 ? simples[i] : c is >= 'A' and <= 'Z' ? (char)(c + 32) : c);
        }
        return resultat.ToString();
    }

    /// <summary>L'en-tête Host est recopié dans la réponse : on n'y accepte que les caractères d'une adresse.</summary>
    private static string HoteSur(string hote)
    {
        if (hote.Length == 0 || hote.Length > 80) return "localhost";
        foreach (char c in hote)
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('.' or ':' or '-' or '[' or ']')) return "localhost";
        return hote;
    }
}
