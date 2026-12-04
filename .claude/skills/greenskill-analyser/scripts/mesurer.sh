#!/bin/sh
# Mesure une commande plusieurs fois et donne la médiane : temps réel, temps processeur, mémoire maximale.
# Usage : mesurer.sh [-n répétitions] -- commande [arguments...]
repetitions=5
while [ $# -gt 0 ]; do
    case $1 in
        -n) repetitions=$2; shift 2 ;;
        --) shift; break ;;
        *) break ;;
    esac
done
case $repetitions in ''|*[!0-9]*|0) echo "Le nombre de répétitions doit être un entier positif." >&2; exit 2 ;; esac
[ $# -gt 0 ] || { echo "Usage : mesurer.sh [-n 5] -- commande [arguments...]" >&2; exit 2; }
[ -x /usr/bin/time ] || { echo "/usr/bin/time est absent (paquet « time »)." >&2; exit 3; }

tmp=$(mktemp -d) || exit 1
trap 'rm -rf "$tmp"' EXIT INT TERM

i=0
while [ "$i" -lt "$repetitions" ]; do
    # %e temps réel, %U et %S temps processeur, %M mémoire maximale en Ko
    if ! /usr/bin/time -o "$tmp/un" -f '%e %U %S %M' "$@" > "$tmp/sortie" 2>&1; then
        echo "La commande a échoué : mesure abandonnée." >&2
        tail -5 "$tmp/sortie" >&2
        exit 1
    fi
    tail -1 "$tmp/un" >> "$tmp/mesures"
    i=$((i + 1))
done

mediane() { awk "{ print $1 }" "$tmp/mesures" | sort -n | awk '{ v[NR] = $1 } END { print (NR % 2) ? v[(NR + 1) / 2] : (v[NR / 2] + v[NR / 2 + 1]) / 2 }'; }

echo "Médiane de $repetitions exécutions : $*"
echo "  temps réel        $(mediane '$1') s"
echo "  temps processeur  $(mediane '$2 + $3') s"
echo "  mémoire maximale  $(mediane '$4 / 1024') Mo"

# L'énergie n'est affichée que si les compteurs matériels sont lisibles : sinon, rien n'est estimé.
if command -v perf > /dev/null 2>&1 && perf stat -a -e power/energy-pkg/ true > /dev/null 2>&1; then
    perf stat -a -e power/energy-pkg/ -r "$repetitions" "$@" > /dev/null 2> "$tmp/energie"
    grep -i 'joules' "$tmp/energie"
else
    echo "  énergie           non mesurable sur cette machine"
fi
