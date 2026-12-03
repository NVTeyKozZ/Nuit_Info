from pathlib import Path
import os
# TODO prendre l'emplacement du fichier python et pas le current (.)
dossier = Path("./articles").expanduser()

nom_md = {f.stem for f in dossier.glob("*.md")}     #créé une liste des fichiers .md sans l'extension
nom_json = {f.stem for f in dossier.glob("*.json")} #créé une liste des fichiers .json sans l'extension

if nom_md != nom_json:  #compare les deux listes
    print("Les fichiers .md et .json ne correspondent pas.")
    if nom_md - nom_json:
        print("Il y a des fichiers .md sans .json :", nom_md - nom_json)
    if nom_json - nom_md:
        print("Il y a des fichiers .json sans .md :", nom_json - nom_md)

#prochain exercice : créer un script qui créé le public/ressource/master.json à partir des fichiers .json existants

# puis creer des symlink pour les mardkown dans le dossier public/ressource

base = Path(__file__).parent #__file__ permet de mettre le chemin correct quelque soit l'endroit d'où on lance le script
articles = base / "articles"
ressource = base / "public" / "ressource"
ressource.mkdir(parents=True, exist_ok=True)

for md in articles.glob("*.md"):
    lien = ressource / md.name
    if lien.is_symlink() or lien.exists():
        lien.unlink()                 # évite l'erreur si le lien existe déjà
    lien.symlink_to(os.path.relpath(md, ressource))

