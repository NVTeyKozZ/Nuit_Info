# La frise des inventions

## À l'attention du jury

L'équipe assume avoir utilisé l'IA. En effet, nous avons vu le résultat des autres équipes. Quelques prompts
et les voilà avec un site 3D. Alors que l'équipe se compose de L1. L'apprentissage a été le fer de lance du
projet. Apprendre le JSON, le HTML, les tests unitaires, l'intégration et autres. Je suis actuellement en train
de prompter Claude avec le soutien des autres et des idées folles. Je connais de nombreux domaines, dont le bas
niveau. D'où la raison d'un site bare metal. Cependant, la fatigue m'atteint, le moral descend. Et Toyota nous
détruit moralement. Nous sommes à bout. Bien que nous nous accrochions. Vous pouvez remonter au commit
[`d55d390`](https://github.com/NVTeyKozZ/Nuit_Info/commit/d55d390) où nous n'étions pas encore en train
de brute-forcer avec l'IA un site web. Ce site web ne sera pas parachevé, mais au moins achevé.

## Lancer (une seule commande)

Il faut [Docker](https://docs.docker.com/engine/install/) avec Compose, Internet, environ **8 Go de mémoire**
et 15 Go de disque.

    git clone https://github.com/NVTeyKozZ/Nuit_Info.git
    cd Nuit_Info
    docker compose up --build -d

La première construction est longue (téléchargements, dont un modèle d'IA de 1 Go).

## Ouvrir

**http://localhost:8000**

## Tester les easter eggs

1. Cliquer sur **🃏 Carte spéciale** en bas de la page (ces cartes se rencontrent aussi en naviguant).
2. Cliquer sur **Retourner la carte** : l'easter egg s'affiche dans la carte (ouvrir la page via `localhost`).
3. Recommencer : il y a trois portes.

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

[Réglages Docker et dépannage](doc/Docker.md) · [Résilience](doc/Resilience.md) ·
[Noyau bare metal](baremetal/README.md) ·
[Casino](easteregg/casino/README.md) · [GreenSkill](doc/GreenSkill.md) · [Tests](doc/Tests.md) ·
[Qualité](doc/Qualite.md) ·
[Version en ligne](doc/Pages.md)
