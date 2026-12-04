# TheSite : héberger la frise des inventions avec Docker

> **Note :** ces images n'ont encore jamais été construites ni testées avec Docker. Les fichiers ont
> seulement été relus. En cas d'erreur, voir le [dépannage](#dépannage).

## Prérequis

- une machine Linux x86-64 de préférence (les autres n'ont pas été envisagées en détail) ;
- [Docker Engine](https://docs.docker.com/engine/install/) avec Docker Compose (`docker compose version`) ;
- Git, `curl` et un accès Internet (la construction télécharge les outils et les images de base) ;
- Python 3, seulement pour changer les adresses ou les articles.

## Démarrage

    git clone https://git.unistra.fr/nuitinfol1l3/thesite.git
    cd thesite

    # Modèle d'IA du casino (environ 1 Go)
    mkdir -p easteregg/casino/models
    curl -L -o easteregg/casino/models/qwen2.5-1.5b-instruct-q4_k_m.gguf \
      https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/qwen2.5-1.5b-instruct-q4_k_m.gguf

    docker compose up --build -d

La première construction est longue. Ouvrir ensuite http://localhost:8000.
Les services redémarrent seuls après une panne ou un redémarrage de la machine.

    docker compose ps              # état des services
    docker compose logs -f casino  # journal d'un service
    docker compose down            # tout arrêter

## Services

| Service | Adresse | Contenu |
|---|---|---|
| `site` | http://localhost:8000 | la frise, servie par [notre noyau](baremetal/README.md) dans QEMU |
| `casino` | http://localhost:5122 | [le Croupier](easteregg/casino/README.md) (Blazor) |
| `backrooms` | http://localhost:8043 | page statique |
| `greenskill` | http://localhost:8044 | page statique |

Pour la frise seule : `docker compose up --build -d site`.

La page charge deux bibliothèques depuis un CDN : le navigateur du visiteur doit avoir Internet.

## Essayer avec curl

    curl localhost:8000                  # la liste des inventions
    curl localhost:8000/2009-bitcoin     # un article en Markdown
    curl localhost:8000/tag/ia           # recherche par mot-clé

## Configuration

### Modèle du casino

Le dossier `easteregg/casino/models/` est monté dans le conteneur. Sans le modèle, le casino fonctionne,
mais le croupier répond par simples mots-clés. Créer le dossier avant le premier démarrage, même vide.

### Jeux 3D du casino (facultatif)

Sans eux, le casino reste en mode texte. Ils se construisent **sur la machine hôte, avant l'image** :
il faut le SDK .NET 10, l'éditeur Godot 4.7 .NET et plusieurs gigaoctets de mémoire libre.

    dotnet workload install wasm-tools
    GODOT=/chemin/vers/Godot_v4.7.2-stable_mono_linux.x86_64 easteregg/casino/CasinoGodot/construire.sh
    docker compose up --build -d casino

### KVM (accélère le service `site`)

Sans KVM, la machine est émulée : cela fonctionne, en plus lent. Sur un hôte Linux qui a `/dev/kvm`,
relever le numéro de son groupe :

    stat -c %g /dev/kvm

puis, dans `compose.yaml`, sous `site` (remplacer `104` par ce numéro) :

    devices: ["/dev/kvm"]
    group_add: ["104"]

Le conteneur ne tourne pas en administrateur : sans `group_add`, il peut rester en émulation sans le dire.

### Ports

Dans `compose.yaml`, changer seulement le nombre de **gauche** : `"80:8080"` publie le site sur le port 80.
Si le port d'un autre service que `site` change, mettre à jour son adresse (section suivante).

### Hébergement public

Les adresses des easter eggs disent `localhost` : la page les remplace par le nom de la machine qui sert la
frise. **Si les quatre services tournent sur la même machine avec les mêmes ports, il n'y a rien à changer.**

Sinon (autre machine, autre port, HTTPS) :

1. Modifier le champ `url` de ces fichiers :
   - `easteregg/casino/casino.json` (port 5122)
   - `easteregg/backroom/20..-Erreur.json` (port 8043)
   - `easteregg/greenskill/greenskill.json` (port 8044)

   Par exemple : `"url": "https://casino.mon-serveur.example"`.

2. Régénérer les ressources et reconstruire le site :

       python3 gen.py
       docker compose up --build -d site

Les services parlent seulement HTTP. Pour HTTPS, placer devant eux un proxy inverse (Caddy, nginx, Traefik) :

- utiliser alors des adresses `https://` pour **tous** les services, sinon le navigateur peut bloquer les liens
  proposés par la recherche ;
- autoriser les WebSockets vers le casino (nécessaires à Blazor) ;
- limiter les ports au proxy s'il tourne sur la même machine : `"127.0.0.1:8000:8080"`.

Le casino expose aussi un accès MCP (`/mcp`). Sur Internet, le protéger par une clé : ajouter sous `casino`
la ligne `environment: ["CASINO_MCP_CLE"]`, puis lancer `CASINO_MCP_CLE=une-longue-cle docker compose up -d`.

### Mettre à jour le contenu

Le contenu est copié dans les images. Après un `git pull` ou une modification :

    python3 gen.py                  # si des articles ont changé
    docker compose up --build -d

## Dépannage

| Problème | À essayer |
|---|---|
| La construction échoue | relire le message ; vérifier Internet et l'espace disque ; `docker compose build --progress=plain site` |
| `permission denied` ou erreur 403 dans un conteneur | les fichiers copiés gardent leurs droits : `chmod -R a+rX .` puis `docker compose up --build -d` |
| `port is already allocated` | changer le port de gauche dans `compose.yaml` |
| `localhost:8000` ne répond pas | attendre un peu (la machine démarre), puis `docker compose logs site` |
| Le croupier ne comprend que des mots-clés | vérifier le nom et la taille du fichier dans `easteregg/casino/models/`, puis `docker compose restart casino` |
| Pas de jeux 3D | les construire, puis reconstruire l'image `casino` |
| Articles remplacés par un chemin de fichier (Windows) | les liens symboliques n'ont pas été créés au clonage : cloner sous WSL2 |

## Pour aller plus loin

[Architecture](doc/Architecture.md) · [Tests](doc/Tests.md) · [Ressources](doc/Ressources.md) ·
[Qualité](doc/Qualite.md) · [GreenSkill](doc/GreenSkill.md)
