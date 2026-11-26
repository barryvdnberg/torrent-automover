# Torrent Automover

Torrent Automover is a .NET 8 command-line tool for organizing completed Deluge downloads and uploading staged series episodes to an SFTP media library.

1. Deluge calls `deluge-hook.sh` with the torrent ID, name, and download directory.
2. The CLI uses the download path to identify a category (`series`, `movies`, or `other`). It copies matched files to the completed tree and unmatched files to the failed tree. The original download stays in place for seeding.
3. A separate `scan-series` job uploads staged files under `CompletedPath/series`. Each upload uses a temporary `.part` name, checks the remote file size, and renames the file on the SFTP server before removing its local staged copy. By default, once the new file is in place, the uploader removes older provider copies in the same remote folder with the same filename and extension after the `[Provider]` prefix.

For example, an episode can end up at `completed/series/Example Series/Season 01/[ExampleGroup] Example Series S01E001.mkv`. The SFTP job preserves the folders beneath `completed/series`. The filename rules are episode-oriented, including when the download is in the `movies` or `other` category.

## Requirements

- A .NET SDK that can build `net8.0`, such as the .NET 8 SDK, and access to NuGet.
- Bash for the helper scripts. Use Git Bash on Windows or Bash on Linux.
- For deployment, OpenSSH and `tar` on the build machine. The Linux x64 target needs Bash, GNU coreutils, `tar`, and `flock`. The self-contained binary includes the .NET runtime.
- For automatic processing, Deluge with the Execute plugin. For uploads, an SFTP server with a writable destination and an SSH key.

## Quick start

From the repository root:

```bash
dotnet build dotnet/TorrentPipeline.sln
bash run-cli.sh test-pattern 'Example Series S01E01.mkv'
```

`test-pattern` prints what the matcher sees without copying or uploading files. 

For a fresh checkout that will process or upload files, copy the example first:

```bash
cp .env.example .env
chmod 600 .env
```

Edit `.env` with the settings for the machine that will run the app. Use Bash assignments without spaces around `=`. Quote values that contain spaces or shell characters. Keep the file in LF format and source only files you trust. The scripts load `.env` next to themselves. Set `TORRENT_ENV_FILE` to an alternate file path to use a different configuration, such as an ignored `.env.local` for development.

The CLI reads `PIPELINE_*` environment variables after an optional `appsettings.json`, so environment values take precedence. For a direct `dotnet run --project dotnet/TorrentPipeline.Cli -- <command>` from PowerShell, set the environment variables in PowerShell or copy [appsettings.example.json](dotnet/TorrentPipeline.Cli/appsettings.example.json) to `dotnet/TorrentPipeline.Cli/appsettings.json` and edit it. The Bash wrappers handle loading `.env`.

## Configuration

| Variable | Purpose |
| --- | --- |
| `DEPLOY_SSH_TARGET` | SSH destination for deployment, such as `deploy@example.com` or a host alias from your SSH config. |
| `DEPLOY_REMOTE_ROOT` | Dedicated install directory on the deployment host. Accepts an absolute path or one relative to the SSH user's home, including `~/...`. |
| `PIPELINE_Log__LogPath` | Writable directory for logs, `state.json`, and optional series mappings. Create it before running the app. |
| `PIPELINE_Pipeline__CompletedPath` | Root for organized files. Create its `series` subdirectory before enabling uploads. |
| `PIPELINE_Pipeline__FailedPath` | Root for copies whose names could not be matched. |
| `PIPELINE_Pipeline__IncomingPath`, `PIPELINE_Pipeline__ProcessingPath` | Reserved settings. The Deluge hook supplies the actual path. |
| `PIPELINE_Sftp__Host`, `PIPELINE_Sftp__Port`, `PIPELINE_Sftp__Username` | SFTP endpoint for uploads. The sample uses port 22. Set the port explicitly if your server uses a different one. |
| `PIPELINE_Sftp__PrivateKeyPath`, `PIPELINE_Sftp__Passphrase` | Key path on the machine running the CLI, with optional passphrase for an encrypted key. A leading `~/` resolves to the CLI user's home. |
| `PIPELINE_Sftp__RemoteBasePath` | Absolute library path on the SFTP server. |
| `PIPELINE_Sftp__ReplaceOtherProviderCopies` | Defaults to `true`. Set to `false` to keep other provider copies in the same folder. An upload to the exact same filename can still replace that file. |

