# Résilience : que se passe-t-il quand ça casse ?

## Dans la page (`public/artical-handler.js`)

| Panne | Réaction |
|---|---|
| Coupure courte, erreur du serveur | trois essais (pauses de 0,5 s puis 1,5 s, 8 s au plus par essai). Un fichier absent (404) n'est pas redemandé |
| Index illisible | message et bouton « Réessayer » ; nouvel essai automatique ensuite |
| Article illisible | message et bouton « Réessayer » ; un article déjà lu reste disponible |
| `marked` ou `DOMPurify` absents ou lents | après 3 s au plus, texte brut (jamais de HTML non nettoyé) et bouton « Réessayer » ; mise en forme refaite s'ils arrivent en retard |
| Easter egg éteint puis rallumé | portes revérifiées toutes les 30 s, au retour du réseau et de l'onglet ; la carte regardée n'est pas retirée sous les yeux du visiteur |
| Adresse `#…` mal recopiée | la frise s'ouvre quand même |

Un onglet caché ne vérifie rien.

## Dans le noyau (`baremetal/`)

Reprise du DHCP, erreurs attrapées pour chaque visiteur, 64 visiteurs au plus, page de santé `/sante`
(voir le [README du noyau](../baremetal/README.md)).

## Dans Docker

- `restart: unless-stopped` : un service qui s'arrête est relancé.
- Chaque image a un contrôle de santé, visible avec `docker compose ps`, avec les seuls outils déjà présents.
- Docker ne relance pas un conteneur simplement « unhealthy ». Pour le noyau, un chien de garde
  (`docker/demarrer-siteos.sh`) arrête la machine simulée s'il reste muet environ deux minutes (après trois
  minutes de démarrage) ; Docker la relance alors. Les trois autres services n'ont pas ce chien de garde.
- Journaux limités à 3 fichiers de 10 Mo par service.

## Essayer

    docker compose stop backrooms     # sa carte disparaît de la frise en moins d'une minute
    docker compose start backrooms    # elle revient

Pour la page seule : dans les outils du navigateur, bloquer `cdn.jsdelivr.net`, puis recharger.

## Ce qui reste fragile

- Les deux bibliothèques viennent toujours d'un CDN : sans lui, pas de mise en forme.
- Sans le serveur de la frise, un rechargement de la page échoue : rien n'est gardé hors ligne.
- Les quatre services tournent sur une seule machine.
