# Génération automatique des ressources

À chaque push sur `main`, GitLab (`.gitlab-ci.yml`) lance `python3 gen.py`, puis recommite
`public/resource` s'il a changé. Il n'est donc plus nécessaire de lancer le script à la main.

## Mise en place, une seule fois

1. GitLab : Settings, Access tokens. Créer un jeton de projet, rôle *Maintainer*, droit `write_repository`.
2. Settings, CI/CD, Variables : ajouter `RESSOURCES_TOKEN` avec ce jeton, *Masked* et *Protected*.
3. Si `main` est protégée, vérifier que les Maintainers peuvent y pousser.

Sans ce jeton, le pipeline génère les ressources en artefact et signale seulement qu'elles sont périmées.

## Au quotidien

Après un push qui modifie un article, faire `git pull` avant le push suivant : le robot a pu ajouter un commit.
Le miroir transmet ce commit à GitHub comme les autres.
