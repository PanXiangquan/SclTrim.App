# OpenSCD 与 SclTrim 功能对照 / 标准符合度结论

> 对照对象
> - A：`F:\下载\open-scd-main\open-scd-main`（OpenSCD 0.44.0，LF Energy CoMPAS 维护的 Web SCL 编辑器）
> - B：`E:\05 测试工具\61850`（SclTrim，Avalonia + .NET 10 桌面 SCL 工程工具）
>
> 对照基准：IEC 61850-6（SCL / SCD/ICD/CID/IID/SSD/SED）、IEC 61850-7-2/7-3/7-4/7-420（数据模型与 CDC）、IEC 61850-8-1（MMS/GOOSE/SV 映射）。
> 对照时间：2026-12-07。

---

## 1. 结论（先看这里）

**没有单一赢家，两者在不同层面符合标准；本次按「谁在该层面更符合标准就用谁」取并集。**

| 层面 | 更符合标准的一方 | 采纳方式 |
|------|------------------|----------|
| SCL 元素编辑模型（按 XSD 逐元素建模、向导、模板一致性、一次设备/通信/数据模型 CRUD） | **OpenSCD** | 已把 OpenSCD 的编辑器与 wizard 语义移植进 SclTrim |
| 工程流程（ICD→SCD 合并、SCD→CID 裁剪、IID/CID 回写、SED 交换、语义比对） | **SclTrim** | 保留 |
| 模式校验严格度（官方 2007B4 XSD、RiseClipse、深度语义规则） | **SclTrim** | 保留，并叠加 OpenSCD 式模板校验 |
| 在线协议能力（真机 MMS 读写、GOOSE/SV 订阅抽象） | **SclTrim** | 保留（OpenSCD 无在线能力） |
| 界面组织（顶栏工具栏 + 左侧插件导航 + 元素/属性/向导分区） | **OpenSCD** | 已仿造 |
| 插件化架构（运行时动态加载 Web 组件） | **OpenSCD** | 未照搬：桌面端改为静态插件导航 + 统一向导目录，避免引入 Web 运行时 |

判定依据：OpenSCD 的 `packages/plugins/src` 把 SCL XSD 的每个元素都做成了 editor/wizard/validator（约 184 个 TS 文件、55+ wizard、11 个编辑器、16 个菜单项），因此**在「SCL 文档是否可被完整构造与编辑」这一维度上它更贴合 IEC 61850-6**；但它本身不含官方 XSD 全量校验、不含 RiseClipse、不含在线 MMS，且其 ROADMAP 明确列出 SLD 可编辑、LogControl、Setting Group、Edition 1、通用 diff 等尚未实现。SclTrim 则相反：工程流程与校验 rigor 强，但补齐前**只能打开→浏览→导出，不能新建、不能改元素、不能就地保存**。

**补齐后的 SclTrim = OpenSCD 的编辑器能力 ∪ SclTrim 原有的工程流程 / 校验 / 在线能力**，功能上是两者的超集。

---

## 2. 两套源码概况

| 项 | OpenSCD | SclTrim（补齐后） |
|----|---------|-------------------|
| 技术栈 | TypeScript / Lit / Web Components / Snowpack / Nx monorepo | C# / .NET 10 / Avalonia 12 / CommunityToolkit.Mvvm |
| 形态 | 浏览器 PWA，插件动态加载 | Windows 桌面应用，接口驱动分层（Abstractions ← Core / Ui / Desktop） |
| 包结构 | `packages/{openscd,core,xml,forms,wizards,plugins,addons,distribution,external-plugins}` | `核心/{Abstractions,Core}`、`工具/{Ui,Desktop}`、`协议栈/*`、`测试/*` |
| 主要入口 | `packages/plugins/src/editors/*`、`menu/*`、`validators/*`、`wizards/*` | `核心/SclTrim.Core/Scl*Service.cs`、`工具/SclTrim.Ui/Views/*` |
| 数据校验 | `xmlvalidate.wasm`（XSD）+ `ValidateTemplates` + NSD 文件（7-2/7-3/7-4/7-420/8-1） | 官方 SCL2007B4 XSD + 内嵌结构子集 + RiseClipse 桥接 + 语义规则 + 模板一致性校验 |
| 在线能力 | 无 | `Iec61850.Online.*`：libiec61850 真机 MMS + GOOSE/SV Stub |

