#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

# Prefer to use the local dotnet installation if it exists and not already in path
if [ -f "$HOME/.dotnet/dotnet" ] && [[ "$(command -v dotnet)" != "$HOME/.dotnet/dotnet" ]]; then
    echo "Using local .NET installation"
    export PATH="$HOME/.dotnet:$PATH"
    export DOTNET_ROOT="$HOME/.dotnet"
fi

dotnet tool restore

dotnet cake "$@"
