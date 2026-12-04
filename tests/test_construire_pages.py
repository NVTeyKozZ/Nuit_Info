import json
import runpy
import shutil
import sys
from pathlib import Path

import pytest

from construire_pages import construire, retirer

DEPOT = Path(__file__).resolve().parents[1]


@pytest.fixture
def site(tmp_path):
    """Une copie des vraies sources du site : un texte modifié qui échapperait au retrait se voit ici."""
    for dossier in ("articles", "easteregg"):
        # Sans le modèle d'IA (1 Go) : recopié à chaque test, il remplissait le disque temporaire.
        shutil.copytree(DEPOT / dossier, tmp_path / dossier,
                        ignore=shutil.ignore_patterns("Casino*", "bin", "obj", "models", "*.gguf"))
    shutil.copytree(DEPOT / "public", tmp_path / "public", ignore=shutil.ignore_patterns("resource"))
    return tmp_path


def lire_json(chemin):
    return json.loads(chemin.read_text(encoding="utf-8"))


def test_aucun_passage_ni_credit_d_easter_egg(site):
    sortie = construire(site)

    assert lire_json(sortie / "resource" / "passages.json") == []
    titres_oeufs = {lire_json(f)["titre"] for f in site.glob("easteregg/*/*.json") if "titre" in lire_json(f)}
    titres_credits = {licence["titre"] for licence in lire_json(sortie / "resource" / "licences.json")}
    assert titres_credits
    assert not titres_credits & titres_oeufs


def test_aucun_fichier_d_easter_egg(site):
    sortie = construire(site)

    noms_oeufs = {f.name for f in site.glob("easteregg/**/*") if f.is_file()} - {"index.html"}
    assert noms_oeufs
    assert not noms_oeufs & {f.name for f in sortie.rglob("*")}


def test_plus_de_carte_speciale_dans_la_page_ni_dans_les_articles(site):
    sortie = construire(site)

    page = (sortie / "index.html").read_text(encoding="utf-8")
    assert 'id="speciale"' not in page
    assert "spéciale" not in page
    assert 'id="hasard"' in page
    article = (sortie / "resource" / "2033-GreenSkill.md").read_text(encoding="utf-8")
    assert "archive scellée" not in article
    assert "Nous avons rapporté la compétence avec nous." in article


def test_que_de_vrais_fichiers_et_tout_ce_qu_il_faut(site):
    sortie = construire(site)

    assert not [f for f in sortie.rglob("*") if f.is_symlink()]
    for nom in lire_json(sortie / "resource" / "master.json"):
        assert (sortie / "resource" / f"{nom}.md").is_file()
    for nom in ("index.html", "credits.html", "index.css", "index.js", "artical-handler.js",
                "flame.png", "rick.png", "resource/bitcoin.png"):
        assert (sortie / nom).is_file()


def test_les_sources_ne_sont_pas_modifiees(site):
    page = (site / "public" / "index.html").read_bytes()

    construire(site)

    assert (site / "public" / "index.html").read_bytes() == page
    assert not (site / "public" / "resource").exists()


def test_ancienne_construction_effacee(site):
    (site / "_site").mkdir()
    (site / "_site" / "perime.txt").write_text("x")

    sortie = construire(site)

    assert not (sortie / "perime.txt").exists()


def test_texte_a_retirer_introuvable(tmp_path):
    page = tmp_path / "page.html"
    page.write_text("rien", encoding="utf-8")

    with pytest.raises(ValueError, match="introuvable"):
        retirer(page, "carte")


def test_lancement_direct_sur_un_dossier_donne(site, monkeypatch):
    script = DEPOT / "construire_pages.py"
    monkeypatch.setattr(sys, "argv", [str(script), str(site)])

    runpy.run_path(str(script), run_name="__main__")

    assert (site / "_site" / "index.html").is_file()
