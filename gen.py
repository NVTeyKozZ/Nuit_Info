import json
import os
import shutil
import sys
from pathlib import Path


IMAGES = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg"}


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

    with (ressource / "master.json").open("w", encoding="utf-8") as fichier:
        json.dump(master, fichier, ensure_ascii=False, indent=4)
        fichier.write("\n")

    # Les images placées à côté des articles sont liées elles aussi.
    images = [f for f in sorted(articles.glob("*")) if f.suffix.lower() in IMAGES]
    for source in fichiers_md + images:
        lien = ressource / source.name
        lien.symlink_to(os.path.relpath(source, ressource))


if __name__ == "__main__":
    # Sans argument, le dossier du script ; sinon le dossier du site donné.
    dossier = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    generer(dossier.resolve())
