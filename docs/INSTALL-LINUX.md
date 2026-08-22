# Linux / 容器内安装 RunTop

[English](INSTALL-LINUX.en.md) | **简体中文**

RunTop 应在**与目标 .NET 应用相同的环境**里运行（同一台 Linux 主机、同一容器、或共享 PID 的 sidecar），通过 **PID / 进程名** attach，而不是单独拉一个「RunTop 镜像」去远程监控。

## 方式一：安装脚本（推荐）

在目标机器或容器内执行（需 `curl`、`tar`）：

```bash
# 指定版本（与 GitHub Release tag 一致，不含 v 前缀）
curl --http1.1 -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.3

# 安装到用户目录（无 root 时）
curl --http1.1 -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.3 -d "$HOME/.local/bin"
export PATH="$HOME/.local/bin:$PATH"
```

验证：

```bash
runtop --version
runtop list
runtop attach -p 1    # 示例：按实际 PID
```

## 方式二：手动解压 Release 包

从 [GitHub Releases](https://github.com/typesbb/RunTop/releases) 下载 `runtop-linux-x64-v*.tar.gz`：

```bash
tar -xzf runtop-linux-x64-v0.1.3.tar.gz
sudo install -m 755 runtop /usr/local/bin/runtop
runtop list
```

## 方式三：写入应用容器镜像（在目标容器里自带 runtop）

在**你的应用** Dockerfile 中安装，而不是使用单独的 RunTop 镜像：

```dockerfile
ARG RUNTOP_VERSION=0.1.3
RUN curl --http1.1 -fsSL "https://github.com/typesbb/RunTop/releases/download/v${RUNTOP_VERSION}/runtop-linux-x64-v${RUNTOP_VERSION}.tar.gz" \
    | tar -xz -C /usr/local/bin runtop \
    && chmod +x /usr/local/bin/runtop
```

进入该容器后：

```bash
runtop list
runtop attach -n dotnet    # 或 attach -p <目标 pid>
```

## 方式四：从源码在容器内构建

```bash
git clone https://github.com/typesbb/RunTop.git
cd RunTop
dotnet publish src/RunTop/RunTop.csproj -c Release -r linux-x64 --self-contained -o ./out
./scripts/install.sh --local ./out
```

## 使用注意

| 场景 | 说明 |
|------|------|
| **同一容器** | 应用与 `runtop` 同容器时，直接 `runtop attach -p <pid>` |
| **Kubernetes** | 常用 `kubectl exec -it <pod> -- runtop attach -p 1`（容器内需已安装 runtop） |
| **权限** | attach 通常需与目标进程**同一用户**；部分环境需 `CAP_SYS_PTRACE` 等策略 |
| **TUI** | 需要交互终端（`-t`）；无 TTY 时仅适合 `list` / `poc` 等非 Live 命令 |
| **语言** | `--lang zh` / `--lang en` / `--lang auto`；TUI 中按 **`L`** 切换 |

## 不需要 Docker 镜像的原因

- 诊断基于本机 Diagnostic Port，**必须在能看到目标 PID 的命名空间里**执行。
- 单独分发 `runtop` 二进制更简单；由你在应用镜像或宿主机上安装即可。

Windows 安装见 [INSTALL-WINDOWS.md](INSTALL-WINDOWS.md)。
