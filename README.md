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

## Build

On a development machine with the .NET 10 SDK:

```bash
dotnet test
./deploy/publish.sh
```

From PowerShell:

```powershell
dotnet publish src/Asl3Saytime/Asl3Saytime.csproj -c Release -r linux-arm64 --self-contained true -p:PublishSingleFile=true -o artifacts/linux-arm64
```

Copy the publish output, `deploy/install.sh`, `deploy/saytime.sample.json`, `deploy/cron.example`, and `deploy/systemd/` to the Pi, then:

```bash
sudo ./install.sh
```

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
