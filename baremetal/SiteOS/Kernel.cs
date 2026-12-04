using Cosmos.Kernel.System.Network;
using Cosmos.Kernel.System.Network.Protocols.IPv4.Dhcp;
using Sys = Cosmos.Kernel.System;

namespace SiteOS;

/// <summary>Un système qui ne fait qu'une chose : servir la frise des inventions.</summary>
public class Kernel : Sys.Kernel
{
    private readonly Serveur serveur = new();

    protected override void BeforeRun()
    {
        Console.WriteLine("SiteOS : la frise des inventions, sans systeme d'exploitation.");
        Site.Charger();
        Console.WriteLine(Site.Nombre + " fichiers charges.");

        if (NetworkManager.DeviceCount == 0 || new DhcpClient().SendDiscoverPacket() == -1)
        {
            Console.WriteLine("Pas de reseau : carte Intel E1000E ou virtio-net et un serveur DHCP sont necessaires.");
            Stop();
            return;
        }

        serveur.Demarrer();
        Console.WriteLine("Carte " + NetworkManager.Name + ", adresse http://" + NetworkManager.Primary.IPConfig?.Address + "/");
    }

    // On boucle ici : Cosmos écrit sur le port série à chaque appel de Run, ce qui ralentit tout.
    protected override void Run()
    {
        while (true) serveur.Tour();
    }
}
