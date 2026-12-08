# SclTrim

变电站 SCL 工程工具。用来打开 SCD、ICD、CID、IID、SSD，做查阅、装置工程、一次接线和 MMS 在线访问。

桌面程序用 Avalonia 和 .NET 10。SCL 的解析、裁剪、编辑，以及在线协议栈，通过 NuGet 包接进来，源码不在本仓库。

功能对照见 [FEATURES.md](FEATURES.md)，和 OpenSCD、RiseClipse、IEC 61850-6 的差异见 [COMPARISON.md](COMPARISON.md)。模块怎么拆见 [ARCHITECTURE.md](ARCHITECTURE.md)。

## 能做什么

打开文件后，顶栏只显示这种文件允许的操作。页分成四组：查阅、装置工程、一次/交换、在线 MMS。

**工程**

- 浏览 SCL 树，合并 ICD 到 SCD，把 SCD 裁成 CID，把 IID/CID 回写进工程
- 新建 SCD、ICD、CID、IID、SSD 骨架，改属性，按向导加元素，删除元素
- 保存、另存为，撤销和重做
- 虚端子 ExtRef、GOOSE/SV 订阅绑定，分配 MAC 和 APPID
- IED 重命名和删除，通信与控制块清单，SSD 结构与 SED 交换，单线图拖拽连线

**校验**

- 语义校验和官方 SCL 2007B4 XSD。语义错误会拦住合并、裁剪和回写
- 可选 RiseClipse。Java 17 用 1.2.x，Java 21 用 1.3.x。JAR 放在 `tools/riseclipse/`，没配则跳过，不挡操作
- 互操作校验和查阅页的校验是同一份报告，可以导出成文本

**在线**

- 在线 MMS 页连接装置，读模型和数据
- GOOSE / SV 目前是桩，接口留着，可以换成真机实现

示例文件在 `samples/`：`demo_station.scd`、`device_mu.icd`、`device_p1_updated.iid`。

## 环境

- Windows x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，`global.json` 要求 10.0.403，允许向前滚到同代更高版本
- 要用 RiseClipse 时，再装 JDK 17 或 21

## 编译和运行

```bat
git clone https://github.com/PanXiangquan/SclTrim.App.git
cd SclTrim.App
dotnet build SclTrim.sln -c Debug
启动.bat
```

`启动.bat` 用 `dotnet run` 启动 `SclTrim.Desktop`。在 Visual Studio 里把启动项目设为 **SclTrim.Desktop**，配置用 **Debug | Any CPU** 或 x64。调试走 `dotnet` 加载程序，不要直接跑旧的 `SclTrim.Desktop.exe`，否则会提示安装 .NET。

要给没装 SDK 的机器用，运行 `发布-独立运行.bat`。它会在 `发布\win-x64\` 生成带 .NET 10 运行时的程序，双击 `SclTrim.Desktop.exe` 即可。


## 仓库内容

| 路径 | 内容 |
| --- | --- |
| `工具/SclTrim.Ui` | 界面和视图模型 |
| `工具/SclTrim.Desktop` | 桌面程序入口 |
| `samples/` | 示例 SCL |
| `tools/xsd/SCL2007B4` | SCL 2007B4 模式，校验时使用，受随附 EULA 约束 |
| `tools/riseclipse/` | 可选的 RiseClipse JAR，不入库 |

XSD 缺失时，校验退回库里自带的结构子集。

## 开发备注

程序目标框架是 **net10.0**。Avalonia 设计器自带的 `Avalonia.Designer.HostApp` 仍是 net8，只给 IDE 预览器用，不用改。

真机 MMS 烟测可以设环境变量 `SCLTRIM_MMS_HOST`，端口和引用是可选项 `SCLTRIM_MMS_PORT`、`SCLTRIM_MMS_REF`。
