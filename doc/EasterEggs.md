# Les portes secrètes

## Les rencontrer

Chaque easter egg dont le serveur répond apparaît dans la frise, à sa date, sous la forme d'une
**carte spéciale** à retourner. Le bouton 🃏 *Carte spéciale* saute de l'une à l'autre.

## Par la recherche

Chercher un mot secret propose aussi la porte, si le serveur de l'easter egg répond.

| Porte | Mots secrets |
|---|---|
| Atelier GreenSkill (port 8044) | feuille, greenskill |
| LIMINA, les backrooms (port 8043) | porte, backrooms, invention |
| Le Croupier (port 5122) | casino, jeu, mcp, 777 |

Dans les adresses, `localhost` est remplacé par le nom de la machine qui sert la frise : un visiteur venu
d'ailleurs atteint ainsi les portes lancées à côté du site (`docker compose up`).

Point de départ : l'article GreenSkill (2033). Chaque easter egg décrit sa porte dans son `.json`
(`url`, `tags`, `description`, `date`) ; après un changement, lancer `python3 gen.py`.

**Solutions** : ce fichier les donne. Le retirer d'un dépôt public si les joueurs peuvent le lire.
