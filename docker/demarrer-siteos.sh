#!/bin/sh
# KVM si le conteneur reçoit /dev/kvm, sinon émulation. La carte virtio reste rapide dans les deux cas.
if [ -w /dev/kvm ]; then ACCEL="-enable-kvm -cpu host"; else ACCEL="-cpu max"; fi
ISO=${ISO:-/SiteOS.iso}
PORT=${PORT:-8080}
SANTE="$(dirname "$0")/sante-siteos.sh"

# Chien de garde. Docker ne relance qu'un conteneur arrêté : si le noyau reste muet (quatre contrôles
# ratés de suite, après le temps de démarrer), on arrête QEMU et « restart: unless-stopped » fait le reste.
surveiller() {
    sleep "${GRACE:-180}"
    echecs=0
    while [ "$echecs" -lt 4 ]; do
        sleep "${INTERVALLE:-30}"
        if PORT="$PORT" bash "$SANTE"; then echecs=0; else echecs=$((echecs + 1)); fi
    done
    echo "Le noyau ne répond plus : arrêt de la machine simulée." >&2
    kill "$1"
}
# « exec » garde le même numéro de processus : $$ désignera QEMU.
surveiller $$ &

# shellcheck disable=SC2086
exec qemu-system-x86_64 -M q35 $ACCEL -boot d -m 512 -cdrom "$ISO" -display none -serial none -no-reboot \
    -netdev "user,id=n0,hostfwd=tcp::$PORT-:80" -device virtio-net-pci,netdev=n0
