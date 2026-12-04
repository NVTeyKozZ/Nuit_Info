# Quality Gate

La pipeline est `.github/workflows/appeler-tps-challenge.yml`. Elle appelle l'usine qualité du défi,
qui lance les tests, le scan SonarCloud avec son Quality Gate, et l'audit des dépendances.

**Ne pas modifier ce fichier** : toute différence avec la version générée à l'inscription disqualifie.
Les seuils et exclusions ne sont pas réglables.

## GitLab vers GitHub

La pipeline ne tourne que sur GitHub, au `push` sur `main`. Pour garder GitLab comme dépôt de travail :

1. créer le dépôt GitHub public déclaré à l'inscription ;
2. y ajouter le secret `SONAR_TOKEN` (Settings, Secrets and variables, Actions) ;
3. dans GitLab : Settings, Repository, Mirroring repositories, direction *Push*, avec un jeton GitHub
   autorisé à écrire le contenu et les workflows. Ne jamais commiter ce jeton.

La règle du défi demande de protéger `main` sur GitHub. Une protection qui exige une pull request
bloquerait le miroir : vérifier le premier envoi.
