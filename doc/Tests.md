# Tests unitaires

| Suite | Commande | Tests | Comptée par la pipeline |
|---|---|---|---|
| Python (`tests/`) | `pip install -r requirements.txt` puis `pytest --cov=gen --cov=construire_pages --cov-branch` | 30 (couverture 100 %) | oui |
| JavaScript (`tests/js/`) | `npm install` puis `npm test` | 78 | oui |
| C# (`easteregg/casino/Casino.Tests`) | `dotnet test easteregg/casino/Casino.Tests` | 118 (lignes 100 %, branches 97 %, avec le modèle) | non (C# non pris en charge) |

## Faits

### Génération de l'index (`gen.py`)
- chaque article est dans `master.json` ; type `article` par défaut
- lien symbolique relatif vers chaque Markdown et chaque image d'article ; accents conservés
- `.json` sans `.md` et `.md` sans `.json` signalés
- ancienne sortie remplacée (dossier, fichier ou lien) sans effacer la cible d'un lien
- entrée invalide (JSON mal écrit, mauvais encodage, mauvaise forme) : la génération s'arrête et nomme le fichier
- lancement direct, avec le dossier du site en argument facultatif

### Version GitHub Pages (`construire_pages.py`)
- aucun fichier, passage ni crédit d'easter egg ; plus de « Carte spéciale » dans la page
- uniquement de vrais fichiers ; sources non modifiées ; ancienne construction effacée
- texte à retirer introuvable : la construction s'arrête
- la frise marche sans le bouton ni les easter eggs

### Pont page / jeu Godot (`casino.js`)
- état transmis à l'iframe, renvoyé quand le jeu est prêt
- messages d'une autre origine, fenêtre ou forme ignorés ; iframe absente tolérée

### Casino (C#)
- couverture : `dotnet test easteregg/casino/Casino.Tests --collect:"XPlat Code Coverage"` ; sans le fichier du modèle, un test est ignoré et la partie qui appelle le modèle n'est pas couverte
- pages Blazor jouées sans navigateur (bUnit) ; outils MCP appelés directement
- ordres de mise reconnus ; questions, refus et ambiguïtés ignorés
- mises invalides refusées sans coût ; solde cohérent ; historique limité ; codes de table uniques
- duel : phases, paiements, apprentissage de l'IA, main non abandonnable
- croupier menteur : un seul bluff, thèmes distincts, conseil piégé, paiement
- sécurité : pas de chemin libre, pas de mise par l'IA sans accord
- croupier sans modèle : jeux reconnus par mots-clés, message trop long coupé
- serveur complet : clé `CASINO_MCP_CLE` exigée sur `/mcp`, refus au-delà de 120 appels par minute

### Front (`public/`)
- frise triée par date, page secrète ignorée, lien direct par `#nom`
- curseur, boutons, flèches du clavier et tirage au hasard
- mots-clés et inventions voisines ; HTML nettoyé
- article ou index absent toléré ; menu et fenêtres
- pannes : nouveaux essais, bouton « Réessayer », texte brut sans les bibliothèques, portes rallumées ou éteintes
- recherche par mot-clé, passages secrets proposés seulement si leur serveur répond, licences

- cartes spéciales : rencontre, retournement, easter egg affiché dedans

### Entrées invalides et pannes simulées
- index, portes et crédits mal formés : écartés sans planter la page
- casino sans index lisible : il démarre avec le paquet de secours

### Casino, côté navigateur
- fenêtre de reconnexion Blazor : états, reprise, rechargement, serveur injoignable

## À faire
- [ ] scripts Godot : non testés
