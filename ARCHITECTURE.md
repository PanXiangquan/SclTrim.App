# IEC 61850 SCL 工具 — 架构说明

对齐 ProtocolTools：**界面与功能分离、接口驱动、最低耦合**。

本仓库只有界面。核心和在线协议栈是私有 NuGet 包，测试也在对应的私有仓库里。

## 目录

| 位置 | 职责 |
|------|------|
| NuGet `SclTrim.Abstractions`、`SclTrim.Core` | SCL 契约与实现，私有仓库 SclTrim.Core |
| NuGet `Iec61850.Online.Abstractions`、`Iec61850.Online.Libiec61850` | 在线协议栈，私有仓库 Iec61850.Online |
| `工具/SclTrim.Ui` | Avalonia Views/ViewModels |
| `工具/SclTrim.Desktop` | 组合根 |
| `samples/` | 示例 SCL |

依赖：

```
Desktop → Ui → SclTrim.Abstractions ← SclTrim.Core
Desktop → Iec61850.Online.Libiec61850 → Iec61850.Online.Abstractions
```

## 版本

.NET 10 · Avalonia 12.1.4 · CommunityToolkit.Mvvm 8.4.2
