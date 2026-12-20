#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${1:-$ROOT/artifacts/linux-arm64}"
ARCHIVE="${2:-$ROOT/artifacts/asl3-saytime-linux-arm64.tar.gz}"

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

mkdir -p "$(dirname "$ARCHIVE")"
tar -C "$OUT" -czf "$ARCHIVE" \
  saytime \
  install.sh \
  saytime.sample.json \
  cron.example \
  systemd

if command -v sha256sum >/dev/null; then
  sha256sum "$ARCHIVE" | awk '{print $1 "  asl3-saytime-linux-arm64.tar.gz"}' > "${ARCHIVE}.sha256"
elif command -v shasum >/dev/null; then
  shasum -a 256 "$ARCHIVE" | awk '{print $1 "  asl3-saytime-linux-arm64.tar.gz"}' > "${ARCHIVE}.sha256"
fi

echo "Published linux-arm64 files to $OUT"
echo "Packed release archive at $ARCHIVE"
