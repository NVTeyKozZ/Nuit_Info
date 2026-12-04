import json
import os
import shutil
import sys
from pathlib import Path


IMAGES = {".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg"}


# Les noms de champ acceptés pour déclarer une licence ou un crédit dans un .json.
CHAMPS_LICENCE = ("licence", "license", "lisence", "credit", "credits")


def lire_json(fichier: Path) -> dict:
    """Lit un .json d'article ou d'easter egg. En cas d'erreur, le message dit quel fichier corriger."""
    try:
        # « utf-8-sig » : certains éditeurs ajoutent une marque invisible au début du fichier.
        donnees = json.loads(fichier.read_text(encoding="utf-8-sig"))
    except ValueError as erreur:  # JSON mal écrit, ou fichier qui n'est pas en UTF-8
        raise ValueError(f"{fichier} : fichier illisible ({erreur})") from erreur
    if not isinstance(donnees, dict):
        raise ValueError(f"{fichier} : un objet {{ ... }} est attendu")
    mots = donnees.get("tags", [])
    if not isinstance(mots, list) or not all(isinstance(mot, str) for mot in mots):
        raise ValueError(f'{fichier} : "tags" doit être une liste de mots')
    return donnees


def lire_licences(base: Path) -> list:
    """Rassemble les licences et crédits déclarés dans les .json des articles et des easter eggs."""
    licences = []
    for fichier_json in sorted(base.glob("articles/*.json")) + sorted(base.glob("easteregg/*/*.json")):
        donnees = lire_json(fichier_json)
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
        donnees = lire_json(fichier_json)
        if donnees.get("url"):
            passages.append({cle: donnees.get(cle, "") for cle in ("titre", "description", "url", "tags", "date")})
    return passages


def ecrire_json(chemin: Path, donnees) -> None:
    with chemin.open("w", encoding="utf-8") as fichier:
        json.dump(donnees, fichier, ensure_ascii=False, indent=4)
        fichier.write("\n")


def ligne_index(nom: str, article: dict) -> str:
    """Une ligne de l'index pour le terminal : nom, année, titre et mots-clés, séparés par des tabulations."""
    champs = [nom, str(article.get("date", "????"))[:4], article.get("titre", nom), ",".join(article.get("tags", []))]
    return "\t".join(" ".join(str(champ).split()) for champ in champs)


def ecrire_index_texte(chemin: Path, master: dict, lisibles: set) -> None:
    """L'index que le serveur bare metal montre à curl, sans avoir à lire du JSON."""
    dans_l_ordre = sorted(lisibles & set(master), key=lambda nom: (str(master[nom].get("date", "")), nom))
    chemin.write_text("".join(ligne_index(nom, master[nom]) + "\n" for nom in dans_l_ordre), encoding="utf-8")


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
        article = lire_json(fichier_json)
        article.setdefault("type", "article")
        master[fichier_json.stem] = article

    ecrire_json(ressource / "master.json", master)
    ecrire_json(ressource / "licences.json", lire_licences(base))
    ecrire_json(ressource / "passages.json", lire_passages(base))
    ecrire_index_texte(ressource / "index.tsv", master, nom_md)

    # Les images placées à côté des articles sont liées elles aussi.
    images = [f for f in sorted(articles.glob("*")) if f.suffix.lower() in IMAGES]
    for source in fichiers_md + images:
        lien = ressource / source.name
        lien.symlink_to(os.path.relpath(source, ressource))


if __name__ == "__main__":
    # Sans argument, le dossier du script ; sinon le dossier du site donné.
    dossier = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    generer(dossier.resolve())
