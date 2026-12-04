# Architecture

Le project est conçus par des L1 majoriterment.
Vous constaterez membre du jury que le project n'est pas très poussé.
Cella est bien normal car nous voulons que n'importe qui puisse l'aborder.


## articles

Les articles sont stockés dans le dosser "articles".
Ils se composent d'un fichier json et markdown homonime. 
Le json contient les inforamtion utile, image de prévisulation, titre, date et tags.
Le markdown est l'article en luis même. 
Le markdown est transpiler en html par un script js directement sur le cient.

Ce forma est prévut pour être utiliser par curl.

## page specifique

Les pages specifique sont stockées dans "easteregg".
Ces pages sont utiliser pour les défis et les eastereggs.
Elles ne peuvent pas être rendut par curl (pour l'instant).

## Indexage

Pas de server dynamique, un genre de majax directmeent qui tape dans un "json master".
Ce json master est générée par un script. Puis le Js client utilise le json master pour fetch les pages demander.

## Organisation des fichiers

- images: Contient toutes les images utilisers
- articles : Contien `json` + `md`
- easteregg
    - page easter egg avec un seul `json`
- doc: contient la documentation
- public: page html static et js client
    - resource: contient les fichiers `master.json` et symlink pour md de article
