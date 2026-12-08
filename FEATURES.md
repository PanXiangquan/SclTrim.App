# 功能对照：开源工具 / IEC 61850-6 / 本工具

参考：OpenSCD、RiseClipse、scl-lib、libiec61850、IEC 61850-6。
**完整对照与「谁更符合标准」的结论见 [COMPARISON.md](COMPARISON.md)。**

## 已实现

| 能力 | 对照 | 本工具 |
|------|------|--------|
| 多类型 SCL 浏览 | OpenSCD | 浏览树 |
| ICD→SCD 合并 | SCT | 合并 |
| SCD→CID 裁剪 | Export CID | 裁剪 |
| IID/CID 回写 | Update IED | 回写 |
| 基础/深度语义校验 | OpenSCD Templates / go-iec61850 rules | 校验 + 深度语义 |
| 官方/CoMPAS 2007B4 XSD | IEC SCL XSD | `tools/xsd/SCL2007B4`（优先）+ 内嵌子集回退 |
| RiseClipse 桥接 | RiseClipse CLI | 自动发现 JAR；JDK17→1.2.x / JDK21→1.3.x |
| 虚端子 ExtRef | Subscriber 查看 | 虚端子 + CSV |
| GOOSE/SV 订阅写回 | Subscriber Binding | 绑定 Tab |
| MAC/APPID 分配 | scl-lib generators | 自动分配 |
| SCL 语义比对 | Compare IED | 比对 |
| IED 重命名/删除 | Rename | IED编辑 |
| 通信/控制块/History | 工程导出 | 清单 |
| SSD 结构 + SED 交换 | SST / Ed2 | SSD/SED 子页 |
| SLD 拖拽连线 | OpenSCD SLD | Canvas 拖拽/连线；布局写入 `Private[@type=SclTrim-SLD]` |
| 真机 MMS | libiec61850 | `Iec61850.Online.Libiec61850` + 在线MMS Tab |
| 在线 GOOSE/SV 抽象 | libiec61850 | Stub（可替换） |

## 本次补齐（对齐 OpenSCD 编辑器语义）

补齐前本工具只能「打开 → 浏览/校验 → 导出」，不能新建工程、不能改元素、不能就地保存。
按 [COMPARISON.md](COMPARISON.md) 的结论，编辑器能力以 OpenSCD 为准移植，工程流程/官方校验/在线能力保留。

| 能力 | OpenSCD 对应 | 本工具实现 |
|------|--------------|------------|
| 新建 SCL 工程 | `NewProject` | 按 SCD/ICD/CID/IID/SSD 生成 2007B4 合规骨架（XSD sequence 顺序、引用闭环模板） |
| 就地保存 / 另存为 | `SaveProject` | 顶栏「保存 / 另存为」，写回当前路径 |
| 撤销 / 重做 | core edit event API | 内存快照栈（60 步），顶栏「撤销 / 重做」 |
| 元素级 CRUD | IED / Substation / Communication / Templates 编辑器 | 属性面板改属性、向导新建、删除元素；路径表达式定位 |
| 按 XSD sequence 插入 | 向导隐含顺序 | 显式 `ChildOrder` 表，插入点自动计算 |
| 元素文本内容 | wizard | `_text` 字段（P 的 IP、EnumVal 值、Voltage 等） |
| 新建元素向导 | `wizards/*`（55+） | 75 条 `WizardSpec`，按父元素名动态筛出可添加类型 |
| 数据类型模板一致性校验 | `ValidateTemplates` | `ValidateTemplates()`：id 唯一、lnClass/cdc/fc/ord、LNodeType→DOType→DA/BDA→DAType/EnumType 引用闭包 |
| 未引用元素清理 | Cleanup 编辑器 | `Cleanup()`：未引用 DataTypeTemplates、空 DataSet、孤立 GSE/SMV |
| 界面仿造 | app bar + 插件导航 | 顶栏按 Tab 分类（文件/工程/校验/订阅）；左侧工作区·编辑器·订阅按 61850-6 文件类型互锁 |
| GOOSE/SV 订阅矩阵 | Goose/SMV Subscriber Message/Data Binding | 双栏点选控制块/FCDA 与 LN，写 ExtRef；支持 later-binding |
| SubscriberInfo | `SubscriberInfo` | 顶栏「同步订阅者」：按 ExtRef 回写 `GSEControl/IEDName` |
| 导出 Communication | `ExportCommunication` | 顶栏「导出通信」：导出 Communication 段 XML |

向导覆盖：IED/AccessPoint/Server/LDevice/LN0/LN、DataSet/FCDA、ReportControl/GSEControl/
SampledValueControl/LogControl、OptFields/TrgOps/SmvOpts/RptEnabled/ClientLN、DOI/SDI/DAI/Val、
Inputs/ExtRef、LNodeType/DOType/DAType/EnumType/DO/SDO/DA/BDA/EnumVal、
Substation/VoltageLevel/Bay/ConductingEquipment/Terminal/ConnectivityNode/LNode/
PowerTransformer/TransformerWinding/TapChanger/Function/Process/Line、
Communication/SubNetwork/ConnectedAP/Address/P/GSE/SMV/PhysConn 等。

未采用（非 IEC 61850-6 核心）：Protocol104 编辑器、ABB/SEL 私有描述更新、Virtual Template IED。
仍存差距：NSD 驱动的 CDC/DA 语义检查、在线 GOOSE/SV 真机报文（接口与 Stub 已就绪）。

## 外来 ICD/SCD 互操作门槛

打开装置或全站文件后自动跑 **语义 + XSD**（可勾选再跑 RiseClipse）。顶栏「互操作校验」与查阅页「校验」同一套报告。

- **语义错误**：禁止合并 / 裁剪 / 回写，必须改源文件。
- **XSD / RiseClipse 错误**：默认同样拦截；仅当确认是模式过严或 JAR 环境问题时，才勾选「强制工程操作」。
- **RiseClipse 未配置**：记为跳过，不挡门槛。
- 「导出门槛报告」把发现项存成文本，作为与厂家互操作的验收记录。

## 说明

- **官方 IEC XSD**：默认自动使用仓库内 `tools/xsd/SCL2007B4`（CoMPAS 打包，受 EULA）；缺失时回退内嵌结构子集。
- **RiseClipse**：JAR 放 `tools/riseclipse/`；需 **Java 17+**（1.2.8）或 **Java 21+**（1.3.x）。构建会拷贝到输出目录。
- **SLD**：打开 SCL 后「SSD/SED/SLD → SLD 拖拽连线」；支持 ExtRef 自动连线与布局回写。
- **在线 MMS**：Desktop 注入 `Libiec61850MmsClient`；真机烟测可设环境变量 `SCLTRIM_MMS_HOST`（可选 `SCLTRIM_MMS_PORT` / `SCLTRIM_MMS_REF`）。
- **运行时**：应用统一 net10.0；双击 exe 需本机 .NET 10，或使用 `发布-独立运行.bat` 自包含包。IDE 里 Avalonia 预览器仍走 NuGet 的 net8 HostApp，与运行无关。

## 测试

```bat
dotnet test 测试\SclTrim.Core.Tests -c Debug
dotnet test 测试\Iec61850.Online.Tests -c Debug
```
