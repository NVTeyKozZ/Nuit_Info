#!/bin/sh
# Construit la version web des jeux. GODOT peut désigner un autre éditeur Godot 4.7 .NET.
# Cet éditeur sert à importer les ressources : celui fourni par 2dog exige une glibc plus récente que Debian 12.
cd "$(dirname "$0")" || exit 1
export GodotEditor="${GODOT:-$HOME/Bureau/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64}"
exec dotnet publish CasinoGodot.web -v minimal
