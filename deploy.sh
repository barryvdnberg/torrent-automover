#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
env_file="${TORRENT_ENV_FILE:-$script_dir/.env}"
if [[ -f "$env_file" || -n "${TORRENT_ENV_FILE:-}" ]]; then
  source "$env_file"
fi

: "${DEPLOY_SSH_TARGET:?Set DEPLOY_SSH_TARGET in .env}"
: "${DEPLOY_REMOTE_ROOT:?Set DEPLOY_REMOTE_ROOT in .env}"
: "${PIPELINE_Log__LogPath:?Set PIPELINE_Log__LogPath in .env}"
: "${PIPELINE_Pipeline__CompletedPath:?Set PIPELINE_Pipeline__CompletedPath in .env}"
: "${PIPELINE_Pipeline__FailedPath:?Set PIPELINE_Pipeline__FailedPath in .env}"

umask 077
temp_root="$(cd -- "${TMPDIR:-/tmp}" && pwd -P)"
staging_dir="$(mktemp -d "$temp_root/torrent-automover.XXXXXXXX")"
[[ "$staging_dir" == "$temp_root"/torrent-automover.* ]]
trap 'rm -rf -- "$staging_dir"' EXIT
publish_dir="$staging_dir/app"

echo "Publishing TorrentPipeline.Cli for Linux x64..."
dotnet publish "$script_dir/dotnet/TorrentPipeline.Cli/TorrentPipeline.Cli.csproj" \
  -c Release -r linux-x64 --self-contained true -o "$publish_dir"

# Export only CLI settings to the deployment. Bash quoting preserves literal values.
while IFS= read -r key; do
  printf '%s=%q\n' "$key" "${!key}"
done < <(compgen -v PIPELINE_) > "$publish_dir/.env"

cp -- "$script_dir/run-cli.sh" "$script_dir/deluge-hook.sh" "$script_dir/run-scan.sh" "$publish_dir/"
tar -C "$publish_dir" -czf "$staging_dir/app.tar.gz" .

# Quote arguments for the remote login shell before passing the script to Bash.
quote_remote() {
  printf "'%s'" "${1//\'/\'\\\'\'}"
}

remote_install="$(cat <<'REMOTE'
set -euo pipefail
umask 077

root="$1"
case "$root" in
  "~/"*) root="$HOME/${root:2}" ;;
  /*) ;;
  *) root="$HOME/$root" ;;
esac
mkdir -p -- "$root"
root="$(cd -- "$root" && pwd -P)"
if [[ "$root" == / ]]; then
  echo "The deployment directory must be below the filesystem root." >&2
  exit 1
fi

exec 9>"$root/.deploy.lock"
flock -n 9 || { echo "Another deployment is running." >&2; exit 1; }

mkdir -p -- "$root/data" "$root/logs"
stage="$(mktemp -d "$root/.deploy.XXXXXXXX")"
app_dir="$root/app"
cleanup() {
  if [[ -e "$stage/previous" || -L "$stage/previous" ]]; then
    if [[ ! -e "$app_dir" && ! -L "$app_dir" ]]; then
      mv -T -- "$stage/previous" "$app_dir" || return
    fi
  fi
  rm -rf -- "$stage"
}
trap cleanup EXIT

mkdir -- "$stage/app"
tar -C "$stage/app" -xzf -
chmod 600 -- "$stage/app/.env"
chmod +x -- "$stage/app/TorrentPipeline.Cli" "$stage/app/"*.sh

if [[ -e "$app_dir" || -L "$app_dir" ]]; then
  mv -T -- "$app_dir" "$stage/previous"
fi
mv -T -- "$stage/app" "$app_dir"
REMOTE
)"

echo "Uploading and installing the application..."
ssh -- "$DEPLOY_SSH_TARGET" \
  "bash -c $(quote_remote "$remote_install") bash $(quote_remote "$DEPLOY_REMOTE_ROOT")" \
  < "$staging_dir/app.tar.gz"

echo "Deployment complete."
