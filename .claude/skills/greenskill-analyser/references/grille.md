# Grille d'analyse, du plus rentable au moins rentable

## 1. Travail inutile
- calcul refait à chaque appel alors que le résultat ne change pas (mettre en cache, sortir de la boucle)
- attente active, interrogation répétée d'une ressource (préférer un événement ou un délai croissant)
- code ou dépendance chargé mais jamais utilisé
- journalisation abondante dans un chemin fréquent

## 2. Complexité
- recherche linéaire dans une boucle (utiliser un dictionnaire ou un ensemble)
- tri ou copie répétés ; concaténation de chaînes dans une boucle
- requêtes en « N + 1 » (regrouper)

## 3. Entrées-sorties et réseau
- fichiers lus plusieurs fois ; données chargées en entier alors qu'une partie suffit (flux, pagination)
- réponses non compressées, sans en-têtes de cache
- images trop grandes ou dans un format lourd ; polices et bibliothèques externes superflues

## 4. Mémoire
- collections qui grossissent sans limite ; copies intermédiaires
- structures plus lourdes que nécessaire

## 5. Selon le langage
- **JavaScript** : écouteurs et minuteries jamais retirés ; manipulations du DOM en boucle ; animations
  qui tournent hors écran ; respecter `prefers-reduced-motion`
- **Python** : générateurs plutôt que listes ; fonctions intégrées et bibliothèque standard
- **C#** : allocations dans les chemins chauds, `StringBuilder`, `Span`, asynchrone pour les attentes
- **SQL** : index sur les colonnes filtrées, ne sélectionner que les colonnes utiles
- **Docker et CI** : images plus petites, cache des dépendances, tâches déclenchées seulement si utile

## 6. Pièges
- paralléliser peut réduire le temps réel tout en **augmentant** la consommation
- un cache coûte de la mémoire : vérifier qu'il est réellement relu
- un modèle d'IA plus gros n'est pas gratuit : prendre le plus petit qui répond au besoin
