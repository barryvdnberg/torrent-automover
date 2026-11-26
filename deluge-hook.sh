#!/usr/bin/env bash
set -euo pipefail

# Deluge's Execute plugin passes the torrent ID, torrent name, and download directory.
if (( $# != 3 )); then
  echo "Usage: deluge-hook.sh <torrent-id> <torrent-name> <download-directory>" >&2
  exit 2
fi

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
exec bash "$script_dir/run-cli.sh" process "$@"
