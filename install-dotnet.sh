#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

TEMP_DIR=$(mktemp -d)
trap 'rm -rf "$TEMP_DIR"' EXIT INT TERM

DOTNET_INSTALL_DIR="$HOME/.dotnet"

echo "Downloading .NET SDK..."
wget https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh -qO "$TEMP_DIR/dotnet-install.sh"

chmod +x "$TEMP_DIR/dotnet-install.sh"
"$TEMP_DIR/dotnet-install.sh" --jsonfile global.json --install-dir "$DOTNET_INSTALL_DIR"
