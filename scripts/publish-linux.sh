#!/usr/bin/env bash
# 构建 Linux x64 自包含单文件并打 tar.gz
# 用法: ./scripts/publish-linux.sh [version]

set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

VERSION="${1:-}"
if [[ -z "$VERSION" ]]; then
  VERSION="$(grep -oP '(?<=<Version>)[^<]+' Directory.Build.props | head -1)"
fi

RID="linux-x64"
OUT="$ROOT/artifacts/publish/$RID"
ARCHIVE="$ROOT/artifacts/runtop-$RID-v$VERSION.tar.gz"

echo "Publishing RunTop $VERSION ($RID) ..."
rm -rf "$OUT"
mkdir -p "$OUT"

dotnet publish src/RunTop/RunTop.csproj \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -o "$OUT"

cp LICENSE.txt README.md "$OUT/" 2>/dev/null || true
tar -czf "$ARCHIVE" -C "$OUT" .

echo "Done:"
echo "  Folder: $OUT"
echo "  Archive: $ARCHIVE"