---

## 3. 功能对照矩阵

图例：✅ 已实现 / ◐ 部分实现 / ✗ 未实现 / — 不适用（非该形态目标）

### 3.1 文件与工程生命周期

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 | 采用来源 |
|------|---------|----------------|----------------|----------|
| 打开 SCL（SCD/ICD/CID/IID/SSD/SED…） | ✅ `OpenProject` | ✅ | ✅ | 双方 |
| **新建工程** | ✅ `NewProject` | ✗ | ✅ 按类型生成 2007B4 合规骨架（SCD/ICD/CID/IID/SSD） | **OpenSCD** |
| **就地保存 / 另存为** | ✅ `SaveProject` | ✗（仅另存导出） | ✅ Save / SaveAs | **OpenSCD** |
| **撤销 / 重做（编辑历史）** | ✅ core edit event API + History | ✗ | ✅ 内存快照栈（60 步） | **OpenSCD** |
| Header / History 查看 | ✅ `SclHistory` | ✅ 清单 | ✅ 清单 + Header/Hitem 可编辑 | 双方 |
| 多文件能力位（按类型决定可用操作） | ◐ | ✅ `SclWorkspaceCapabilities` | ✅ | SclTrim |

### 3.2 SCL 元素编辑（IEC 61850-6 核心）

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 | 采用来源 |
|------|---------|----------------|----------------|----------|
| IED / AccessPoint / Server / LDevice / LN0 / LN 增删改 | ✅ IED editor + wizards | ✗ | ✅ 向导 + 属性面板 + 删除 | **OpenSCD** |
| DataSet / FCDA / ReportControl / GSEControl / SampledValueControl / LogControl | ✅ wizards | ✗ | ✅ | **OpenSCD** |
| DOI / SDI / DAI / Val、Inputs / ExtRef / ClientLN | ✅ wizards | ✗（ExtRef 只读 CSV） | ✅ 可编辑 | **OpenSCD** |
| OptFields / TrgOps / SmvOpts / RptEnabled / Services 设置 | ✅ wizards | ✗ | ✅ | **OpenSCD** |
| DataTypeTemplates：LNodeType / DOType / DAType / EnumType / DO/SDO/DA/BDA/EnumVal | ✅ Templates editor + wizards | ✗ | ✅ | **OpenSCD** |
| 一次设备：Substation / VoltageLevel / Bay / ConductingEquipment / Terminal / ConnectivityNode / LNode / PowerTransformer / Winding / TapChanger / Function… | ✅ Substation editor + wizards | ◐（仅 SSD 结构预览、SED 交换） | ✅ 完整向导 | **OpenSCD** |
| 通信：SubNetwork / ConnectedAP / Address / P / GSE / SMV / PhysConn / BitRate / MinTime / MaxTime | ✅ Communication editor | ◐（仅清单 + 自动分配 MAC/APPID） | ✅ 可编辑 | **OpenSCD** |
| Protocol104（IEC 60870-5-104 映射） | ✅ `editors/Protocol104` | ✗ | ✗ | 未采用：非 61850-6 核心 |
| 按 XSD `sequence` 顺序插入子元素 | ✅ 向导隐含顺序 | — | ✅ 显式 `ChildOrder` 表 | **OpenSCD** |
| 元素文本内容编辑（P 的 IP、EnumVal 值、Voltage…） | ✅ | ✗ | ✅ `_text` 字段 | **OpenSCD** |
| 插件运行时动态装载 | ✅ Web 组件 | ✗ | ◐ 静态插件导航 + 统一向导目录 | 架构差异，未照搬 |

