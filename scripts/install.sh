#!/usr/bin/env bash
# 在 Linux 或容器内安装 runtop 到 PATH（与目标 .NET 进程同环境，按 PID attach）
#
# 从 GitHub Release 安装:
#   curl -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.2
#
# 从本地已构建目录安装（dotnet publish 输出目录，须含 runtop 二进制）:
#   ./scripts/install.sh --local ./out
#
# 环境变量:
#   RUNTOP_VERSION   版本号，默认 latest（使用 GitHub 最新 release）
#   INSTALL_DIR      安装目录，默认 /usr/local/bin
#   RUNTOP_REPO      GitHub 仓库，默认 typesbb/RunTop

set -euo pipefail

REPO="${RUNTOP_REPO:-typesbb/RunTop}"
VERSION="${RUNTOP_VERSION:-}"
INSTALL_DIR="${INSTALL_DIR:-/usr/local/bin}"
LOCAL_DIR=""
RID="linux-x64"

usage() {
  cat <<'EOF'
Usage: install.sh [options]

  -v, --version VER   Release 版本，如 0.1.2（对应 tag v0.1.2）
  -l, --local DIR     从本地 publish 目录安装（含 runtop 二进制）
  -d, --dir DIR       安装目标目录（默认 /usr/local/bin）
  -h, --help          显示帮助

示例:
  install.sh -v 0.1.2
  install.sh --local ./out
  INSTALL_DIR=$HOME/.local/bin install.sh -v 0.1.2
EOF
}

# GitHub/部分容器环境 HTTP/2 易 PROTOCOL_ERROR；优先 HTTP/1.1，失败再重试。
curl_get() {
  local url="$1"
  local out="$2"
  if curl --http1.1 -fsSL --retry 3 --retry-delay 1 "$url" -o "$out"; then
    return 0
  fi
  echo "warn: HTTP/1.1 download failed, retrying default curl ..." >&2
  curl -fsSL --retry 3 --retry-delay 1 "$url" -o "$out"
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    -v|--version) VERSION="$2"; shift 2 ;;
    -l|--local) LOCAL_DIR="$2"; shift 2 ;;
    -d|--dir) INSTALL_DIR="$2"; shift 2 ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown option: $1" >&2; usage; exit 1 ;;
  esac
done

install_binary() {
  local src="$1"
  if [[ ! -f "$src" ]]; then
    echo "error: binary not found: $src" >&2
    exit 1
  fi
  mkdir -p "$INSTALL_DIR"
  install -m 755 "$src" "$INSTALL_DIR/runtop"
  echo "Installed: $INSTALL_DIR/runtop"
  if "$INSTALL_DIR/runtop" --version >/dev/null 2>&1; then
    "$INSTALL_DIR/runtop" --version
  fi
}

if [[ -n "$LOCAL_DIR" ]]; then
  install_binary "$(cd "$LOCAL_DIR" && pwd)/runtop"
  exit 0
fi

if [[ -z "$VERSION" ]]; then
  echo "Resolving latest release from GitHub ..."
  TMP_JSON="$(mktemp)"
  curl_get "https://api.github.com/repos/${REPO}/releases/latest" "$TMP_JSON"
  VERSION="$(grep -oP '"tag_name"\s*:\s*"v\K[^"]+' "$TMP_JSON" || true)"
  rm -f "$TMP_JSON"
  if [[ -z "$VERSION" ]]; then
    echo "error: could not resolve latest version. Use -v 0.1.2" >&2
    exit 1
  fi
fi

TAG="v${VERSION}"
ARCHIVE="runtop-${RID}-v${VERSION}.tar.gz"
URL="https://github.com/${REPO}/releases/download/${TAG}/${ARCHIVE}"

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Downloading ${URL} ..."
if ! curl_get "$URL" "$TMP/archive.tar.gz"; then
  echo "error: download failed. Try manually:" >&2
  echo "  curl --http1.1 -fsSL \"$URL\" -o /tmp/${ARCHIVE}" >&2
  echo "  tar -xzf /tmp/${ARCHIVE} -C /usr/local/bin runtop && chmod +x /usr/local/bin/runtop" >&2
  exit 1
fi

if ! tar -tzf "$TMP/archive.tar.gz" >/dev/null 2>&1; then
  echo "error: downloaded archive is corrupt or incomplete" >&2
  exit 1
fi

tar -xzf "$TMP/archive.tar.gz" -C "$TMP"
install_binary "$TMP/runtop"

echo ""
echo "Usage in this environment (same PID namespace as target app):"
echo "  runtop --version"
echo "  runtop list"
echo "  runtop attach -p <pid>"
echo "  runtop attach -n <process-name>"
