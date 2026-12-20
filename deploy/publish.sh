#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${1:-$ROOT/artifacts/linux-arm64}"

dotnet publish "$ROOT/src/Asl3Saytime/Asl3Saytime.csproj" \
  -c Release \
  -r linux-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o "$OUT"

cp "$ROOT/deploy/saytime.sample.json" "$OUT/"
cp "$ROOT/deploy/install.sh" "$OUT/"
cp "$ROOT/deploy/cron.example" "$OUT/"
mkdir -p "$OUT/systemd"
cp "$ROOT/deploy/systemd/"* "$OUT/systemd/"
chmod +x "$OUT/saytime" "$OUT/install.sh"

echo "Published linux-arm64 files to $OUT"