### 3.3 校验与清理

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 | 采用来源 |
|------|---------|----------------|----------------|----------|
| XSD 结构校验 | ✅ `ValidateSchema`（wasm） | ✅ 官方 2007B4 XSD + 内嵌子集 | ✅ 同左 | **SclTrim**（更严格） |
| 数据类型模板一致性校验（LNodeType→DOType→DA/BDA→DAType/EnumType、id 唯一、fc/ord） | ✅ `ValidateTemplates` | ◐ 部分类型引用检查 | ✅ 独立 `ValidateTemplates()`（12 类规则码） | **OpenSCD** |
| 深度语义规则（IED 拓扑、ExtRef、地址唯一性、DataSet 引用、控制块寻址） | ◐ | ✅ `SclValidateService` | ✅ | **SclTrim** |
| RiseClipse 官方一致性桥接 | ✗ | ✅ JDK17→1.2.x / JDK21→1.3.x | ✅ | **SclTrim** |
| NSD 驱动的 CDC/DA 语义检查（7-3/7-4/7-420/8-1） | ◐ 附带 NSD 文件 | ✗ | ✗ | 已知差距 |
| 清理未引用 DataTypeTemplates / 空 DataSet / 孤立 GSE-SMV | ✅ Cleanup editor | ◐ 裁剪时可删未引用类型 | ✅ 独立 `Cleanup()` | **OpenSCD** |
| 语义比对 / Compare IED | ◐ `CompareIED` | ✅ 全文件语义比对 | ✅ | **SclTrim** |

### 3.4 工程流程（SCT 工具链）

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 |
|------|---------|----------------|----------------|
| ICD/IID/CID 导入合并进 SCD | ✅ `ImportIEDs` / `Merge` | ✅ 含 Communication + DataTypeTemplates 合并 | ✅ |
| SCD→CID 裁剪导出（含 GOOSE/SV 对端、类型闭包） | ✅ Export CID | ✅ 可配置保留对端/绑定/剪枝 | ✅ |
| IID/CID 回写 SCD | ✅ `UpdateSubstation` / Update IED | ✅ | ✅ |
| SED / SSED 交换 | ◐ | ✅ 导入/导出 | ✅ |
| SSD 一次系统结构 | ◐ | ✅ 结构 + 布局 | ✅ |
| 厂商私有描述更新（ABB / SEL） | ✅ | ✗ | ✗（非标准，未采用） |
| Virtual Template IED（CoMPAS 扩展） | ✅ | ✗ | ✗（非标准，未采用） |
| 通信/控制块/History 清单与 CSV 导出 | ✅ `ExportCommunication` / `SubscriberInfo` | ✅ | ✅ |
| 虚端子 ExtRef 表 + CSV | ✅ Subscriber | ✅ | ✅ |
| GOOSE/SV 订阅绑定 + MAC/APPID 自动分配 | ✅ Subscriber 插件 | ✅ | ✅ |
| SLD 单线图拖拽连线与布局回写 | ◐（ROADMAP：可编辑 SLD 未完成） | ✅ Canvas 拖拽 + `Private[@type=SclTrim-SLD]` | ✅ |

### 3.5 在线协议能力

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 |
|------|---------|----------------|----------------|
| 真机 MMS 连接 / 读值 / 写值 | ✗ | ✅ `Iec61850.Online.Libiec61850` | ✅ |
| GOOSE / SV 订阅抽象（可替换实现） | ✗ | ✅ Stub + 接口 | ✅ |
| 在线 GOOSE/SV 真实报文 | ✗ | ◐ Stub | ◐ Stub（可替换） |

### 3.6 界面

