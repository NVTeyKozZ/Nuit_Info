#!/bin/sh
# Construit la version web des jeux. GODOT peut désigner un autre éditeur Godot 4.7 .NET.
# Cet éditeur sert à importer les ressources : celui fourni par 2dog exige une glibc plus récente que Debian 12.
cd "$(dirname "$0")" || exit 1
export GodotEditor="${GODOT:-$HOME/Bureau/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64}"
# L'édition de liens WebAssembly peut saturer la mémoire et figer un PC sans swap :
# parallélisme réduit, pas de symboles de débogage natifs, et plafond mémoire si systemd le permet.
export EMCC_CORES="${EMCC_CORES:-4}" BINARYEN_CORES="${BINARYEN_CORES:-2}"
PLAFOND=""
if systemd-run --user --scope -q true 2>/dev/null; then
    PLAFOND="systemd-run --user --scope -q -p MemoryMax=${MEMOIRE:-7G} -p MemorySwapMax=0"
fi
$PLAFOND dotnet publish CasinoGodot.web -v minimal -m:1 -p:WasmNativeDebugSymbols=false "$@" || exit 1
# Un processus tué faute de mémoire ne se voit pas toujours dans le code de retour.
test -s CasinoGodot.web/obj/Release/net10.0/browser-wasm/wasm/for-publish/dotnet.native.wasm || {
    echo "Construction incomplète (mémoire insuffisante ?). Fermez des applications et relancez." >&2
    exit 1
}
