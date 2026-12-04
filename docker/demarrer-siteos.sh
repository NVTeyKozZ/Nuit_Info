#!/bin/sh
# KVM si le conteneur reçoit /dev/kvm, sinon émulation. La carte virtio reste rapide dans les deux cas.
if [ -w /dev/kvm ]; then ACCEL="-enable-kvm -cpu host"; else ACCEL="-cpu max"; fi
# shellcheck disable=SC2086
exec qemu-system-x86_64 -M q35 $ACCEL -boot d -m 512 -cdrom /SiteOS.iso -display none -serial none -no-reboot \
    -netdev user,id=n0,hostfwd=tcp::8080-:80 -device virtio-net-pci,netdev=n0