| 能力 | OpenSCD | SclTrim 补齐前 | SclTrim 补齐后 |
|------|---------|----------------|----------------|
| 顶部 app bar / 菜单工具栏 | ✅ | ◐ 仅「打开」按钮 | ✅ 新建/打开/保存/另存为/撤销/重做/导入/合并/校验/模板校验/清理/导出通信/同步订阅者/帮助 |
| 左侧插件式导航 | ✅ | ✗（4 个分组 Tab） | ✅ IED/一次/通信/模板/4 个订阅矩阵/校验/工程流程/在线 MMS |
| 元素树 + 属性编辑 + 新建向导 + 校验结果分区 | ✅ | ✗ | ✅ IED TreeView + 通信/模板分组 + 面包屑 + 属性面板 + 向导 + 校验 DataGrid |
| GOOSE/SV ExtRef 绑定矩阵 | ✅ Message/Data Binding | ◐ 工程流程表单绑定 | ✅ 双栏矩阵（报文/数据、later-binding） |
| 底部运行日志 / 状态栏 | ◐ | ✅ | ✅ |
| 按文件类型动态显隐操作 | ◐ | ✅ | ✅ |

---

## 4. 标准符合度判定

| 标准条款 | 判定 |
|----------|------|
| IEC 61850-6 SCL 文档结构（元素、属性、sequence、命名空间、2007B4） | **OpenSCD 的编辑模型更完整**；SclTrim 补齐后以 `ChildOrder` 顺序表 + 官方 XSD 双重保障，新建骨架直接通过 `SclValidateService` 与 `ValidateTemplates` 校验 |
| IEC 61850-6 文件类型语义（ICD 不含实例通信参数、SSD 不含 IED 实例、SCD 含全站） | **SclTrim 更严格**：`SclWorkspaceCapabilities` + `NewProject` 按类型生成不同段 |
| IEC 61850-7-2/7-3/7-4 数据模型（LNodeType/DOType/DAType/EnumType 引用闭包、fc、ord） | **OpenSCD 的 ValidateTemplates 更贴合**；已移植为本工具 `ValidateTemplates()` |
| IEC 61850-8-1 通信映射（Address/P、GSE/SMV、APPID/MAC 唯一性） | **SclTrim 更严格**：唯一性/缺失/控制块寻址规则 + 自动分配 |
| IEC 61850-6 工程流程（SCT 合并、裁剪、回写、交换） | **SclTrim 更完整**（OpenSCD 仅提供基础导入/合并） |
| 一致性测试（Conformance / RiseClipse） | **SclTrim 独有** |

**最终取舍**：编辑器、向导、模板一致性、界面组织以 OpenSCD 为准；工程流程、官方 XSD/RiseClipse 校验、在线协议、能力位门控以 SclTrim 为准。Protocol104、ABB/SEL 私有描述、Virtual Template IED 等非 61850-6 核心能力不纳入。

---

## 5. 本次补齐清单（文件级）

