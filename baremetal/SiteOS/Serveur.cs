using System.Net;
using System.Net.Sockets;
using System.Text;
using Cosmos.Kernel.System.Timers;

namespace SiteOS;

/// <summary>
/// Sert plusieurs visiteurs sans threads : à chaque tour, on regarde qui a envoyé quelque chose.
/// </summary>
public class Serveur
{
    private const int Pause = 5;              // millisecondes entre deux tours
    private const int Patience = 3000 / Pause; // tours avant de raccrocher à un visiteur muet
    private const int Morceau = 1024;
    private const int RequeteMax = 4096;
    private const int Places = 12;            // connexions pouvant arriver en même temps

    private sealed class Visiteur(TcpClient client)
    {
        public readonly TcpClient Client = client;
        public readonly StringBuilder Requete = new();
        public int Attente;
    }

    // Dans Cosmos, un écouteur n'attend qu'une connexion à la fois : on en ouvre plusieurs.
    private readonly TcpListener[] ecoutes = new TcpListener[Places];
    private readonly List<Visiteur> visiteurs = new();
    private readonly byte[] tampon = new byte[1024];

    public void Demarrer()
    {
        for (int i = 0; i < Places; i++)
        {
            ecoutes[i] = new TcpListener(IPAddress.Any, 80);
            ecoutes[i].Start();
        }
    }

    public void Tour()
    {
        foreach (TcpListener ecoute in ecoutes)
            if (ecoute.Pending()) visiteurs.Add(new Visiteur(ecoute.AcceptTcpClient()));

        for (int i = visiteurs.Count - 1; i >= 0; i--)
        {
            try
            {
                if (!Ecouter(visiteurs[i])) continue;
            }
            catch (Exception e)
            {
                Console.WriteLine("Visiteur perdu : " + e.Message);
            }
            visiteurs[i].Client.Close();
            visiteurs.RemoveAt(i);
        }

        TimerManager.Wait(Pause);
    }

    /// <summary>Vrai quand la conversation est terminée.</summary>
    private bool Ecouter(Visiteur v)
    {
        NetworkStream flux = v.Client.GetStream();
        if (!flux.DataAvailable) return ++v.Attente > Patience;

        int lus = flux.Read(tampon, 0, tampon.Length);
        if (lus <= 0) return true;
        v.Requete.Append(Encoding.ASCII.GetString(tampon, 0, lus));
        string requete = v.Requete.ToString();
        if (!requete.Contains("\r\n\r\n")) return requete.Length > RequeteMax;

        byte[] reponse = Http.Repondre(requete);
        for (int debut = 0; debut < reponse.Length; debut += Morceau)
            flux.Write(reponse, debut, Math.Min(Morceau, reponse.Length - debut));
        Console.WriteLine(requete.Split('\r')[0]);
        return true;
    }
}
