# SiteOS : le site sans système d'exploitation

Un noyau écrit en C# avec [CosmosOS](https://gocosmos.org) (gen3) : il démarre, obtient une adresse par
DHCP et sert la frise des inventions en HTTP. Les fichiers de `public/` sont rangés dans le noyau à la
compilation. Les easter eggs n'y sont pas : ils sont hébergés à part.

## Depuis un terminal

    curl localhost:8000                  # la liste des inventions
    curl localhost:8000/2009-bitcoin     # un article en Markdown (accents et majuscules facultatifs)
    curl localhost:8000/tag/ia           # recherche par mot-clé

Seuls `curl` et `wget` reçoivent ces réponses ; un navigateur voit la page. Les passages secrets
n'apparaissent pas dans le terminal.

## Construire et tester

    dotnet tool install -g Cosmos.Tools && cosmos install    # une seule fois
    ./construire.sh              # ISO x64 ; ./construire.sh arm64 pour ARM
    ./tester.sh x64              # carte Intel e1000e
    ./tester.sh x64-virtio       # carte virtio
    ./tester.sh arm64            # machine ARM virtuelle
    SANS_KVM=1 ./tester.sh x64-virtio   # émulation pure

Le test compare chaque fichier servi à l'original, vérifie les erreurs 404 et 405, six visiteurs
simultanés et soixante requêtes à la suite.

## Limites

- HTTP seulement (pas de HTTPS), GET et HEAD.
- La page charge `marked` et `DOMPurify` depuis un CDN : le navigateur du visiteur doit avoir Internet.
- Sans KVM, la carte e1000e répond en environ 6 s par requête : préférer virtio.
- Essayé dans QEMU uniquement, pas sur une vraie machine. UEFI x86 non testé.
- Après un changement dans `public/`, reconstruire l'ISO.

## Particularités de Cosmos contournées

- Un `TcpListener` n'attend qu'une connexion à la fois : le serveur en ouvre douze.
- Chaque appel de `Run()` écrit sur le port série : la boucle est à l'intérieur.
