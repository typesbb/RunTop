# RunTop 发布指南

## 发布产物

| 产物 | 平台 | 用户用法 |
|------|------|----------|
| **runtop-win-x64-v*.zip** | Windows x64 | 解压 → `runtop.exe` |
| **runtop-linux-x64-v*.tar.gz** | Linux x64 | 解压或 `scripts/install.sh` → `runtop` |

**不提供 RunTop 专用 Docker 镜像**：应在目标 Linux/容器内安装 `runtop`，与目标 .NET 进程同环境后按 PID attach。见 [INSTALL-LINUX.md](INSTALL-LINUX.md)。

版本号：`Directory.Build.props` → `<Version>`。

## 发布到哪里

### GitHub Releases（主渠道）

**https://github.com/typesbb/RunTop/releases**

- 上传 Windows zip、Linux tar.gz
- 写 Release Notes
- Linux 用户可用安装脚本指向该版本的 tar.gz

### 不需要

- ~~Docker Hub / ghcr.io 的 RunTop 镜像~~（改为在应用镜像或宿主机安装二进制）

### 以后可选

winget、Scoop、内部制品库镜像同步 tar.gz 等。

## 维护者本地打包

```powershell
# Windows
.\scripts\publish-windows.ps1
```

```bash
# Linux tar.gz
chmod +x scripts/publish-linux.sh scripts/install.sh
./scripts/publish-linux.sh
```

## 自动发版

打 tag 并推送：

```bash
git tag v0.1.0
git push origin v0.1.0
```

[`.github/workflows/release.yml`](../.github/workflows/release.yml) 会构建 zip + tar.gz 并创建 GitHub Release。

## 发版检查清单

- [ ]  bump `Directory.Build.props` 版本
- [ ]  `dotnet build -c Release` 通过
- [ ]  Windows zip 解压后 `runtop.exe list` 正常
- [ ]  Linux tar 解压 / `install.sh -v x.x.x` 后 `runtop list` 正常
- [ ]  Release Notes 已写
- [ ]  README / INSTALL-LINUX 中的版本示例已更新（如需要）
