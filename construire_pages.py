"""Construit dans _site/ la version statique du site, sans les easter eggs, pour GitHub Pages."""
import re
import shutil
import sys
import tempfile
from pathlib import Path

from gen import generer


# Les endroits du site qui annoncent les easter eggs : (fichier, motif du texte à enlever).
A_RETIRER = (
    ("public/index.html", r'[ \t]*<button[^>]*id="speciale"[^\n]*</button>\n'),
    ("public/index.html", r"[ \t]*<p>[^\n]*cartes spéciales[^\n]*</p>\n"),
    ("articles/2033-GreenSkill.md", r" Elle attend dans l'archive scellée[^.\n]*\."),
)


def retirer(chemin: Path, motif: str) -> None:
    """Enlève le texte décrit par le motif. S'il est introuvable, on arrête : la liste est à mettre à jour."""
    texte, nombre = re.subn(motif, "", chemin.read_text(encoding="utf-8"))
    if nombre == 0:
        raise ValueError(f"Texte à retirer introuvable dans {chemin.name} : {motif}")
    chemin.write_text(texte, encoding="utf-8")


def construire(base: Path) -> Path:
    """Fabrique le dossier _site à partir du site du dossier donné, sans modifier ses sources."""
    sortie = base / "_site"
    with tempfile.TemporaryDirectory() as temporaire:
        # On travaille sur une copie sans le dossier easteregg : gen.py n'en voit donc aucun.
        copie = Path(temporaire)
        shutil.copytree(base / "articles", copie / "articles")
        shutil.copytree(base / "public", copie / "public", ignore=shutil.ignore_patterns("resource"))
        for fichier, motif in A_RETIRER:
            retirer(copie / fichier, motif)
        generer(copie)
        if sortie.exists():
            shutil.rmtree(sortie)
        # copytree suit les liens symboliques : l'artefact ne contient que de vrais fichiers.
        shutil.copytree(copie / "public", sortie)
    return sortie


if __name__ == "__main__":
    # Sans argument, le dossier du script ; sinon le dossier du site donné.
    dossier = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    print("Site construit dans", construire(dossier.resolve()))
