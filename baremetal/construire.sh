#!/bin/sh
# Construit l'ISO du noyau. Usage : ./construire.sh [x64|arm64]
cd "$(dirname "$0")/SiteOS" || exit 1
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH" DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
exec cosmos build -a "${1:-x64}" -c Release
