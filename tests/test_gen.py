import json
import runpy
import sys
from pathlib import Path

import pytest

from gen import generer


def ecrire(base, nom, meta=None, texte=None):
    (base / "articles").mkdir(exist_ok=True)
    if meta is not None:
        (base / "articles" / f"{nom}.json").write_text(json.dumps(meta), encoding="utf-8")
    if texte is not None:
        (base / "articles" / f"{nom}.md").write_text(texte, encoding="utf-8")


def index(base):
    return json.loads((base / "public" / "resource" / "master.json").read_text(encoding="utf-8"))


def test_index_contient_chaque_article(tmp_path):
    ecrire(tmp_path, "2007-a", {"titre": "A"}, "# A")
    ecrire(tmp_path, "2009-b", {"titre": "B"}, "# B")

    generer(tmp_path)

    assert list(index(tmp_path)) == ["2007-a", "2009-b"]


def test_type_article_par_defaut(tmp_path):
    ecrire(tmp_path, "a", {"titre": "A"}, "# A")
    ecrire(tmp_path, "b", {"titre": "B", "type": "page"}, "# B")

    generer(tmp_path)

    assert index(tmp_path)["a"]["type"] == "article"
    assert index(tmp_path)["b"]["type"] == "page"


def test_lien_symbolique_relatif_vers_le_markdown(tmp_path):
    ecrire(tmp_path, "a", {"titre": "A"}, "# Contenu")

    generer(tmp_path)

    lien = tmp_path / "public" / "resource" / "a.md"
    assert lien.is_symlink()
    assert not lien.readlink().is_absolute()
    assert lien.read_text(encoding="utf-8") == "# Contenu"


def test_licences_rassemblees_depuis_tous_les_json(tmp_path):
    ecrire(tmp_path, "a", {"titre": "A", "credit": ["photo 1", "photo 2"]}, "# A")
    ecrire(tmp_path, "b", {"titre": "B"}, "# B")
    oeuf = tmp_path / "easteregg" / "porte"
    oeuf.mkdir(parents=True)
    (oeuf / "porte.json").write_text(json.dumps({"Licence": "CC BY-SA"}), encoding="utf-8")

    generer(tmp_path)

    licences = json.loads((tmp_path / "public" / "resource" / "licences.json").read_text(encoding="utf-8"))
    assert licences == [{"titre": "A", "mentions": ["photo 1", "photo 2"]}, {"titre": "porte", "mentions": ["CC BY-SA"]}]


def test_passages_secrets_des_easter_eggs_avec_adresse(tmp_path):
    ecrire(tmp_path, "a", {"titre": "A", "url": "pas-un-passage"}, "# A")
    for nom, donnees in [("porte", {"titre": "Porte", "url": "http://x/", "tags": ["porte"]}), ("brouillon", {"titre": "B"})]:
        (tmp_path / "easteregg" / nom).mkdir(parents=True)
        (tmp_path / "easteregg" / nom / f"{nom}.json").write_text(json.dumps(donnees), encoding="utf-8")

    generer(tmp_path)

    passages = json.loads((tmp_path / "public" / "resource" / "passages.json").read_text(encoding="utf-8"))
    assert passages == [{"titre": "Porte", "description": "", "url": "http://x/", "tags": ["porte"], "date": ""}]


def test_index_texte_pour_le_terminal(tmp_path):
    ecrire(tmp_path, "b", {"titre": "Deux\tmots", "date": "2009-01-01", "tags": ["ia", "web"]}, "# B")
    ecrire(tmp_path, "a", {"date": "2007-05-05"}, "# A")
    ecrire(tmp_path, "sans_texte", {"titre": "Caché", "date": "2001-01-01"})

    generer(tmp_path)

    index_texte = (tmp_path / "public" / "resource" / "index.tsv").read_text(encoding="utf-8")
    assert index_texte == "a\t2007\ta\t\nb\t2009\tDeux mots\tia,web\n"


