# Quality Gate

La pipeline est `.github/workflows/appeler-tps-challenge.yml`. Elle appelle l'usine qualité du défi,
qui lance les tests, le scan SonarCloud avec son Quality Gate, et l'audit des dépendances.

**Ne pas modifier ce fichier** : toute différence avec la version générée à l'inscription disqualifie.
Les seuils et exclusions ne sont pas réglables.

## GitLab vers GitHub

La pipeline du défi ne tourne que sur GitHub, au `push` sur `main`, branche protégée.

    GitLab main  ->  job miroir-github  ->  GitHub dev  ->  pull request  ->  GitHub main

Mise en place :

1. GitHub : créer un jeton *fine-grained* limité à ce dépôt, droits *Contents* et *Workflows* en écriture.
2. GitLab : Settings, CI/CD, Variables : `MIROIR_GITHUB_TOKEN`, *Masked* et *Protected*. Ne jamais le commiter.
3. GitLab : supprimer l'ancien miroir (Settings, Repository, Mirroring repositories).
4. GitHub : secret `SONAR_TOKEN` pour la pipeline.

À chaque livraison : sur GitHub, ouvrir une pull request `dev` vers `main` et fusionner par *merge commit*.
Ne rien commiter directement sur `dev` : le job refuserait ensuite d'écraser ces commits.

## Analyse des pull requests

`.github/workflows/analyse-pr.yml` lance les tests et l'analyse SonarCloud, couverture comprise, sur chaque
pull request vers `main`. Dans SonarCloud, *Administration*, *Analysis Method* : laisser **Automatic
Analysis désactivée** en permanence. Activée, elle ignore la couverture et fait échouer le scan de `main`.

Ce workflow installe les paquets Python depuis `.github/pip-verrou.txt` (versions et empreintes). Après un
changement de `requirements.txt` : `pip-compile --generate-hashes --strip-extras -o .github/pip-verrou.txt requirements.txt`.
