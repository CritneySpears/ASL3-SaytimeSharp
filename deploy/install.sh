#!/usr/bin/env bash
set -euo pipefail

PREFIX="/opt/asl3-saytime"
CONFIG_DIR="/etc/asterisk/local"
CONFIG_FILE="$CONFIG_DIR/saytime.json"
RUNTIME_DIR="/var/lib/asterisk/asl3-saytime"
SOUNDS_DIR="/usr/local/share/asterisk/sounds/custom"
SYSTEMD_DIR="/etc/systemd/system"
SOUND_ZIP_URL="http://198.58.124.150/tw/sound_files.zip"
GITHUB_REPO="CritneySpears/ASL3-SaytimeSharp"
RELEASE_ASSET="asl3-saytime-linux-arm64.tar.gz"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOWNLOAD_DIR=""
GITHUB_USER_AGENT="asl3-saytime-install"

log() {
  echo "$(date '+%Y-%m-%d %H:%M:%S') installer: $*"
}

die() {
  echo "$(date '+%Y-%m-%d %H:%M:%S') installer ERROR: $*" >&2
  exit 1
}

need_root() {
  [ "$(id -u)" -eq 0 ] || die "Please run with sudo or as root."
}

cleanup() {
  if [ -n "$DOWNLOAD_DIR" ] && [ -d "$DOWNLOAD_DIR" ]; then
    rm -rf "$DOWNLOAD_DIR"
  fi
}

package_ready() {
  local root="$1"
  { [ -x "$root/saytime" ] || [ -f "$root/saytime" ]; } || return 1
  [ -f "$root/saytime.sample.json" ] || return 1
  [ -f "$root/systemd/asl3-saytime-refresh.service" ] || return 1
  [ -f "$root/systemd/asl3-saytime-refresh.timer" ] || return 1
  [ -f "$root/systemd/asl3-saytime-announce.service" ] || return 1
  [ -f "$root/systemd/asl3-saytime-announce.timer" ] || return 1
}

github_latest_asset_api_url() {
  local asset_name="$1"
  command -v python3 >/dev/null || die "python3 is required to download a private GitHub release."
  python3 - "$GITHUB_REPO" "$asset_name" <<'PY'
import json
import os
import sys
import urllib.error
import urllib.request

repo, asset_name = sys.argv[1], sys.argv[2]
token = os.environ.get("SAYTIME_GITHUB_TOKEN", "")
if not token:
    sys.exit(2)

request = urllib.request.Request(
    f"https://api.github.com/repos/{repo}/releases/latest",
    headers={
        "Authorization": f"Bearer {token}",
        "Accept": "application/vnd.github+json",
        "User-Agent": "asl3-saytime-install",
        "X-GitHub-Api-Version": "2022-11-28",
    },
)
try:
    with urllib.request.urlopen(request) as response:
        release = json.load(response)
except urllib.error.HTTPError as error:
    sys.stderr.write(f"GitHub API returned HTTP {error.code} for the latest release.\n")
    sys.exit(1)

for asset in release.get("assets", []):
    if asset.get("name") == asset_name:
        print(asset["url"])
        sys.exit(0)

sys.stderr.write(f"Latest release is missing asset {asset_name}.\n")
sys.exit(1)
PY
}

download_release_asset() {
  local asset_name="$1"
  local dest="$2"
  local required="${3:-yes}"
  local url

  if [ -n "${SAYTIME_GITHUB_TOKEN:-}" ]; then
    url="$(github_latest_asset_api_url "$asset_name")" || {
      [ "$required" = "yes" ] && die "Could not find $asset_name on the latest GitHub release."
      return 1
    }
    curl -fL \
      -H "Authorization: Bearer ${SAYTIME_GITHUB_TOKEN}" \
      -H "Accept: application/octet-stream" \
      -H "User-Agent: ${GITHUB_USER_AGENT}" \
      "$url" -o "$dest" || {
        [ "$required" = "yes" ] && die "Could not download $asset_name from the latest GitHub release."
        return 1
      }
    return 0
  fi

  url="https://github.com/${GITHUB_REPO}/releases/latest/download/${asset_name}"
  if [ "$required" = "yes" ]; then
    log "Downloading $url"
    curl -fL "$url" -o "$dest" || die "Could not download the latest GitHub release. Publish a release first, set SAYTIME_GITHUB_TOKEN if the repo is private, or copy a local linux-arm64 build next to this installer."
  else
    curl -fsL "$url" -o "$dest"
  fi
}

ensure_package() {
  if package_ready "$HERE"; then
    return 0
  fi

  if package_ready "$HERE/linux-arm64"; then
    HERE="$HERE/linux-arm64"
    return 0
  fi

  command -v curl >/dev/null || die "curl is required to download the GitHub release."
  command -v tar >/dev/null || die "tar is required to extract the GitHub release."

  DOWNLOAD_DIR="$(mktemp -d /tmp/asl3-saytime-install.XXXXXX)"
  local archive="$DOWNLOAD_DIR/$RELEASE_ASSET"

  download_release_asset "$RELEASE_ASSET" "$archive" yes

  if download_release_asset "${RELEASE_ASSET}.sha256" "$DOWNLOAD_DIR/$RELEASE_ASSET.sha256" no; then
    if command -v sha256sum >/dev/null; then
      (cd "$DOWNLOAD_DIR" && sha256sum -c "$RELEASE_ASSET.sha256") || die "Release archive checksum did not match."
    fi
  else
    log "No release checksum was published; continuing without SHA-256 verification."
  fi

  tar -xzf "$archive" -C "$DOWNLOAD_DIR" || die "Could not extract $RELEASE_ASSET"
  HERE="$DOWNLOAD_DIR"
  package_ready "$HERE" || die "The GitHub release archive is missing the saytime binary or installer files."
  chmod +x "$HERE/saytime" "$HERE/install.sh" 2>/dev/null || true
}

