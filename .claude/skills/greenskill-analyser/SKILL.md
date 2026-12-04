---
name: greenskill-analyser
description: Réduit l'impact écologique d'un code (temps processeur, mémoire, réseau, stockage) avec des mesures avant et après. À utiliser quand l'utilisateur demande « réduis la consommation de … », « rends ce code plus sobre / plus vert / moins gourmand », demande une analyse d'éco-conception, ou appelle /greenskill-analyser sur un fichier, une fonction ou un dossier.
argument-hint: "[fichier, fonction ou dossier à analyser]"
---

# GreenSkill : analyser et réduire la consommation d'un code

Cible demandée : $ARGUMENTS

Si la cible est vide ou ambiguë, demander quelle portion de code analyser. Ne pas analyser tout un
dépôt sans qu'on le demande.

## Règles

1. **Mesurer avant de modifier.** Sans mesure, annoncer une hypothèse, pas un gain.
2. **Ne jamais inventer de chiffres** : ni watts, ni grammes de CO₂, ni pourcentages non mesurés.
3. **Le comportement ne change pas.** Les tests existants passent avant et après ; s'il n'y en a pas,
   écrire d'abord un test minimal de la portion visée.
4. **Garder le code lisible.** Un gain de 2 % qui rend le code obscur est refusé, et on le dit.
5. **Proposer, puis appliquer** : si le changement touche une interface, des données ou une dépendance,
   attendre l'accord avant de le faire.

## Méthode

1. **Délimiter** la portion de code, son point d'entrée et un jeu de données réaliste.
2. **Comprendre l'usage** : combien d'exécutions par jour, sur combien de machines. Un code lancé une
   fois par an ne mérite pas le même effort qu'une requête par seconde.
3. **Mesurer la référence** avec `scripts/mesurer.sh` (temps réel, temps processeur, mémoire maximale) :

       sh .claude/skills/greenskill-analyser/scripts/mesurer.sh -n 5 -- <commande>

   Pour le web, relever aussi le nombre de requêtes et les octets transférés.
4. **Chercher** les postes coûteux avec la grille de [references/grille.md](references/grille.md),
   dans cet ordre : travail inutile, complexité, entrées-sorties, mémoire, puis micro-optimisations.
5. **Classer** les pistes par gain attendu, effort et risque. Traiter d'abord la meilleure.
6. **Appliquer une piste à la fois**, relancer les tests, puis mesurer à nouveau avec la même commande
   et les mêmes données.
7. **Retirer** tout changement qui n'apporte pas de gain mesurable.

## Rapport à rendre

    ## GreenSkill : <cible>
    Usage supposé : <fréquence, volume>

    | Mesure (médiane de N)  | Avant | Après | Écart |
    |------------------------|-------|-------|-------|
    | Temps processeur (s)   |       |       |       |
    | Temps réel (s)         |       |       |       |
    | Mémoire maximale (Mo)  |       |       |       |
    | Octets transférés      |       |       |       |

    Changements appliqués : <un par ligne, avec le fichier>
    Pistes écartées : <et pourquoi>
    Limites de la mesure : <machine, bruit, données>

Retirer les lignes qui n'ont pas été mesurées. Si aucun gain n'est démontré, le dire clairement : c'est
un résultat valable.

## Énergie et CO₂

Le temps processeur et les octets sont de bons indicateurs, pas une mesure d'énergie. Ne parler
d'énergie que si le script en affiche une (compteurs matériels accessibles). Pour une estimation en CO₂,
donner la formule, la source du facteur d'émission et la date, et la présenter comme une estimation.
