# HYC Framework 文档

> 对象：`com.hyc.framework/`（UPM 包 **v2.4.0**，Unity 2022.3）
> 本目录位于**仓库根**（包外），仅作文档用途，不会被 Unity 当作资源导入。

> ✅ **状态**：共 51 篇，全部基于仓库源码实测撰写（先读源码再写，不编造）。每篇深度 = 架构 + 关键类 + 用法 + 坑。最后更新：2026-11-22。
>
> 🎯 **要动手做事 → 直接看 [02 操作手册（按任务）](./02-操作手册-按任务.md)**。
> 其余各篇是「机制说明」，02 篇是「照着做的步骤」。

> 📦 **包内示例（Samples~）**：含 **Attr / Config / BT / Loc / Scene / Input / Cinemachine / Talent / Dialogue** 九块接入示例，每块配 `AI-NOTES.md`（心智模型 / 端到端步骤 / 雷区 / 验证清单）。
> 示例自带 9 个菜单（导入后才出现）：`HYC Framework/Samples/` 下的
> `Import HYCSimple` / `创建全部示例资产` / `BT/创建示例树并导出` / `Attr/创建示例属性资产` / `Talent/创建示例天赋面板`。
> 引入二选一：① 官方 Package Manager **Samples → HYCSimple → Import**（落 `Assets/Samples/com.hyc.framework/<版本>/HYCSimple/`，需包已解析）；
> ② 菜单 `HYC Framework/Samples/Import HYCSimple`（全量重拷到 `Assets/HYCSimple/`，不依赖包解析）。
> ⚠️ 别把示例拷进 `Assets/Samples/<包名>/`——那是 PM 保留区，包未解析时 Unity 不导入其内容（展开为空、不报错）。`Samples~` 不被 Unity 编译，故不计入包内 .cs 统计。
>
> 🔒 **示例默认「不自动运行」**（重要）：4 个 `*DemoSystem`（Loc/BT/Config/Attr）全部标了 `[DisableAutoCreation]`，
> 不会自动进宿主 World；要看演示须把 `HYCSimpleSceneBootstrap` 挂到**空场景**的 GameObject 上，由它手动驱动。
> 因为框架 Manager 是**进程级静态单例**、`LocalizationManager.Reload()` 成功读到另一份目录时会**整表替换**，
> 示例若自启会洗掉宿主已加载的本地化表（症状：宿主 UI 全线 `未找到Key : xxx`，且重导无效）。
> 宿主工程什么都不挂 ⇒ 零副作用。详见 `Samples~/HYCSimple/README.md` 与 `Loc/AI-NOTES.md` 雷区 #8。

---

## 🤖 关于这份文档：专门为 AI 而写

本目录文档的目标读者**既包括人，也包括 AI** —— 写作时专门做了「AI 友好」处理：

- **结构固定**：每篇统一为「架构 → 关键类 → 用法 → 坑」四段式，AI 能快速定位所需上下文；
- **基于源码实测**：全部先读源码再落笔，不编造 API，AI 引用时不易产生幻觉；
- **关键信息内联**：类型全名、命名空间、菜单路径、约束条件都写在正文里，
  AI 无需遍历整个仓库即可给出准确答案。

**怎么用**：把本目录（`Documentation~/`）提供给 AI 助手（Copilot / WorkBuddy / Cursor 等），
或让它直接读某个主题的文档，AI 就能在不通读源码的情况下理解并正确修改本框架。

> 💡 这也是本项目开源的一部分：让 AI 能和人类一样低成本地上手这套框架。

---

## 📖 导航

### 入门
| 文档 | 内容 |
| --- | --- |
| [00-架构总览](./00-架构总览.md) | 定位、设计原则、数据流四阶段、ECS 更新阶梯、模块地图 |
| [01-快速上手](./01-快速上手.md) | 安装、引导一个最小工程、跑通一条完整链路 |
| ⭐ [02-操作手册（按任务）](./02-操作手册-按任务.md) | **处方型**：新增配置表 / 选字段类型 / 写枚举 / 跑行为树 / 加窗口的**分步操作**；基类一览、导出模式决策表、菜单速查（已核对源码）。**AI 与新手先读这篇**（含「零·补 · 跨端引导」） |
| [200-游戏接入清单](./200-游戏接入清单.md) | 游戏相关子系统的接入索引：每个子系统的用法文档链接、完成状态与待补项。**接入新项目先看这篇** |

