# Docker : réglages détaillés

> Les images sont construites et les quatre services interrogés par GitHub Actions à chaque pull request
> vers `main` (`.github/workflows/docker.yml`). En cas d'erreur chez vous, voir le [dépannage](#dépannage).

Le démarrage en une commande est décrit dans le [README](../README.md).

## Configuration

### Modèle et jeux du casino

L'image `casino` construit les jeux Godot et télécharge le modèle d'IA toute seule. Si la construction des
jeux échoue (mémoire insuffisante), le casino démarre en mode texte et le journal de construction le dit.

### Frise consultée depuis une autre machine

Le casino ne s'affiche dans une carte que pour les adresses autorisées. Avant `docker compose up` :

    export CASINO_INTEGRATION="http://mon-serveur.example:8000"

Sinon, le lien « Ouvrir en grand » de la carte reste disponible.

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
| `rate limit exceeded` pendant l'image `site` | GitHub limite les téléchargements : attendre une heure, puis relancer |
| La construction échoue | relire le message ; vérifier Internet et l'espace disque ; `docker compose build --progress=plain site` |
| `permission denied` ou erreur 403 dans un conteneur | les fichiers copiés gardent leurs droits : `chmod -R a+rX .` puis `docker compose up --build -d` |
| `port is already allocated` | changer le port de gauche dans `compose.yaml` |
| `localhost:8000` ne répond pas | attendre un peu (la machine démarre), puis `docker compose logs site` |
| Pas de jeux 3D dans le casino | donner plus de mémoire à Docker (8 Go), puis `docker compose build --no-cache casino` |
| Articles remplacés par un chemin de fichier (Windows) | les liens symboliques n'ont pas été créés au clonage : cloner sous WSL2 |
