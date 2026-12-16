#!/bin/bash
set -euo pipefail

# Restore with the current BuildKit secrets and discard the authenticated config.
if [ "$#" -lt 2 ]; then
    echo "Usage: configure-nuget-restore.sh PUBLIC_CONFIG PROJECT [RESTORE_ARGS...]" >&2
    exit 2
fi
public_config=$1
shift
script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
restore_config="$(mktemp "${TMPDIR:-/tmp}/nuget.restore.config.XXXXXX")"
trap 'rm -f -- "$restore_config"' EXIT

cp -- "$public_config" "$restore_config"
chmod 600 "$restore_config"
bash "$script_dir/configure-nuget-sources.sh" "$restore_config"
dotnet restore "$@" --configfile "$restore_config"
rm -f -- "$restore_config"
trap - EXIT