### 配置管线（Config）
| 文档 | 内容 |
| --- | --- |
| [10-配置管线-总览](./10-配置管线-总览.md) | 模板 → 代码生成 → 数据编辑 → 导出 Blob → 运行期查询 |
| [11-字段类型与导出设置](./11-字段类型与导出设置.md) | 字段类型、客户端/服务端分离、导出模式（ToString/BlobString/FixedString/Member/…） |
| [12-数据编辑与校验](./12-数据编辑与校验.md) | Data Editor 用法、检查规则、常见报错 |
| [13-枚举配置](./13-枚举配置.md) | 枚举定义资产 → 生成 C# 枚举类 → 字段引用；**1 基**数值、Blob 里仍是 `int`、迁移要点 |
| [17-常量配置](./17-常量配置.md) | 单配置维护常量类 / 字段 → 生成 C# 静态类；类型下拉与配置模板一致、`const`/`static readonly` 规则、生成物清理 |
| [14-场景内容物-SceneContent](./14-场景内容物-SceneContent.md) | 关卡描述器：实例条目 + 标记组件双来源合并、内省面板、刷新/采集/导出 Blob、`SceneContentLoader` 加载 |
| ⭐ [16-配置工厂API速查](./16-配置工厂API速查.md) | **AI / 脚本专用**：`ConfigAssetFactory` 全部公开方法的签名 / 参数 / 返回 / 异常 / 示例，含批量、幂等、默认值、只读、建模板+生成代码一条龙；末尾附审查记录 |

### 多语言（Loc）
| 文档 | 内容 |
| --- | --- |
| [20-多语言-总览](./20-多语言-总览.md) | Blob 本地化、Key 体系、运行时切语言 |
| [21-本地化数据管线](./21-本地化数据管线.md) | Excel 导入、lang 文件产物、自动刷新 |
| [22-敏感词过滤](./22-敏感词过滤.md) | 敏感词库与过滤时机 |

### ECS UI
| 文档 | 内容 |
| --- | --- |
| [30-ECS-UI-总览](./30-ECS-UI-总览.md) | UI 即 System、分层 Canvas、Addressables 实例化 |
| [31-窗口系统](./31-窗口系统.md) | BaseWindowSystem / Dialog / HUD / Loading |
| [32-组件绑定](./32-组件绑定.md) | ComponentBinderTable、代码生成、跨场景重绑 |

### 其他运行时模块
| 文档 | 内容 |
| --- | --- |
| [40-输入与热键](./40-输入与热键.md) | InputSystem 分发、Press/Hold、设备切换 |
| [41-输入组件化](./41-输入组件化.md) | Input System action map 代码生成 → ECS `IComponentData`；驱动系统每帧写入玩家实体，宿主轮询取按键 / 摇杆状态 |
| [50-过场-Timeline](./50-过场-Timeline.md) | CutsceneDirector、播放队列、接入自己的片段 |
| [51-自定义Timeline编辑器-设计](./51-自定义Timeline编辑器-设计.md) | ⚠️ **规划中，尚未开发**：已锁定的编辑器设计方案与决策记录（类名/方法名均不存在，勿据此写依赖代码） |
| [52-存档存储](./52-存档存储.md) | SaveManager 按类型存取、原子写、坏档备份、序列化器选型 |
| [53-天赋树](./53-天赋树.md) | TalentTreeAsset / TalentTree、可视化编辑器、**属性引用配置表**、打包即用 |
| [54-通用属性配置](./54-通用属性配置.md) | Attr：单一属性清单 / 代码生成 / 预设自动初始化 / 编辑器校验（ECS 版基础属性能力） |
| [55-音频用法](./55-音频用法.md) | 音频子系统用法：`clip:` / `wwise:` 引用格式、AudioEvent 配置字段、音频总览、运行期 API、音量分组、后端切换 |
| [56-红点树](./56-红点树.md) | 红点树用法：注册树 / 打标 / 三层 UI 消费（预制体零代码、动态列表、逃生舱）/ 已读 / 存档 / 调试窗口 |
| [57-Cinemachine相机装配](./57-Cinemachine相机装配.md) | 相机 rig 一键生成（大脑+多机位）、Rig Editor 窗口直改 prefab、运行期 Addressables 实例化 + binder 绑挂点/切机位 + 生成的机位访问器类 + 同屏/分屏一键切换 |
| [58-Cinemachine进阶-接缝合成与双世界-设计](./58-Cinemachine进阶-接缝合成与双世界-设计.md) | **原理与决策**：任意角度/弯曲/羽化接缝（双 RT + 合成 shader）、接缝驱动源、合并为单相机、双世界双表现、跨缝穿越；含《双影奇境》相机做法调研与证据分级。**待 Unity 编译验证** |
| [59-Cinemachine分屏与双世界-使用指南](./59-Cinemachine分屏与双世界-使用指南.md) | **用法**：两条分屏路线怎么选、装配层级、`CinemachineDualView` / `ViewSplitter` / `SeamState` / `DualVariant` / `Tracker` / `Merge` API 速查、常见需求（Boss 分屏染色、压比例、斜切、香蕉变回旋镖）、11 条坑与验收清单 |
| [60-引导与世界-Bootstrap](./60-引导与世界-Bootstrap.md) | Bootstrap、UpdateGroups、Simulation、Settings；**跨端数据加载契约（WebGL/Android 必须用 `InitializeAsync`）** |
| [61-同步-总览](./61-同步-总览.md) | 帧同步（P1）：ITransport/Loopback、LockstepDriver 齐帧推进、`LockstepInputSystem<T>`/`LockstepLogicSystem` 继承接入、SyncRandom 确定性纪律；状态同步 P3 路线 |
| [63-NPC交互系统](./63-NPC交互系统.md) | 对话图资产 / 等待型 Session / 条件效果注册表 / NPC 就近交互 / 场景摆点；含编辑器、示例与实现清单 |
| [64-Dialogue编辑器-视觉对齐清单](./64-Dialogue编辑器-视觉对齐清单.md) | 对照 HTML 原型的画布/节点/连线/工具栏/页签/Inspector/底栏/minimap 差异、P0 已完成项与 P1/P2 TODO |
| [65-Dialogue示例-生产化方案](./65-Dialogue示例-生产化方案.md) | HYC UI 示例现状；Addressables/TMP/语音/场景 GUID/测试进包的分阶段方案 |
| [70-消息与日志](./70-消息与日志.md) | MessageEntity 单帧消息、Log 日志门面 |

