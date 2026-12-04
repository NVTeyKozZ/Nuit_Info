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
    private const int Places = 48;            // connexions pouvant arriver en même temps ; à 12, une rafale en perdait
    private const int VisiteursMax = 64;      // au-delà, le plus ancien laisse sa place
    private const int ToursMax = 20000 / Pause; // durée maximale d'une visite, même bavarde

    private sealed class Visiteur(TcpClient client)
    {
        public readonly TcpClient Client = client;
        public readonly StringBuilder Requete = new();
        public int Attente;
        public int Age;
    }

    // Dans Cosmos, un écouteur n'attend qu'une connexion à la fois : on en ouvre plusieurs.
    private readonly TcpListener[] ecoutes = new TcpListener[Places];
    private readonly List<Visiteur> visiteurs = new();
    private readonly byte[] tampon = new byte[1024];

    public void Demarrer()
    {
        for (int i = 0; i < Places; i++) Ouvrir(i);
    }

    private void Ouvrir(int place)
    {
        ecoutes[place] = new TcpListener(IPAddress.Any, 80);
        ecoutes[place].Start();
    }

    public void Tour()
    {
        for (int i = 0; i < Places; i++) Accueillir(i);

        for (int i = visiteurs.Count - 1; i >= 0; i--)
        {
            try
            {
                if (++visiteurs[i].Age < ToursMax && !Ecouter(visiteurs[i])) continue;
            }
            catch (Exception e)
            {
                Console.WriteLine("Visiteur perdu : " + e.Message);
            }
            Raccrocher(i);
        }

        TimerManager.Wait(Pause);
    }

    private void Accueillir(int place)
    {
        try
        {
            if (!ecoutes[place].Pending()) return;
            if (visiteurs.Count >= VisiteursMax) Raccrocher(0);
            visiteurs.Add(new Visiteur(ecoutes[place].AcceptTcpClient()));
        }
        catch (Exception e)
        {
            // Un écouteur abîmé est remplacé, pour ne pas perdre sa place pour toujours.
            Console.WriteLine("Ecouteur relance : " + e.Message);
            Ouvrir(place);
        }
    }

    private void Raccrocher(int i)
    {
        Visiteur v = visiteurs[i];
        visiteurs.RemoveAt(i);
        try
        {
            v.Client.Close();
        }
        catch (Exception e)
        {
            Console.WriteLine("Fermeture difficile : " + e.Message);
        }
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
