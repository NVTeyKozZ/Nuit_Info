import json
import os
import shutil
import sys
from pathlib import Path


IMAGES = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg"}


# Les noms de champ acceptés pour déclarer une licence ou un crédit dans un .json.
CHAMPS_LICENCE = ("licence", "license", "lisence", "credit", "credits")


def lire_licences(base: Path) -> list:
    """Rassemble les licences et crédits déclarés dans les .json des articles et des easter eggs."""
    licences = []
    for fichier_json in sorted(base.glob("articles/*.json")) + sorted(base.glob("easteregg/*/*.json")):
        with fichier_json.open(encoding="utf-8") as fichier:
            donnees = json.load(fichier)
        mentions = []
        for cle, valeur in donnees.items():
            if cle.lower() in CHAMPS_LICENCE:
                mentions += valeur if isinstance(valeur, list) else [valeur]
        if mentions:
            licences.append({"titre": donnees.get("titre", fichier_json.stem), "mentions": mentions})
    return licences


def lire_passages(base: Path) -> list:
    """Les easter eggs hébergés à part : ceux dont le .json donne une adresse."""
    passages = []
    for fichier_json in sorted(base.glob("easteregg/*/*.json")):
        with fichier_json.open(encoding="utf-8") as fichier:
            donnees = json.load(fichier)
        if donnees.get("url"):
            passages.append({cle: donnees.get(cle, "") for cle in ("titre", "description", "url", "tags", "indice")})
    return passages


def ecrire_json(chemin: Path, donnees) -> None:
    with chemin.open("w", encoding="utf-8") as fichier:
        json.dump(donnees, fichier, ensure_ascii=False, indent=4)
        fichier.write("\n")


def generer(base: Path) -> None:
    """Régénère public/resource à partir des articles du dossier donné."""
    articles = base / "articles"
    ressource = base / "public" / "resource"

    # Repartir d'un dossier propre à chaque génération.
    if ressource.is_symlink():
        ressource.unlink()
    elif ressource.is_dir():
        shutil.rmtree(ressource)
    elif ressource.exists():
        ressource.unlink()
    ressource.mkdir(parents=True)

    fichiers_md = sorted(articles.glob("*.md"))
    fichiers_json = sorted(articles.glob("*.json"))
    nom_md = {f.stem for f in fichiers_md}
    nom_json = {f.stem for f in fichiers_json}

    if nom_md != nom_json:
        print("Les fichiers .md et .json ne correspondent pas.")
        if nom_md - nom_json:
            print("Il y a des fichiers .md sans .json :", nom_md - nom_json)
        if nom_json - nom_md:
            print("Il y a des fichiers .json sans .md :", nom_json - nom_md)

    master = {}
    for fichier_json in fichiers_json:
        with fichier_json.open(encoding="utf-8") as fichier:
            article = json.load(fichier)
        article.setdefault("type", "article")
        master[fichier_json.stem] = article

    ecrire_json(ressource / "master.json", master)
    ecrire_json(ressource / "licences.json", lire_licences(base))
    ecrire_json(ressource / "passages.json", lire_passages(base))

    # Les images placées à côté des articles sont liées elles aussi.
    images = [f for f in sorted(articles.glob("*")) if f.suffix.lower() in IMAGES]
    for source in fichiers_md + images:
        lien = ressource / source.name
        lien.symlink_to(os.path.relpath(source, ressource))


if __name__ == "__main__":
    # Sans argument, le dossier du script ; sinon le dossier du site donné.
    dossier = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    generer(dossier.resolve())