### 行为树（BT）
| 文档 | 内容 |
| --- | --- |
| [80-行为树-总览](./80-行为树-总览.md) | 编辑 → Blob → 注册 → Tick 全链路 |
| [81-BT-编辑器画布](./81-BT-编辑器画布.md) | IMGUI 手绘画布操作、资源面板、快捷键 |
| [82-BT-运行时与Blob](./82-BT-运行时与Blob.md) | BTRootBlob、解释器、黑板、运行时状态 |
| [83-BT-自定义节点](./83-BT-自定义节点.md) | BTCustomNode、扫描注册、GameCustom 节点 |
| [84-BT-编辑器视觉重构](./84-BT-编辑器视觉重构.md) | 深色主题调色板、分类色/圆点、抗锯齿(SDF)、端口横向展开、运行态角标/连线染色 |

### 编辑器与数据约定
| 文档 | 内容 |
| --- | --- |
| [90-编辑器工具链](./90-编辑器工具链.md) | 全部菜单入口、各窗口用途、NPOI 依赖 |
| [91-设置窗口-配置式分组](./91-设置窗口-配置式分组.md) | HYC Settings 两栏窗口：`[HYCSettingsGroup("分组/子分组")]` 怎么挂字段与方法、嵌套、持久化与雷区 |
| ⭐ [92-ECS内容导出与AI调用指南](./92-ECS内容导出与AI调用指南.md) | **给 AI / CI 看**：ECS 内容导出的心智模型、`ContentExportCLI` 全部 `-executeMethod` 命令、`cli-request.json` / `last-report.json` 字段、分阶段热更新发布、坑与本版本边界 |
| [95-CI与本地验证](./95-CI与本地验证.md) | 提交前跑什么：`verify-gate.sh` 闸门、EditMode 测试、CI 现状与开启 Unity 层 |
| [97-错误码与诊断](./97-错误码与诊断.md) | 框架统一报错契约（`HycDiag`）：四段格式、首条全量 + 60s 汇总、严格模式、全部 `HYC/<模块>-<序号>` 错误码表与接入进度 |
| [99-Blob-与数据约定](./99-Blob-与数据约定.md) | Blob 构建/读取约定、blittable 约束、常见坑；**「五·补 · 跨端数据加载契约」——PC/iOS/Android/WebGL 一套代码怎么写** |

### 速查索引
| 文档 | 内容 |
| --- | --- |
| [100-文件与类索引](./100-文件与类索引.md) | **404 个 .cs 文件 ↔ 745 个类型**速查表（改脚本后必须更新它，数字由 `FileIndexAudit` 测试守护） |

