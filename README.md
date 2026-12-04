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

<details>
<summary><strong>Pour en savoir plus</strong></summary>

L'architecture se composait avant tout de petits fichiers Markdown avec du JSON : un script Python devait
parser tout cela pour proposer un site web construit à partir de ressources statiques et produire des fichiers
statiques. Cependant, avec l'objectif d'accomplir les défis, nous avons décidé d'implémenter des easter eggs,
qui sont des pages web relevant des défis.

Ces pages web sont hébergées en dehors du site statique, pour explorer comment on embed une page web dans une
autre, et explorer aussi d'autres technologies. Notamment le C#, Blazor, Cosmos (un kit de développement pour
un kernel, dont un de nos membres est contributeur), Godot et 2dog (qui permet de contrôler Godot). Dans les
8 premières heures, cela a été respecté et les nombreux L1 ont acquis de grandes connaissances. Cependant, l'un
des deux L3 a dû partir, laissant la charge du projet sur les épaules de l'autre. Le projet a donc été poussé à
coup de Claude, en voyant notamment que les organisateurs encourageaient massivement l'usage de cette
technologie (défis IA contre IA, etc.).

Malgré cela, l'architecture, la conception C#, MCP et le choix des librairies ont été totalement humains. Tout
humain peut reprendre le code ou les projets Godot et les éditer sans l'aide d'IA.

</details>

## Quand quelque chose casse

| Panne ou entrée invalide | Réaction |
|---|---|
| Coupure réseau, serveur en erreur | trois essais, puis un message et un bouton « Réessayer » |
| Index, portes ou crédits mal formés | les entrées abîmées sont écartées, le reste s'affiche |
| Bibliothèques de mise en forme absentes | texte brut, jamais de HTML non nettoyé |
| `.json` d'article mal écrit | la génération s'arrête et nomme le fichier à corriger |
| Easter egg éteint | sa carte disparaît, puis revient quand il répond |
| Noyau muet (Docker) | la machine simulée est arrêtée puis relancée |
| Casino sans modèle d'IA, ou index illisible | croupier par mots-clés, paquet de cartes de secours |
| Rafale de connexions, requête démesurée | le noyau continue de répondre |

La page, le générateur et le casino ont des tests de ces cas ; le noyau est maltraité par `baremetal/tester.sh`.
Le chien de garde de Docker n'a été essayé qu'à la main.
Détails : [doc/Resilience.md](doc/Resilience.md).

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
