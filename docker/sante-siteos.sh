#!/bin/bash
# Réussit quand le noyau répond « 200 » sur /sante. Bash sait ouvrir une connexion : aucun paquet à ajouter.
# QEMU accepte la connexion même si le noyau est figé : il faut donc lire la réponse.
timeout 8 bash -c 'exec 3<>"/dev/tcp/127.0.0.1/$1" && printf "GET /sante HTTP/1.0\r\n\r\n" >&3 && head -n 1 <&3 | grep -q " 200 "' _ "${PORT:-8080}"
