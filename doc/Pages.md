# Version en ligne (GitHub Pages)

Une version minimale du site est publiée sur GitHub Pages : la frise, la recherche, les articles et les
crédits. **Les easter eggs n'y sont pas**, car ils ont besoin de serveurs. Pour tout voir, il faut
`docker compose up` (voir le [README](../README.md)).

Adresse prévue : <https://nvteykozz.github.io/Nuit_Info/>

## Réglage à faire une seule fois, à la main

Sur GitHub, dépôt `NVTeyKozZ/Nuit_Info` : **Settings → Pages → Build and deployment → Source :
GitHub Actions**. Sans ce réglage, le déploiement échoue.

## Quand le site est-il publié ?

`.github/workflows/pages.yml` se lance à chaque `push` sur la branche `main` de GitHub, donc à la fusion
d'une pull request `dev` vers `main` (voir [Qualité](Qualite.md)). On peut aussi le relancer à la main :
onglet **Actions → Pages → Run workflow**, sur `main`.

## Construire et essayer chez soi

    python3 construire_pages.py
    python3 -m http.server 8080 --directory _site

Puis ouvrir http://localhost:8080. Le dossier `_site` n'est pas commité.

## Ce que fait `construire_pages.py`

1. il copie `articles/` et `public/` dans un dossier temporaire, sans `easteregg/` ;
2. il enlève le bouton « Carte spéciale », la phrase de « À propos » et la fin de l'article GreenSkill qui
   annonce l'archive scellée ;
3. il lance `gen.py` sur cette copie : `passages.json` est vide et les crédits des easter eggs disparaissent ;
4. il écrit le résultat dans `_site/`, avec de vrais fichiers à la place des liens symboliques.

Si l'un des textes à enlever est modifié, la construction (et les tests) échouent : il faut alors mettre à
jour la liste `A_RETIRER` en haut du script.

Le code JavaScript et la feuille de style sont copiés tels quels : le code des cartes spéciales reste
présent, mais il ne sert pas avec une liste vide.
