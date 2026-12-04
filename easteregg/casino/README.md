# Le Croupier

Casino à jetons fictifs : un croupier IA local, des jeux dont les règles sont côté serveur,
et un point d'accès MCP pour qu'une IA externe lise le site et joue à votre table.

## Lancer

Il faut le SDK .NET 10 et le modèle (environ 1 Go, hors Git) :

    mkdir -p models
    curl -L -o models/qwen2.5-1.5b-instruct-q4_k_m.gguf \
      https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/qwen2.5-1.5b-instruct-q4_k_m.gguf
    dotnet run --project Casino.Server --launch-profile http

Ouvrir http://localhost:5122. Sans modèle, le croupier répond par simples mots-clés.
Les jeux se choisissent dans le menu déroulant ou en le demandant au croupier.

## Jeux Godot

Cinq scènes 3D (`CasinoGodot/`, C#), exportées pour le navigateur par [2dog](https://2dog.dev) et
affichées dans la page. Le serveur tire les résultats, Godot les anime. À construire avant de lancer le serveur :

    dotnet workload install wasm-tools
    GODOT=/chemin/vers/Godot_v4.7.2-stable_mono_linux.x86_64 CasinoGodot/construire.sh

Sans cette construction, la page fonctionne en mode texte.

    scenes/principal.tscn        charge le jeu demandé par la page
    scenes/<jeu>.tscn            un jeu : décor, caméra, objets et interface, en nodes
    scenes/composants/           décor, carte à deux faces, rouleau et ses symboles
    scripts/                     animation seulement ; les résultats viennent du serveur

Dans l'éditeur, ouvrir une scène de jeu et passer sur l'onglet 3D. Les scripts retrouvent les nodes
par leur nom : les renommer demande de mettre à jour le script.

## L'IA

Qwen2.5 1.5B exécuté sur CPU par LLamaSharp. Une grammaire GBNF l'oblige à répondre en JSON
avec une action prise dans la liste des jeux. Si le modèle manque une demande explicite,
une détection par mots-clés prend le relais. Le croupier mise à la demande (« mise 5 sur rouge ») seulement si la case d'autorisation est cochée.
L'ordre de mise est reconnu par une règle fixe, pas par le modèle : montant et choix viennent du joueur.

## Duel de bluff contre l'IA

Une carte chacun, la plus haute gagne. Entrée 2 jetons ; une mise porte l'enjeu à 7, l'adversaire suit ou se couche.
L'adversaire est un algorithme (`Casino.Server/Jeux/Duel.cs`), pas le modèle de langage : il estime la fréquence
à laquelle vous misez ou vous couchez selon la force de votre carte, puis choisit le coup au meilleur gain moyen,
avec un peu de hasard. Il ne voit jamais votre carte pendant la main.

## Le croupier menteur

Trois articles sur des inventions, un seul faux. Les vrais viennent de `public/resource/master.json`
(lu au démarrage ; lancer `python3 gen.py` après un ajout), les faux de `Casino.Server/Paquets/faux-articles.json`.
Les articles fictifs du site, sans date valide ou datés du futur, sont écartés. Si l'index est illisible,
le paquet `agi.json` sert de secours.

L'adversaire est un algorithme : il ressert les pièges qui vous ont eu, place le bluff là où vous accusez
le moins, et donne un conseil qui devient un piège si vous avez tendance à le suivre.

## MCP (transport HTTP)

Point d'accès : `http://localhost:5122/mcp`. Avec Claude Code :

    claude mcp add --transport http casino http://localhost:5122/mcp

Puis, par exemple : « Rejoins la table ABCD2345, lance la roulette et mise 5 sur rouge ».

| Tool | Effet |
|---|---|
| `lister_articles`, `lire_article` | lecture des articles du site |
| `lister_jeux`, `etat_table` | lecture du casino |
| `creer_table` | nouvelle table réservée à l'IA |
| `lancer_jeu` | affiche un jeu sur la page du joueur |
| `miser` | mise et tire le résultat |

## Sécurité

- Miser à la table d'un joueur exige une case cochée sur sa page (et son code pour MCP).
- Liste fermée de jeux et de choix, mise plafonnée à 25, hasard côté serveur.
- `lire_article` n'accepte qu'un slug présent dans la liste ; le texte est signalé comme donnée.
- 120 requêtes par minute et par adresse sur `/mcp`.
- Clé facultative : lancer avec `CASINO_MCP_CLE=secret`, puis ajouter au client
  `--header "Authorization: Bearer secret"`.
