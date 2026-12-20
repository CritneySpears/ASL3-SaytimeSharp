# ASL3-SaytimeSharp

C# time and weather announcements for an ASL3 Raspberry Pi node.

This branch concatenates recorded GSM clips, plays them with `rpt localplay`, and locks overlapping announcements. The linux-arm64 publish, systemd units, and installer land in the next pull request.

## Commands

```bash
saytime announce
saytime refresh
saytime status
saytime install-check
```

Config defaults to `/etc/asterisk/local/saytime.json`.
