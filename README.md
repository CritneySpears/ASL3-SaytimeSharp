# ASL3 SaytimeSharp

C# time and weather announcements for an AllStarLink 3 Raspberry Pi node. The app concatenates the existing recorded `.gsm` clips and plays them on the local node only.

```bash
/usr/sbin/asterisk -rx "rpt localplay NODE /var/lib/asterisk/asl3-saytime/announce-PID"
```

`localplay` stays on the local node. This project does not send announcements to connected nodes.

## What it fixes

The older Perl installer writes `/tmp/current-time` and cache files from a root cron job. A later DTMF run as `asterisk` cannot replace those files, so the node can replay an old time. Weather also depends on a separate cache timer, and a failed update can leave stale conditions on air.

SaytimeSharp runs as `asterisk`, writes a unique announcement file under `/var/lib/asterisk/asl3-saytime/`, and never lets a weather failure block the time announcement.

## Requirements

- ASL3 on a Raspberry Pi (`linux-arm64`)
- Recorded clips in `/usr/local/share/asterisk/sounds/custom`, or permission for the installer to download the same `sound_files.zip` used by the Perl installer
- The `asterisk` user

The published binary is self-contained. The Pi does not need a system .NET install.

## Install on the Pi from GitHub

Once the repository is public and a GitHub release exists, install on the node with:

```bash
curl -fsSL https://github.com/CritneySpears/ASL3-SaytimeSharp/releases/latest/download/install.sh -o /tmp/asl3-saytime-install.sh
sudo bash /tmp/asl3-saytime-install.sh
```

The installer downloads `asl3-saytime-linux-arm64.tar.gz` from the latest release, checks the published SHA-256 file when present, and installs the self-contained binary. The Pi does not need a .NET SDK or a GitHub token.

While the repository is still private, release downloads need a token with Contents read access. The same installer uses that token when it is set, and switches to the public download URLs when it is not:

```bash
export SAYTIME_GITHUB_TOKEN=ghp_your_token
ASSET_URL="$(python3 - <<'PY'
import json, os, urllib.request
token = os.environ["SAYTIME_GITHUB_TOKEN"]
request = urllib.request.Request(
    "https://api.github.com/repos/CritneySpears/ASL3-SaytimeSharp/releases/latest",
    headers={
        "Authorization": f"Bearer {token}",
        "Accept": "application/vnd.github+json",
        "User-Agent": "asl3-saytime-install",
    },
)
with urllib.request.urlopen(request) as response:
    release = json.load(response)
print(next(asset["url"] for asset in release["assets"] if asset["name"] == "install.sh"))
PY
)"
curl -fL -H "Authorization: Bearer ${SAYTIME_GITHUB_TOKEN}" -H "Accept: application/octet-stream" \
  -H "User-Agent: asl3-saytime-install" "$ASSET_URL" -o /tmp/asl3-saytime-install.sh
sudo -E bash /tmp/asl3-saytime-install.sh
```

After the repository is public, use the first install command and leave `SAYTIME_GITHUB_TOKEN` unset.

Create a release by tagging a reviewed commit that already contains the release workflow:

```bash
git tag v0.1.0
git push origin v0.1.0
```

The `release` workflow then publishes the linux-arm64 archive, checksum, and installer. A manual run of that workflow creates a pre-release, and is available after the workflow file is on `main`.

## Build locally

On a development machine with the .NET 10 SDK:

```bash
dotnet test
./deploy/publish.sh
```

From PowerShell:

```powershell
dotnet publish src/Asl3Saytime/Asl3Saytime.csproj -c Release -r linux-arm64 --self-contained true -p:PublishSingleFile=true -o artifacts/linux-arm64
Copy-Item deploy\saytime.sample.json, deploy\install.sh, deploy\cron.example artifacts\linux-arm64\
New-Item -ItemType Directory -Force artifacts\linux-arm64\systemd | Out-Null
Copy-Item deploy\systemd\* artifacts\linux-arm64\systemd\
```

Copy `artifacts/linux-arm64/` to the Pi, then:

```bash
sudo ./install.sh
```

A local `install.sh` uses the files next to it when they are present, and downloads the latest GitHub release when they are not.

## Configure

Edit `/etc/asterisk/local/saytime.json`:

```json
{
  "Node": "58176",
  "Location": "London",
  "CountryCode": "GB",
  "WeatherProvider": "openmeteo",
  "WeatherApiKey": "",
  "TimeFormat": "12",
  "TempUnit": "C",
  "AnnounceFeelsLike": false,
  "AnnounceHumidity": false,
  "SoundsDir": "/usr/local/share/asterisk/sounds/custom",
  "CacheMaxAgeMinutes": 20,
  "CacheHardMaxAgeMinutes": 90,
  "RuntimeDir": "/var/lib/asterisk/asl3-saytime"
}
```

`Location` accepts a place name, postal code, ICAO code, or `lat,lon`. Place names and postal codes are resolved with the Open-Meteo geocoding API and `CountryCode`, so a UK postcode does not need a US ZIP.

`WeatherProvider` can be `openmeteo`, `metno`, or `weatherapi`. Open-Meteo is the default and needs no key. MET Norway is used with an identifying User-Agent, coordinates rounded to 4 decimal places, and `Expires` / `If-Modified-Since` caching. WeatherAPI.com is optional and needs `WeatherApiKey`.

## Commands

```bash
sudo -u asterisk /opt/asl3-saytime/saytime announce
sudo -u asterisk /opt/asl3-saytime/saytime refresh
sudo -u asterisk /opt/asl3-saytime/saytime status
sudo -u asterisk /opt/asl3-saytime/saytime install-check
```

- `announce` builds a fresh announcement and plays it locally. Hourly timers, cron, and DTMF all call this.
- `refresh` updates `/var/lib/asterisk/asl3-saytime/weather.json` only.
- `status` prints config, cache age, and the phrase list without playing audio.
- `install-check` verifies the node number, sounds, Asterisk CLI access, and runtime directory.

If the cache is younger than `CacheMaxAgeMinutes`, `announce` uses it. Otherwise it refreshes first. If the refresh fails, the last good weather is used only while it is still within `CacheHardMaxAgeMinutes`. Older than that, the node announces the time only.

## Schedule

The installer enables systemd timers as `User=asterisk`:

- `asl3-saytime-refresh.timer` runs `saytime refresh` at minutes 7, 22, 37, and 52
- `asl3-saytime-announce.timer` runs `saytime announce` at minute 0

Cron is also supported, as long as the jobs are in the `asterisk` crontab:

```bash
crontab -u asterisk -e
```

```cron
*/15 * * * * /opt/asl3-saytime/saytime refresh
0 * * * * /opt/asl3-saytime/saytime announce
```

Every 30 minutes:

```cron
0,30 * * * * /opt/asl3-saytime/saytime announce
```

Daytime only:

```cron
0 8-21 * * * /opt/asl3-saytime/saytime announce
```

Use either systemd or cron, not both. A root cron job is unsupported.

## DTMF

Add this to `rpt.conf`. The installer prints the line and does not edit `rpt.conf`:

```ini
81 = cmd,/opt/asl3-saytime/saytime announce
```

## Migrating from KD5FMU saytime

Remove the old root cron entry and weather timer before enabling this install, so the two do not both announce:

```bash
sudo crontab -e
sudo systemctl disable --now asl3-weatherapi-update.timer
```

## Phase 2

Wind, rain, forecasts, and severe-weather alerts are planned later. Phase 1 stays limited to time and current conditions.
