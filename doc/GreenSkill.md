# GreenSkill, le skill d'IA

Livrable : `.claude/skills/greenskill-analyser/`

    SKILL.md              déclenchement, règles, méthode, format du rapport
    references/grille.md  où chercher la consommation, par ordre de rentabilité
    scripts/mesurer.sh    temps réel, temps processeur, mémoire (médiane) ; énergie si mesurable

## L'utiliser

Ouvrir ce dépôt avec Claude Code, puis :

- `/greenskill-analyser public/artical-handler.js`
- ou « réduis la consommation de `gen.py` » : la description du skill le fait activer.

Pour l'avoir dans tous ses projets, copier le dossier dans `~/.claude/skills/`.

## Sur le site

- article « GreenSkill », daté de 2033, sur la frise ;
- passage secret : chercher `feuille` ouvre l'atelier hébergé à part (port 8044), qui distribue le skill.