Set `PIPELINE_Sftp__ReplaceOtherProviderCopies=false` in your local deployment `.env` and run `bash deploy.sh` to disable it on the server. Deployment writes the setting to `app/.env` automatically. For a local JSON configuration, use `"ReplaceOtherProviderCopies": false` in the `Sftp` section.

Use absolute runtime paths for a deployment. The deploying SSH connection and the app's media upload connection are configured independently. Keep private keys outside this checkout. The deployment sends the key path and, if configured, its passphrase. Install the key itself separately on the Linux host.

### Series aliases

For `process`, you can place a `series-mappings.json` file in `PIPELINE_Log__LogPath`. Start with [series-mappings.example.json](dotnet/TorrentPipeline.Cli/series-mappings.example.json). Keys are matched series names, case-insensitively. A string value renames the series. An object can set `series`, `provider`, `season`, and `episode`. Numbers set absolute values, and signed strings such as `"+12"` adjust the matched value.

## Commands

| Command | Behavior |
| --- | --- |
| `test-pattern <filename>` | Print the match and proposed normalized name. |
| `process <torrent-id> <name> <download-directory>` | Process a download by looking for `<name>` inside the supplied directory. The directory path should contain the download category, such as `/downloads/series`. |
| `scan-series [no-console\|cron\|<log-level>]` | Recursively upload staged series files, skip `.part` files, and remove emptied staging folders. `no-console` keeps file logging. `cron` uses static console output. |
| `check-failed` | Retry files in the failed `series` and `movies` folders. Back up failed files before running this command because retries can remove inputs. |

Run commands with `bash run-cli.sh <command>` in the checkout or with the deployed `app/run-cli.sh`. Use a disposable download and test destination when verifying a new setup. A successful scan removes staged copies, while the Deluge download itself remains in place.

## Deploy and schedule

1. Set the deployment and runtime settings in the local `.env`. Verify SSH access to the deployment host using the configured host or alias.
2. Run `bash deploy.sh` from the checkout. The script builds a self-contained Linux x64 release, uploads it over SSH, and installs it under `DEPLOY_REMOTE_ROOT/app`. The deployed `app/.env` contains the CLI settings and is readable only by its owner. Install changes by updating the local `.env` and redeploying.
3. On the Linux host, create the configured log directory and the `series` subdirectory of the completed directory. The installer creates `data` and `logs` under the install root, and these survive redeployment. Keep media, mappings, and logs outside the replaceable `app` directory.
4. Run the Deluge hook and scheduled scan as the deployment account so they can read `app/.env`. That account needs read access to completed Deluge downloads, write access to local runtime directories, and access to the SFTP key and destination.
5. In Deluge, enable [Execute](https://github.com/deluge-torrent/deluge/tree/develop/deluge/plugins/Execute) and add the absolute path to `app/deluge-hook.sh` for the **Torrent Complete** event. Configure this only for downloads you intend to process.
6. Run `app/run-scan.sh cron` manually once before scheduling it. For example, to scan every 15 minutes, add a crontab entry under the deployment account and replace the illustrative path:

   ```cron
   */15 * * * * /srv/torrent-automover/app/run-scan.sh cron
   ```

An existing installation should update its Deluge and cron paths to the scripts in `app/`. Keep the original logs and staging paths in `.env` when migrating to preserve the existing state and files.

## Troubleshooting

- **No files processed** - Check the download category and the two path arguments. Deluge passes the download directory and torrent name separately.
- **Filename went to the failed folder** - Try `test-pattern` with the basename. Check the process logs and review any series mappings.
- **Scan fails before uploading** - Check that the completed `series` directory exists and that the service account can read the SSH key and reach the SFTP host. Check the transfer log for the first error.
- **Deployment requires a variable you already set** - Check which environment file the script is loading and whether it uses the assinged syntax.