def test_les_images_des_articles_sont_liees(tmp_path):
    ecrire(tmp_path, "a", {"titre": "A"}, "![image](photo.PNG)")
    (tmp_path / "articles" / "photo.PNG").write_bytes(b"png")
    (tmp_path / "articles" / "page.html").write_text("x")

    generer(tmp_path)

    sortie = tmp_path / "public" / "resource"
    assert (sortie / "photo.PNG").read_bytes() == b"png"
    assert not (sortie / "page.html").exists()


def test_les_accents_sont_conserves(tmp_path):
    ecrire(tmp_path, "réseau", {"titre": "Noosphère"}, "# Noosphère")

    generer(tmp_path)

    assert "Noosphère" in (tmp_path / "public" / "resource" / "master.json").read_text(encoding="utf-8")


def test_json_sans_markdown_est_signale_et_indexe(tmp_path, capsys):
    ecrire(tmp_path, "seul", {"titre": "Seul"})

    generer(tmp_path)

    assert "sans .md" in capsys.readouterr().out
    assert "seul" in index(tmp_path)


def test_markdown_sans_json_est_signale_et_absent_de_l_index(tmp_path, capsys):
    ecrire(tmp_path, "orphelin", texte="# Orphelin")

    generer(tmp_path)

    assert "sans .json" in capsys.readouterr().out
    assert index(tmp_path) == {}


@pytest.mark.parametrize("forme", ["dossier", "fichier", "lien"])
def test_ancienne_sortie_remplacee(tmp_path, forme):
    ecrire(tmp_path, "a", {"titre": "A"}, "# A")
    sortie = tmp_path / "public" / "resource"
    sortie.parent.mkdir()
    if forme == "dossier":
        sortie.mkdir()
        (sortie / "perime.md").write_text("x")
    elif forme == "fichier":
        sortie.write_text("x")
    else:
        ailleurs = tmp_path / "ailleurs"
        ailleurs.mkdir()
        (ailleurs / "a_garder").write_text("x")
        sortie.symlink_to(ailleurs)

    generer(tmp_path)

    assert sorted(p.name for p in sortie.iterdir()) == ["a.md", "index.tsv", "licences.json", "master.json", "passages.json"]
    if forme == "lien":
        # La cible d'un ancien lien n'est jamais effacée.
        assert (tmp_path / "ailleurs" / "a_garder").exists()


def test_json_invalide_arrete_la_generation(tmp_path):
    ecrire(tmp_path, "a", texte="# A")
    (tmp_path / "articles" / "a.json").write_text("{pas du json", encoding="utf-8")

    with pytest.raises(ValueError, match="a.json : fichier illisible"):
        generer(tmp_path)


@pytest.mark.parametrize("contenu, message", [
    (b"", "fichier illisible"),
    (b'{"titre": "\xe9"}', "fichier illisible"),  # enregistré en Latin-1
    (b'["pas", "un", "objet"]', "un objet"),
    (b"null", "un objet"),
    (b'{"tags": "ia, web"}', "liste de mots"),
    (b'{"tags": ["ia", 3]}', "liste de mots"),
])
def test_entree_invalide_nomme_le_fichier(tmp_path, contenu, message):
    ecrire(tmp_path, "a", texte="# A")
    (tmp_path / "articles" / "a.json").write_bytes(contenu)

    with pytest.raises(ValueError, match=f"a.json : .*{message}"):
        generer(tmp_path)


def test_marque_utf8_en_tete_toleree(tmp_path):
    ecrire(tmp_path, "a", texte="# A")
    (tmp_path / "articles" / "a.json").write_text('{"titre": "Été"}', encoding="utf-8-sig")

    generer(tmp_path)

    assert index(tmp_path)["a"]["titre"] == "Été"


def test_lancement_direct_sur_un_dossier_donne(tmp_path, monkeypatch):
    ecrire(tmp_path, "a", {"titre": "A"}, "# A")
    script = Path(__file__).resolve().parents[1] / "gen.py"
    monkeypatch.setattr(sys, "argv", [str(script), str(tmp_path)])

    runpy.run_path(str(script), run_name="__main__")

    assert "a" in index(tmp_path)
