# ASL3-SaytimeSharp

C# time and weather announcements for an ASL3 Raspberry Pi node.

This branch adds Open-Meteo, MET Norway, and optional WeatherAPI providers, Open-Meteo geocoding, and an asterisk-owned weather cache. Playback and the Pi installer land in later pull requests.

## Commands

```bash
saytime announce
saytime refresh
saytime status
saytime install-check
```

Config defaults to `/etc/asterisk/local/saytime.json`.
