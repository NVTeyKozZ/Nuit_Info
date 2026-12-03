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

