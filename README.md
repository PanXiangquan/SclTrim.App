# IEC 61850 SCL 工具（SclTrim）

Avalonia + .NET 10。离线 SCL 工程 + 独立在线协议栈抽象。

本仓库只有界面。核心库和在线协议栈都用 NuGet 包引用，源码不在这里：

- [SclTrim.Core](https://github.com/PanXiangquan/SclTrim.Core)：`SclTrim.Abstractions`、`SclTrim.Core`
- [Iec61850.Online](https://github.com/PanXiangquan/Iec61850.Online)：`Iec61850.Online.Abstractions`、`Iec61850.Online.Libiec61850`

含完整源码的快照仍在私有仓库 [SclTrim](https://github.com/PanXiangquan/SclTrim)。

还原时会找两处，都不会把 `.cs` 源码拉下来：

- 本仓库的 `packages/scltrim`（目录在仓库里，里面的 `.nupkg` 不提交）
- GitHub Packages：`https://nuget.pkg.github.com/PanXiangquan/index.json`（私有，令牌需要 `read:packages`，写在用户级 NuGet 配置里，不要写进仓库）

- [ARCHITECTURE.md](ARCHITECTURE.md)
- [FEATURES.md](FEATURES.md)（与 OpenSCD / RiseClipse / 标准对照）

## 界面 Tab

按文件类型分组：①查阅 · ②装置工程 · ③一次/交换 · ④在线MMS（打开 SCD/ICD/CID… 后只显示允许的操作）

## 构建 / 运行

工程已统一 **net10.0**（`Directory.Build.props` + `global.json`）。

```bat
dotnet build SclTrim.sln -c Debug
启动.bat
```

Visual Studio 调试：启动项目选 **SclTrim.Desktop**，配置 **Debug | Any CPU**（或 x64），用配置里的 **SclTrim.Desktop** 配置文件启动（`dotnet exec`，不要直接跑 exe）。若仍弹「必须安装或更新 .NET」，说明走了旧的 `SclTrim.Desktop.exe` 宿主。

双击 `Debug\SclTrim.Desktop.exe` 也可能弹同一框：请用 `Debug\启动SCL工具.bat`，或 `发布-独立运行.bat` 生成自带运行时的包。

Avalonia 包里的 `tools/net8.0/designer/Avalonia.Designer.HostApp.dll` **只给 IDE 预览器**，不是程序目标框架，无法也不需要改成 net10。