install_binary() {
  local binary=""
  if [ -f "$HERE/saytime" ]; then
    binary="$HERE/saytime"
  else
    die "Could not find the published saytime binary."
  fi

  mkdir -p "$PREFIX"
  install -m 0755 "$binary" "$PREFIX/saytime"
  chown root:root "$PREFIX/saytime"
}

install_config() {
  mkdir -p "$CONFIG_DIR"
  if [ ! -f "$CONFIG_FILE" ]; then
    install -m 0640 -o root -g asterisk "$HERE/saytime.sample.json" "$CONFIG_FILE"
    log "Wrote sample config to $CONFIG_FILE"
  else
    install -m 0640 -o root -g asterisk "$HERE/saytime.sample.json" "${CONFIG_FILE}.sample"
    log "$CONFIG_FILE already exists; sample saved as ${CONFIG_FILE}.sample"
  fi
}

install_runtime() {
  mkdir -p "$RUNTIME_DIR"
  chown asterisk:asterisk "$RUNTIME_DIR"
  chmod 0755 "$RUNTIME_DIR"
}

install_sounds() {
  mkdir -p "$SOUNDS_DIR"
  local count
  count="$(find "$SOUNDS_DIR" -type f -name '*.gsm' 2>/dev/null | wc -l | awk '{print $1}')"
  if [ "$count" -ge 20 ]; then
    log "Recorded voice files already appear to exist in $SOUNDS_DIR; skipping download."
    return 0
  fi

  command -v curl >/dev/null || die "curl is required to download the recorded clips."
  command -v unzip >/dev/null || die "unzip is required to extract the recorded clips."

  log "Downloading recorded voice files from $SOUND_ZIP_URL"
  local zip="/tmp/asl3-saytime-sound_files.zip"
  rm -f "$zip"
  local curl_opts=(-fL --retry 3 --retry-delay 2 --connect-timeout 20)
  if ! curl "${curl_opts[@]}" -4 "$SOUND_ZIP_URL" -o "$zip"; then
    log "IPv4 download failed; trying again without forcing IPv4."
    curl "${curl_opts[@]}" "$SOUND_ZIP_URL" -o "$zip" || die "Could not download recorded voice files from $SOUND_ZIP_URL. On a machine that can reach it, download that zip, copy it to the Pi, then run: unzip -o sound_files.zip -d $SOUNDS_DIR"
  fi
  unzip -o "$zip" -d "$SOUNDS_DIR" >/dev/null || die "Could not extract recorded voice files."
  chown -R asterisk:asterisk "$SOUNDS_DIR" 2>/dev/null || true
  chmod -R a+rX "$SOUNDS_DIR"
}

install_systemd() {
  install -m 0644 "$HERE/systemd/asl3-saytime-refresh.service" "$SYSTEMD_DIR/asl3-saytime-refresh.service"
  install -m 0644 "$HERE/systemd/asl3-saytime-refresh.timer" "$SYSTEMD_DIR/asl3-saytime-refresh.timer"
  install -m 0644 "$HERE/systemd/asl3-saytime-announce.service" "$SYSTEMD_DIR/asl3-saytime-announce.service"
  install -m 0644 "$HERE/systemd/asl3-saytime-announce.timer" "$SYSTEMD_DIR/asl3-saytime-announce.timer"
  systemctl daemon-reload
  systemctl enable --now asl3-saytime-refresh.timer
  systemctl enable --now asl3-saytime-announce.timer
}

print_done() {
  cat <<EOF

Install complete.

Edit the node, location, country, and units:
  sudo nano $CONFIG_FILE

Then check the node:
  sudo -u asterisk $PREFIX/saytime install-check
  sudo -u asterisk $PREFIX/saytime status

Add this line to rpt.conf. The installer does not edit rpt.conf:
  81 = cmd,/opt/asl3-saytime/saytime announce

Hourly playback uses the systemd timers, running as asterisk.
If you prefer cron, disable the timers and put the jobs in the asterisk crontab:

  systemctl disable --now asl3-saytime-refresh.timer asl3-saytime-announce.timer
  crontab -u asterisk -e

  */15 * * * * /opt/asl3-saytime/saytime refresh
  0 * * * * /opt/asl3-saytime/saytime announce

Do not use both systemd and cron, or the node will announce twice.
Do not use a root crontab. Files written as root prevent a later DTMF run from replacing the announcement.

If the older KD5FMU saytime install is present, remove its root cron entry and weather timer before enabling this one:
  sudo crontab -e
  sudo systemctl disable --now asl3-weatherapi-update.timer

EOF
}

main() {
  need_root
  trap cleanup EXIT
  command -v systemctl >/dev/null || die "systemd is required."
  id asterisk >/dev/null 2>&1 || die "The asterisk user was not found."
  ensure_package
  install_binary
  install_config
  install_runtime
  install_sounds
  install_systemd
  print_done
}

main "$@"
