#!/usr/bin/env bash
# 在 Linux 或容器内安装 runtop 到 PATH（与目标 .NET 进程同环境，按 PID attach）
#
# 从 GitHub Release 安装:
#   curl -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.0
#
# 从本地已解压目录安装:
#   ./scripts/install.sh --local ./artifacts/publish/linux-x64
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

  -v, --version VER   Release 版本，如 0.1.0（对应 tag v0.1.0）
  -l, --local DIR     从本地 publish 目录安装（含 runtop 二进制）
  -d, --dir DIR       安装目标目录（默认 /usr/local/bin）
  -h, --help          显示帮助

示例:
  install.sh -v 0.1.0
  install.sh --local ./artifacts/publish/linux-x64
  INSTALL_DIR=$HOME/.local/bin install.sh -v 0.1.0
EOF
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
  "$INSTALL_DIR/runtop" --help >/dev/null 2>&1 || "$INSTALL_DIR/runtop" -h >/dev/null 2>&1 || true
}

if [[ -n "$LOCAL_DIR" ]]; then
  install_binary "$(cd "$LOCAL_DIR" && pwd)/runtop"
  exit 0
fi

if [[ -z "$VERSION" ]]; then
  echo "Resolving latest release from GitHub ..."
  VERSION="$(curl -fsSL "https://api.github.com/repos/${REPO}/releases/latest" \
    | grep -oP '"tag_name"\s*:\s*"v\K[^"]+' || true)"
  if [[ -z "$VERSION" ]]; then
    echo "error: could not resolve latest version. Use -v 0.1.0" >&2
    exit 1
  fi
fi

TAG="v${VERSION}"
ARCHIVE="runtop-${RID}-v${VERSION}.tar.gz"
URL="https://github.com/${REPO}/releases/download/${TAG}/${ARCHIVE}"

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Downloading ${URL} ..."
curl -fsSL "$URL" -o "$TMP/archive.tar.gz"
tar -xzf "$TMP/archive.tar.gz" -C "$TMP"
install_binary "$TMP/runtop"

echo ""
echo "Usage in this environment (same PID namespace as target app):"
echo "  runtop list"
echo "  runtop attach -p <pid>"
echo "  runtop attach -n <process-name>"
