#!/bin/sh
# Démarre le noyau dans QEMU et vérifie le site octet par octet. Sans Python : sh, curl et cmp.
# Usage : ./tester.sh [x64|x64-virtio|arm64]
cd "$(dirname "$0")" || exit 1
CIBLE=${1:-x64}
PORT=${PORT:-8080}
QEMU="$HOME/.cosmos/tools/qemu"
SITE=../public
TMP=$(mktemp -d)

# KVM quand la machine le permet, sinon émulation pure (bien plus lente).
if [ -w /dev/kvm ]; then ACCEL="-enable-kvm -cpu host"; else ACCEL="-cpu max"; fi
[ -n "$SANS_KVM" ] && ACCEL="-cpu max"

case $CIBLE in
    x64)        ARCH=x64; set -- "$QEMU/qemu-system-x86_64" -M q35 $ACCEL -boot d; NIC=e1000e ;;
    x64-virtio) ARCH=x64; set -- "$QEMU/qemu-system-x86_64" -M q35 $ACCEL -boot d; NIC=virtio-net-pci ;;
    arm64)      ARCH=arm64; FW=$(find "$QEMU" -name 'edk2-aarch64-code.fd' | head -1)
                set -- "$QEMU/qemu-system-aarch64" -M virt,highmem=off -cpu cortex-a72 -bios "$FW" -device ramfb; NIC=virtio-net-device ;;
    *) echo "Cible inconnue : $CIBLE" >&2; exit 2 ;;
esac

ISO="SiteOS/output-$ARCH/SiteOS.iso"
[ -f "$ISO" ] || { echo "ISO absente : lancer ./construire.sh $ARCH" >&2; exit 2; }

"$@" -m 512 -cdrom "$ISO" -display none -serial "file:$TMP/serie.log" -no-reboot \
    -netdev "user,id=n0,hostfwd=tcp:127.0.0.1:$PORT-:80" -device "$NIC,netdev=n0" > "$TMP/qemu.log" 2>&1 &
PID=$!
trap 'kill $PID 2>/dev/null; rm -rf "$TMP"' EXIT INT TERM

URL="http://127.0.0.1:$PORT"
echecs=0
verifier() { if [ "$1" = "$2" ]; then echo "  ok     $3"; else echo "  ECHEC  $3 (obtenu '$1', attendu '$2')"; echecs=$((echecs + 1)); fi; }

echo "== $CIBLE ($NIC${SANS_KVM:+, sans KVM})"
debut=$(date +%s)
until curl -sf -m 3 -o /dev/null "$URL/"; do
    if [ $(($(date +%s) - debut)) -gt "${DELAI:-90}" ] || ! kill -0 $PID 2>/dev/null; then
        echo "  ECHEC  le site ne répond pas"; tail -15 "$TMP/serie.log"; tail -5 "$TMP/qemu.log"; exit 1
    fi
    curl -s -m 1 -o /dev/null "file:///dev/null"
done
echo "  ok     démarré en $(($(date +%s) - debut)) s environ"

total=0
for fichier in $(cd "$SITE" && find -L . -type f | sed 's|^\./||'); do
    total=$((total + 1))
    chemin=$(printf '%s' "$fichier" | sed 's/é/%C3%A9/g')
    curl -s -m 20 -o "$TMP/recu" "$URL/$chemin"
    cmp -s "$TMP/recu" "$SITE/$fichier" || { echo "  ECHEC  $fichier différent"; echecs=$((echecs + 1)); }
done
echo "  ok     $total fichiers comparés"

code() { curl -s -m 10 -o /dev/null -w '%{http_code}' "$@"; }
verifier "$(code "$URL/")" 200 "page d'accueil"
verifier "$(code "$URL/inconnu")" 404 "page absente"
verifier "$(code --path-as-is "$URL/../../etc/passwd")" 404 "pas de chemin hors du site"
verifier "$(code -X POST "$URL/")" 405 "POST refusé"
verifier "$(code -I "$URL/index.css")" 200 "HEAD"
verifier "$(curl -sI -m 10 "$URL/artical-handler.js" | grep -ic 'content-type: text/javascript')" 1 "type du JavaScript"

# Vu d'un terminal : liste, article, recherche ; un navigateur garde la page.
contient() { curl -s -m 10 "$@" | grep -c -- "$MOTIF"; }
MOTIF="curl 127.0.0.1:$PORT/2009-bitcoin" ; verifier "$(contient "$URL/")" 1 "curl : liste des inventions"
MOTIF='<html' ; verifier "$(contient -A 'Mozilla/5.0' "$URL/")" 1 "navigateur : la page"
curl -s -m 10 -o "$TMP/art" "$URL/2009-bitcoin"; verifier "$(head -1 "$TMP/art")" "$(head -1 "$SITE/resource/2009-bitcoin.md")" "curl : un article en Markdown"
verifier "$(curl -s -m 10 "$URL/2031-reseau-neuronal" | head -1)" "$(head -1 "$SITE/resource/2031-Réseau-Neuronal.md")" "curl : sans accents ni majuscules"
MOTIF="/2007-iPhone" ; verifier "$(contient "$URL/tag/APPLE")" 1 "curl : recherche par mot-clé"
MOTIF="atelier" ; verifier "$(contient "$URL/tag/feuille")" 0 "curl : les passages secrets restent cachés"
verifier "$(code "$URL/tag/zzz")" 404 "curl : mot-clé inconnu"
MOTIF="evil" ; verifier "$(contient -H 'Host: <evil>' "$URL/")" 0 "curl : adresse douteuse non recopiée"

# Résilience : on maltraite le serveur, puis il doit toujours répondre.
verifier "$(curl -s -m 5 "$URL/sante")" ok "point de santé"
M=0; while [ $M -lt 80 ]; do (sleep 6) | timeout 6 curl -s -N "telnet://127.0.0.1:$PORT" > /dev/null 2>&1 & M=$((M + 1)); MUETS="${MUETS-} $!"; done
verifier "$(code "$URL/sante")" 200 "80 connexions muettes en cours"
wait $MUETS
head -c 20000 /dev/urandom | timeout 4 curl -s "telnet://127.0.0.1:$PORT" > /dev/null 2>&1
verifier "$(code "$URL/sante")" 200 "après 20 Ko de bruit"
code -H "X-Gros: $(head -c 9000 /dev/zero | tr '\0' a)" "$URL/" > /dev/null
verifier "$(code "$URL/sante")" 200 "après un en-tête démesuré"
A=""; i=0; while [ $i -lt 20 ]; do curl -s -m 0.03 -o /dev/null "$URL/flame.png" & A="$A $!"; i=$((i + 1)); done; wait $A
verifier "$(code "$URL/sante")" 200 "après 20 téléchargements abandonnés"

rm -f "$TMP"/p*
for i in 1 2 3 4 5 6; do curl -s -m 30 -o "$TMP/p$i" "$URL/flame.png" & P="${P-} $!"; done
wait $P
bons=0; for i in 1 2 3 4 5 6; do cmp -s "$TMP/p$i" "$SITE/flame.png" && bons=$((bons + 1)); done
verifier $bons 6 "6 visiteurs en même temps"

i=0; bons=0; while [ $i -lt 60 ]; do [ "$(code "$URL/index.js")" = 200 ] && bons=$((bons + 1)); i=$((i + 1)); done
verifier $bons 60 "60 requêtes à la suite"

[ $echecs -eq 0 ] && echo "== $CIBLE : tout passe" || { echo "== $CIBLE : $echecs échec(s)"; exit 1; }
