# Install RunTop on Linux / in containers

**English** | [简体中文](INSTALL-LINUX.md)

RunTop must run in the **same environment** as the target .NET app (same host, same container, or a sidecar with shared PID namespace). Attach by **PID or process name** — there is no separate “RunTop Docker image” for remote monitoring.

## Option 1: install script (recommended)

On the target machine or inside the container (`curl`, `tar` required):

```bash
# Version matches GitHub Release tag without the "v" prefix
curl --http1.1 -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.3

# User install dir when root is not available
curl --http1.1 -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.3 -d "$HOME/.local/bin"
export PATH="$HOME/.local/bin:$PATH"
```

Verify:

```bash
runtop --version
runtop list
runtop attach -p 1    # use the real PID
```

## Option 2: manual Release archive

Download `runtop-linux-x64-v*.tar.gz` from [GitHub Releases](https://github.com/typesbb/RunTop/releases):

```bash
tar -xzf runtop-linux-x64-v0.1.3.tar.gz
sudo install -m 755 runtop /usr/local/bin/runtop
runtop list
```

## Option 3: bake into your app image

Install into **your application** Dockerfile, not a standalone RunTop image:

```dockerfile
ARG RUNTOP_VERSION=0.1.3
RUN curl --http1.1 -fsSL "https://github.com/typesbb/RunTop/releases/download/v${RUNTOP_VERSION}/runtop-linux-x64-v${RUNTOP_VERSION}.tar.gz" \
    | tar -xz -C /usr/local/bin runtop \
    && chmod +x /usr/local/bin/runtop
```

Inside the container:

```bash
runtop list
runtop attach -n dotnet    # or attach -p <pid>
```

## Option 4: build from source in the container

```bash
git clone https://github.com/typesbb/RunTop.git
cd RunTop
dotnet publish src/RunTop/RunTop.csproj -c Release -r linux-x64 --self-contained -o ./out
./scripts/install.sh --local ./out
```

## Notes

| Scenario | Notes |
|----------|--------|
| **Same container** | `runtop attach -p <pid>` when app and runtop share the container |
| **Kubernetes** | `kubectl exec -it <pod> -- runtop attach -p 1` (runtop must be installed in the container) |
| **Permissions** | Same user as target process; some environments need `CAP_SYS_PTRACE` |
| **TUI** | Interactive terminal required (`-t`); without a TTY use `list` / `poc` only |

Diagnostic Port is local to the PID namespace — install the binary where you can see the target process.

Windows install: [INSTALL-WINDOWS.en.md](INSTALL-WINDOWS.en.md).
