using Cosmos.Kernel.System.Network;
using Cosmos.Kernel.System.Network.Protocols.IPv4.Dhcp;
using Cosmos.Kernel.System.Timers;
using Sys = Cosmos.Kernel.System;

namespace SiteOS;

/// <summary>Un système qui ne fait qu'une chose : servir la frise des inventions, et ne pas s'arrêter.</summary>
public class Kernel : Sys.Kernel
{
    private const int AttenteReseau = 2000; // millisecondes entre deux demandes d'adresse

    private Serveur? serveur;

    protected override void BeforeRun()
    {
        Console.WriteLine("SiteOS : la frise des inventions, sans systeme d'exploitation.");
        Site.Charger();
        Console.WriteLine(Site.Nombre + " fichiers charges.");

        if (NetworkManager.DeviceCount == 0)
        {
            Console.WriteLine("Aucune carte reseau : il faut une Intel E1000E ou une carte virtio.");
            Stop();
        }
    }

    // On boucle ici : Cosmos écrit sur le port série à chaque appel de Run, ce qui ralentit tout.
    protected override void Run()
    {
        while (true)
        {
            try
            {
                if (serveur is null) Brancher();
                else serveur.Tour();
            }
            catch (Exception e)
            {
                // Une erreur ne doit jamais éteindre le site : on la note et on continue.
                Console.WriteLine("Erreur : " + e.Message);
                TimerManager.Wait(100);
            }
        }
    }

    /// <summary>Demande une adresse tant qu'il le faut : le réseau peut arriver après nous.</summary>
    private void Brancher()
    {
        if (new DhcpClient().SendDiscoverPacket() == -1)
        {
            Console.WriteLine("Pas encore de reseau (DHCP), nouvel essai...");
            TimerManager.Wait(AttenteReseau);
            return;
        }

        var nouveau = new Serveur();
        nouveau.Demarrer();
        serveur = nouveau;
        Console.WriteLine("Carte " + NetworkManager.Name + ", adresse http://" + NetworkManager.Primary.IPConfig?.Address + "/");
    }
}