| 文件 | 作用 |
|------|------|
| `核心/SclTrim.Abstractions/Models/SclEditModels.cs` | 新增 10 个 DTO：元素/属性、新建工程选项、编辑结果、模板校验结果、清理结果、编辑器状态、向导规格 |
| `核心/SclTrim.Abstractions/Services/ISclEditService.cs` | 元素级编辑服务契约 |
| `核心/SclTrim.Core/SclEditService.cs` | 实现：新建工程骨架、路径解析、元素树、属性编辑、按 XSD 顺序插入、75 个向导规格、模板一致性校验、清理、保存/另存为、撤销重做 |
| `核心/SclTrim.Core/…`（既有） | 保留全部原有服务，未改动其行为 |
| `工具/SclTrim.Ui/ViewModels/EditorViewModels.cs` | 编辑器辅助 VM（节点、属性行、向导项/字段、校验行、插件项） |
| `工具/SclTrim.Ui/ViewModels/EditorViewModel.cs` | 编辑器 VM：层级导航、属性编辑、向导新建、模板校验、清理 |
| `工具/SclTrim.Ui/ViewModels/MainViewModel.Editor.cs` | 顶栏命令（新建/保存/撤销/重做/模板校验/清理/帮助）+ 左侧插件导航 |
| `工具/SclTrim.Ui/ViewModels/MainViewModel.cs` | 注入 `ISclEditService`，`LoadPathAsync` 同步编辑服务，保存刷新不重置撤销栈 |
| `工具/SclTrim.Ui/Views/MainView.axaml` | 仿 OpenSCD 重构：顶栏工具栏 + 左侧插件导航 + 中央编辑区 + 底部日志 |
| `工具/SclTrim.Ui/Views/Parts/EditorPane.axaml(.cs)` | 元素层级列表 / 属性面板 / 新建元素向导 / 模板校验与清理 |
| `工具/SclTrim.Ui/Styles/AppTheme.axaml` | 新增 `Button.toolbar` 与列表选中态样式 |
| `工具/SclTrim.Desktop/App.axaml.cs` | 组合根注册 `SclEditService` / `SclSubscriptionService` |
| `测试/SclTrim.Core.Tests/SclEditServiceTests.cs` | 11 个新测试（新建工程、ICD 语义、属性撤销重做保存、XSD 顺序插入、数据模型构建、模板校验、清理、删除、向导目录、文本内容） |
| `核心/SclTrim.Abstractions/Services/ISclSubscriptionService.cs` | GOOSE/SV 控制块/FCDA/ExtRef 清单、绑定/解绑、SubscriberInfo、导出 Communication |
| `核心/SclTrim.Core/SclSubscriptionService.cs` | 订阅矩阵实现（IEC 61850-6 ExtRef 属性 + `GSEControl/IEDName`） |
| `工具/SclTrim.Ui/Views/Parts/BindingMatrixPane.axaml` | OpenSCD 风格双栏订阅矩阵 |
| `测试/SclTrim.Core.Tests/SclSubscriptionServiceTests.cs` | 列控制块、报文/数据绑定、解绑、同步 IEDName、导出 Communication |

---

## 6. 仍存差距与后续建议

1. **NSD 驱动的语义检查**：OpenSCD 附带 7-2/7-3/7-4/7-420/8-1 NSD 文件；本工具模板校验目前只做引用闭包与结构合法性，未校验 `cdc` 与 DA 组合是否符合 CDC 定义。建议后续引入 NSD 解析。
2. **Protocol104 编辑器**：IEC 60870-5-104 映射属扩展需求，非 61850-6 核心，暂不实现。
3. **动态插件装载**：桌面端用静态插件导航 + 统一向导目录替代；如需第三方扩展，可考虑 MEF/反射加载 `ISclEditService` 扩展。
4. **在线 GOOSE/SV 真实报文**：接口与 Stub 就绪，替换为 libiec61850 的 GOOSE/SV 实现即可（MMS 已是真机）。
5. **OpenSCD 自身未完成项**（ROADMAP）：可编辑 SLD、LogControl 操作、Setting Group 操作、Edition 1、通用 diff 图形化网络视图 —— 其中 SLD 拖拽与语义比对本工具已具备，其余两项（LogControl/SettingGroup 的图形化操作）目前仅通过向导创建元素支持。
6. **XSD 版本**：仓库内已附 SCL2003 / SCL2007B / SCL2007B4 三套 XSD（`tools/xsd/extracted/`），当前默认使用 2007B4；如需 Edition 1 需扩展版本选择逻辑。

---

## 7. 验证结果

```
dotnet build SclTrim.sln -c Debug      → 0 警告 / 0 错误
dotnet test 测试/SclTrim.Core.Tests     → 54 通过 / 0 失败 / 0 跳过
dotnet test 测试/Iec61850.Online.Tests  →  7 通过 / 0 失败 / 0 跳过
Debug/SclTrim.Desktop.exe               → 启动 9 秒无异常，界面正常加载
```

新建 SCD 骨架经 `SclValidateService`（深度语义）与 `ValidateTemplates()`（模板一致性）双重校验均为 `IsValid = true`；ICD 骨架按标准不含 Communication 段。
