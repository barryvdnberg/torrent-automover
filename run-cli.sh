#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
env_file="${TORRENT_ENV_FILE:-$script_dir/.env}"
if [[ -f "$env_file" || -n "${TORRENT_ENV_FILE:-}" ]]; then
  set -a
  source "$env_file"
  set +a
fi

cd -- "$script_dir"
if [[ -x ./TorrentPipeline.Cli ]]; then
  exec ./TorrentPipeline.Cli "$@"
fi
exec dotnet run --project dotnet/TorrentPipeline.Cli -- "$@"
