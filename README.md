# La frise des inventions

## Lancer (une seule commande)

Il faut [Docker](https://docs.docker.com/engine/install/) avec Compose, Internet, environ **8 Go de mémoire**
et 15 Go de disque.

    git clone https://git.unistra.fr/nuitinfol1l3/thesite.git
    cd thesite
    docker compose up --build -d

La première construction est longue (téléchargements, dont un modèle d'IA de 1 Go).

## Ouvrir

**http://localhost:8000**

## Tester les easter eggs

1. Cliquer sur **🃏 Carte spéciale** en bas de la page (ces cartes se rencontrent aussi en naviguant).
2. Cliquer sur **Retourner la carte**, puis sur **Entrer**.
3. Recommencer : il y a trois portes. Le carnet sous l'article compte celles que vous avez ouvertes.

## Ce qui tourne

| Service | Adresse | Contenu |
|---|---|---|
| `site` | http://localhost:8000 | la frise, servie par **notre noyau bare metal** (C#, CosmosOS) dans une machine simulée |
| `casino` | http://localhost:5122 | easter egg : croupier IA local et jeux 3D Godot |
| `backrooms` | http://localhost:8043 | easter egg : LIMINA |
| `greenskill` | http://localhost:8044 | easter egg : le skill d'IA GreenSkill (2033) |

La frise se lit aussi dans un terminal : `curl localhost:8000`

## Arrêter

    docker compose down

## Pour en savoir plus

[Réglages Docker et dépannage](doc/Docker.md) · [Noyau bare metal](baremetal/README.md) ·
[Casino](easteregg/casino/README.md) · [GreenSkill](doc/GreenSkill.md) · [Tests](doc/Tests.md) ·
[Qualité](doc/Qualite.md)
