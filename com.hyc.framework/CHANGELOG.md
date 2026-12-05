# Changelog

All notable changes to the HYC Framework package are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [2.4.0] - 2026-12-05

### 破坏性变更

- `ConfigBlobTable<TRow>` 内部改为共享引用类型 `Storage` 以修复副本二次释放，
  该 struct 因此**不再是 unmanaged 类型**：不可作为 Job 字段 / NativeContainer 元素 /
  `where T : unmanaged` 泛型实参。主线程查询（门面 `ConfigManager.{Type}.*`）不受影响。
- `SlotState` 四个成员改为显式赋值：`Locked=0 / Available=1 / Unlocked=2 / Upgradable=3`。
  新成员 `Upgradable` 追加在末尾，存量资产 `state=2` 仍读作 `Unlocked`，避免序列化语义偏移。

### 新增：配置模板默认值可引用常量系统（常量默认值）

- `ConfigTemplateField` 新增 `useConstantDefault` + `constantCatalog` / `constantClassName` / `constantFieldName`；
  默认值可以在「字面量」与「常量」之间切换，字面量槽保留、切回不丢。
- 模板编辑器默认值块新增「使用常量」开关 + 常量选择器（按字段类型过滤，跨 catalog 选择；菜单里显示
  `catalog/类/字段 (类型)`）；`OnFieldTypeChanged` 在切到不支持常量的类型时清掉旧选择。
- `ConfigDefaultValue`：常量校验（存在/类型匹配/常量值合法）、`FormatLiteral` 输出全限定表达式、
  `ValidateConstantGenerated` 在生成配置代码前要求常量类已生成 C#；派生模板覆盖同样支持。
- 生成的字段初始化器形如 `public int armor = MyGame.Constants.MonsterArmor.Heavy;`；
  **新建配置资产生效，存量资产不回填**；Blob / JSON 导出链路不变（仍读资产已序列化值）。
- 类型：同类型精确匹配；`LocalizedKey / Addressable / AudioEvent` 按 `string` 兼容；结构体 / `Gradient` /
  `AnimationCurve` / `RectOffset` 也可用常量默认值；`Char / Decimal / 引用 / 枚举 / 资源对象` 暂不支持。
- `TemplateFieldSpec` 新增 `ConstantDefault(catalog, className, fieldName)` 链式入口；
  `BuildField` / `BuildDefaultOverrides` 同步复制常量字段。
- 新增 `Tests/Editor/ConfigConstantDefaultTests.cs`（6 条：整数/结构体/类型不匹配/未选择/列表与Char/覆盖快照）。
- 同步 `Tests/Editor/PublicApiSnapshot.txt`（`ConfigTemplateField` / `TemplateFieldSpec` 新字段、
  `ConfigDefaultValue` / `ConstantCodeGen` 新方法、`ConstantRef`）。
- 同步 `Documentation~/11-字段类型与导出设置.md`、`16-配置工厂API速查.md`、`17-常量配置.md`、
  `100-文件与类索引.md`；Excel 模板导入/导出不携带常量默认值（回导后需重选）。

### 新增：HYCSimple 例子浏览器（Hub）+ 配置表例子

- **HYCSimple/Hub/**：`hy-examples.json` 单一真源（顺序/标题/分类/场景/生成组件/说明/已知限制）+
  `HyExampleCatalog`（JsonUtility 模型）+ `HyExampleRouter`（只按**场景名**加载、前后切换、回总览）+
  `HyExampleNavHost`（常驻 `AbsUISystem`，`DontDestroyOnLoad`）+ `HyHubWindow`（总览：列表/详情/翻页/打开）+
  `HyNavBarWindow`（常驻导航条 `◀ A / D ▶ / Esc`，`Focusable=false`）+ `HyUiKit`（代码搭 UGUI 工具）+
  `HySelfTestRunner`（player 带 `-hycselftest` 跑「总览→例子→回总览」并自退）。
- **HYCSimple/Hub/Editor/**：`HyExampleSceneBuilder`（按 JSON 生成/重建场景 + 写 BuildSettings，Hub 置 index 0），
  菜单 `HYC Framework/Samples/Hub/Rebuild Example Scenes` / `Validate Catalog And Build Settings`。
- **HYCSimple/Examples/Data/**：配置表例子（`HyConfigExample` + `HyConfigWindow`）：CSV → `ConfigBlobTable.Build`
- **HYCSimple/Examples/Input/**：输入组件化例子（`HyInputExample` + `HyInputWindow`）：UI/Sense 两个 map 的
  实时快照（数值 + justPressed/justReleased 边沿），展示 A0 写组件、B9 之后读；找不到玩家实体时自行补建并
  注册独占 `InputActionAsset` 实例。  → `ConfigRegistry.Register` → HYC 窗口分页浏览，并实时显示 `Contains/GetRowCount/GetRowRefAt` 结果。
- **HYCSimple/Hub/Tests/**：PlayMode 冒烟（Hub 场景加载后总览窗口真的打开）。
- **文档**：`Samples~/HYCSimple/Hub/AI-NOTES.md`（加例子 4 步 + 7 条雷区 + 验证清单）、`README.md` 结构/状态更新。

### 修复：`ConfigBlobTable` 副本二次释放（`ConfigRegistry.Clear()` 之后调用方 Dispose 会崩）

- `ConfigBlobTable` 内部改为**共享引用类型 `Storage`**（Blob 引用 + 两个 NativeHashMap + Disposed 标志）：
  所有副本看到同一个释放状态，`Dispose` 幂等，任意副本释放后其余副本 `IsValid == false`、
  查询返回安全默认值、再次 Dispose 是 no-op（不再二次释放 NativeHashMap）。
- **所有权**：`Build` 自建的 Blob 归表（Dispose 会释放）；`FromBlob(blobRef, ...)` 传来的 Blob 归调用方
  （表只释放自己的索引表），因此 `using var blob = ...; FromBlob(blob, ...)` 不会双重释放。
- 文档 `99-Blob-与数据约定.md`（Dispose 责任段）、`10-配置管线-总览.md`（Clear 注释）同步更新。
- 验证：HYC-Test EditMode 从 106/115（`ConfigBlobTableTests` 6 挂）→ **112/115**（仅剩 3 个仓库内专用用例）。

### 新增：HYCSimple 行为树例子（`Examples/BT`，独立 asmdef 允许 unsafe）

- `HyBTExample` + `HyBTWindow`：加载 StreamingAssets/BTBlob → 实体挂 `RunningBT` → 窗口按层级摊开节点
  （类型 + GameCustom subType）并实时显示每节点运行时状态；支持暂停 / 0.5s·0.1s 频率 / 重置实体。
- 树结构必须读 `BTManager.TryGet` 返回的 `BTRootBlob*`（裸指针），故单独一个
  `HYCSimple.Examples.BT` 程序集（`allowUnsafeCode: true`），根样例程序集保持 `false`。

### 新增：HYCSimple 场景/系统线例子（SceneContent / Talent / RedDot / Save）

- **`Examples/SceneContent/`**：`HySceneChestMarker`（手写 `ISceneContentMarker` + `ISceneContentMarkerPayload`，
  绕开「建类型/加字段只有窗口 GUI」的编辑器限制）+ `HySceneContentExample`/`HySceneContentWindow`
  （`SceneContentLoader.LoadByKey("hy/level-demo")` → 三条内容物生成方块）
  + `Editor/HySceneContentPrep`（造关卡 prefab 并 `SceneContentExporter.Export`，由 Hub 的 `prep` 字段自动触发）。
- **`Examples/Talent/`**：内存构造三节点树（火球术 → 灼烧×3 → 点燃）→ `TalentTree.Build`
  → `TalentRuntime.Bind` + 自定义 `ITalentResourceProvider` → 表格展示 `GetSlotState` 四态 / 前置 / 消耗。
  注释里标注了两处源码事实：`TalentRuntime` 是 **sealed**（不能按 53 号文档继承）、视图需逐张建卡片。
- **`Examples/RedDot/`**：注册三层树 → 叶子 `SetCount/Mark` → 父级自动聚合；表格同时显示聚合值与自有值，展示 `OnChanged`。
- **`Examples/Save/`**：`SaveManager.Save<T>/Get<T>/Has<T>/Delete<T>` 全链路 + 落盘路径与 `FormatVersion` 显示；
  注释标注「没有 JSON 载荷入口 / 没有版本迁移接口 / 文件名键是类型全名」。
- **`Examples/Settings/`**：运行时设置例子（`HySettingsExample`/`HySettingsWindow`）：读 `FrameworkSettings.Instance`
  默认值 → 改帧率/垂直同步/静音/语言并立即应用 → 用 `SaveManager` 持久化玩家选择；
  注释里点明「HYC Settings 编辑器窗口在 Editor 程序集、运行时不存在」这容易混的一对概念。- **Hub**：目录新增 `prep` 字段（生成场景时顺带跑一次编辑器预处理），`HyExampleSceneBuilder` 反射调用并容错。

### 修复：Hub 的 `prep` 与 `allowUnsafeCode` 例子接入

- `HYCSimple.Examples.BT` 独立 asmdef 补 `Unity.InputSystem` 引用（读键盘需要）。
- 行为树窗口的节点展开改为**带 visited 的 BFS**：无 visited 时遇共享子节点会死循环（player 里表现为整进程卡死、日志停在树加载后）。
### 修复：`Samples~/HYCSimple` 下 27 个 `.cs` 缺 `.meta`

- 补齐全部 27 个（现在 57 个 `.cs` / 57 个 `.cs.meta` 一一对应），消除「重拷样例后脚本 GUID 漂移」
  的隐患（`verify-gate.sh` 第 4 项检查对象）。
### 修复：内嵌 UI 关闭后组里留死系统（每帧 `system state is not initialized`）

**根因**：`AbsUISystem.Close` 用 `group.RemoveSystemFromUpdateList(child.SystemHandle)` 移除子窗口。
Entities 1.0.16 里这个 **SystemHandle 重载只处理 unmanaged 列表**，对托管系统是**静默 no-op**
（`ComponentSystemGroup.cs:265-273` 只查 `m_UnmanagedSystemsToUpdate`；托管要 `ComponentSystemBase` 重载，见 `:250`）。
于是系统删不掉却被 `DestroySystemManaged` 销毁 ⇒ 组里留下 `m_StatePtr` 已释放的托管系统 ⇒
`ComponentSystemGroup.UpdateAllSystems` 每帧抛 `InvalidOperationException`，栈全在 Entities 内部。

- `AbsUISystem.Close`：改用 `group.RemoveSystemFromUpdateList(child)`（托管重载）。
- `AbsUISystem.Open`：对称改用 `group.AddSystemToUpdateList(child)`。
- `UIManager` 新增 `GetSystemGroup(World world, Type type)` 重载；`Open/Close` 传系统自己的 `World` /
  `child.World`，不再用静态 `World.DefaultGameObjectInjectionWorld`（多 World / 换 Default 时同样会塞错组）。
- `Open` 解析不到组时明确报错（提示先 `GetOrCreateSystemManaged<UIGroup>()`），不再空引用。
- 实测：样例浏览器逐个进入 6 个例子再回总览，player 日志从 **2.3 MB / 7988 条异常**降到 **6.3 KB / 0 条**。

### 新增：NPC 对话/交互系统（Dialogue + NPC）+ 编辑器 + HYCSimple 示例

- **Runtime/Dialogue/**：`DialogueTreeAsset`（Runtime SO，节点/边/选项/条件/效果/入口）、
  `DialogueManager`（`dialogueId` 注册表 + 当前 Session）、`DialogueSession`（等待型状态机：
  Line/Choice 等待，Condition/Action/Jump/Random/End 立即推进，子对话栈、128 步循环保护）、
  `DialogueContext` + `DialogueSaveData`（SaveManager 持久化）、`DialogueCommandRegistry`
  （`flag/seen/attr/item/quest` 条件 + `setFlag/addFlag/giveItem/startQuest/openShop/playSfx` 效果，
  `[DialogueCommand]` 可扩展）、`DialogueText`（locKey 优先 + fallback）。
- **Runtime/NPC/**：`NpcProfileAsset` / `NpcAgent` / `NpcInteractionService`（就近 + 朝向）/
  `NpcProfileRegistry` / `NpcSpawnMarker`（SceneContent 标记，payload `{npcId, interactRadius, facing}`）。
- **Editor/Dialogue/**：`DialogueGraphWindow`（平移/缩放/拖节点/端口连线/右键/Delete/Inspector/试运行）、
  `DialogueValidator`（14 条规则 + 全量校验菜单）、`DialogueAssetFactory`（MAC 派生 `dialogueId` /
  节点 id）、`NpcProfileFactory`。菜单：`HYC Framework/Dialogue/*`（pri 13–17）。
- **HYCSimple/Dialogue/**：示例包内置 `DemoAssets/DialogueDemo.unity` + `DialogueCanvas.prefab` + `Mara.asset` + `MaraDialogue.asset`，导入后打开场景直接 Play；
- **HYCSimple/Dialogue/**：15 节点示例图、HYC `BaseDialogSystem<HYCSimpleDialogueBinder>` + `IComponentBinder` 对话 UI（Embedded Canvas，打字机 + `line.voice` 走 Voice 通道）、真实 Player/Mara 胶囊场景/编辑态场景对象、`Tests` PlayMode 冒烟、SceneContent spawner、`Create Demo Scene` 场景菜单、`Create UI Prefab`（`DialogueCanvas.prefab` + Demo `uiPrefab`，自动登记 Addressables `UI/Dialogue/HYCSimpleDialogue`）、`useUiManager` 走 `UIManager` + Dialog 层、
  资产创建 / 加 Demo 对象菜单；零资产即可跑。
- **测试**：`Tests/Editor/DialogueSystemTests.cs`（Session 推进/条件过滤/效果/存档/校验器）。
- **验证**：Unity 2022.3.35f1c1 batchmode 编译通过；`DialogueSystemTests` 9/9 通过。
- **修复**：`DialogueGraphWindow` 未选中对话资产时工具栏空引用（`_asset.name`）导致的 GUILayout 布局错乱；工具栏按钮无资产时自动禁用。
- **视觉**：对话图改为「先画布、后面板」的分层顺序；越界节点/连线不再盖住工具栏与左右栏；节点宽度/高度、圆角卡、端口、连线曲率与端点按 HTML 原型对齐；FitView 不再把单节点放大到 1.1 倍。
- **编辑器页签/工具栏**：`File/Edit/View/Test` 菜单、Run/Validate/Save/New、面包屑、缩放；新增 `对话图 / 文案表 / NPC 档案` 页签、右下角 minimap、Inspector 分区（节点/台词/选项/条件/效果/连线/统计）与底栏统计。
- **编辑器修正**：minimap 视口框 clamp 在缩略图内（不再出现画布中央蓝框）；连线加深并加阴影；左侧资源列表按用户定义 `DialogueTreeAsset.group` 分组 + displayName + 节点数。
- **编辑器补齐**：文案表 locKey/fallback 可编辑、NPC 档案右侧字段编辑、端口定位/断开/新建、页签搜索、选中节点自动滚动 Inspector。
- **配置字段**：`ConfigFieldType.DialogueTree`（`long` + `[DialogueTreeField]`）接入模板编辑器 / 代码生成 / 数据面板下拉 / Excel 导入导出 / 常量与 SceneContent 的类型判定；`ConfigAssetFactory.DialogueTree` 快捷入口。
- **文档**：新增 `Documentation~/63-NPC交互系统.md`、`Documentation~/64-Dialogue编辑器-视觉对齐清单.md`、`Documentation~/65-Dialogue示例-生产化方案.md`；同步 `100-文件与类索引.md`（403 文件 / 742 类型）、
  `README.md`、`90-编辑器工具链.md`、`Editor/MenuLayout.md`、站点 `docs/docs/npc.html` 与 NAV。

### 新增：常量系统（Constants）——配置里维护常量，一键生成 C# 静态类

- 新增 `Runtime/Constants/ConstantCatalog.cs`：单 `ConstantCatalog` 资产 + `ConstantClass` / `ConstantField`
  数据模型；`ConstantFieldTypes` 是类型白名单与菜单置灰原因的**唯一真源**。
- 新增 `Editor/Constants/ConstantCatalogWindow.cs`：左列表（常量类名）+ 右字段表（名称 / 类型 / 值 / 说明）
  + 类型下拉（复用 `ConfigFieldTypeMenu`，分类路径与配置模板编辑器一致，不支持的项置灰）
  + 生成 / 预览 / 定位输出。入口 `HYC Framework/Config/Constants Editor`（priority 9）。
- 新增 `Editor/Constants/ConstantCodeGen.cs`：校验（标识符 / 重名 / 类型 / 数值范围 / Decimal 可解析）→
  生成基础类型 `public const`、Unity 结构 / 曲线 / `RectOffset` `public static readonly`；
  输出 `Assets/HYC/Generated/Constants/{类名}.cs`，命名空间 `{root}.Constants`；
  `生成全部` 只清理输出目录里带 `<auto-generated>` 头且不再属于当前配置的 `.cs`。
- 类型范围：基础值（String / 数值 / Bool / Char / Decimal）+ Unity 结构（Vector / Quaternion /
  Color / Rect / Bounds / LayerMask）+ Gradient / AnimationCurve / RectOffset；引用 / 枚举 / 资源对象 /
  框架能力 / 多语言 Key 在菜单里置灰。
- 新增 `Tests/Editor/ConstantCodeGenTests.cs`（14 条 EditMode 用例：字面量 / 转义 / 特殊值 /
  结构体 / 曲线 / 类型白名单 / 校验失败路径）。
- 同步 `Documentation~/17-常量配置.md`、`100-文件与类索引.md`、
  `Documentation~/README.md`（49 篇）、`Editor/MenuLayout.md`、`docs/docs/constants.html` + NAV。
- 说明：`const` 是编译期内联，改值后引用方需重编译；`AnimationCurve` 生成会丢加权（weighted）模式；
  生成物禁止手改，统一回窗口重新生成。

### 修复：天赋树连线「对象正常但看不见」—— UiGraphic 改为分段 Image 实现

- 症状：`TalentLinkLayer` 诊断显示 `views=5 / enabled=True / color.a=1 / from→to 正常`，
  但 Scene 与 Game 视图里一条线都没有，且 Console 无异常。
- 原因：`UiGraphic` 模式原先用单对象自绘顶点的 `TalentLinkGraphic`（`MaskableGraphic`），
  在本工程的 Canvas 环境下不产出可见几何；而同画布上卡片的 `Image` 渲染正常。
- 修复：新增 `Runtime/Talent/TalentLinkSegmentView.cs`——曲线按 `TalentLinkGeometry` 采样后，
  **每段一个普通 `Image`**（矩形 + 旋转 + 颜色），与卡片底图/按钮走完全相同的渲染路径；
  `TalentLinkRenderMode.UiGraphic` 改由它实现，`TalentLinkLayer.CreateView` 与遗留对象清理同步。
  **删除**已不再被引用的 `TalentLinkGraphic`（自绘顶点实现，在本工程 Canvas 下不可见），不留死代码。
- 同步 `Documentation~/53-天赋树.md`（两种连线实现表）与 `100-文件与类索引.md`（380 文件 / 679 类型）。
- 分段实现保留**按弧长近似虚线**（锁定态仍表现为虚线，视觉与自绘实现接近）；**没有箭头**——
  需要箭头/圆头请用默认的 `LineRenderer` 模式。

### 修复：天赋树「看不到连线」可诊断 + 运行期自愈

- `TalentLinkLayer` 新增 `[ContextMenu("诊断连线")] Diagnose()`：打印 `mode / bindings / views / children / rect / activeSelf`，
  以及每个子物体的组件类型、`enabled`、`color.a`、`rect`、`from→to`；空层 / 空绑定报 `HYC/TALENT-003`，
  绑定指向已销毁卡片报 `HYC/TALENT-004`。
- `TalentTreeView` 新增运行期自愈 `EnsureLinks()`：树里有前置关系、但连线层绑定为空时，按节点视图重建绑定并重画
  （`HYC/TALENT-002` Warning，仅本次运行有效）；`linkLayer` 为空报 `HYC/TALENT-001` 并指向「重新生成 UI」。
- 同步 `Documentation~/53-天赋树.md`（坑 #19「看不到连线」排查步骤）与 `97-错误码与诊断.md`（TALENT 码段）。
- `TalentLinkLayer.ClearViews()` 顺带清理**遗留线条子物体**：域重载后 `m_Views` 为空但子物体还在场景里，
  以前每进一次 Play 会多叠 5 个永不销毁的线对象（诊断里 `children` 远大于 `views`）。

### 新增：统一诊断（HycDiag）—— 报错可读化 + 高频聚合

- 新增 `Runtime/Diagnostics/HycDiag.cs`（`HYC.Framework.Diagnostics`）：`Error` / `Warn` 接收
  `code, 现象, 原因, 修法, key, context, original`，输出固定四段（现象 / 定位 / 原因 / 修法）+ 原始异常；
  同一 `(code + key)` 首次打全量、之后每 60 秒打一行「仍在重复（累计 N 次）」，`Flush` 打会话总表
  （`Application.quitting` 自动触发）；宏 `HYC_STRICT_DIAGNOSTICS` 或 `HycDiag.StrictMode = true` 时
  Error 打印后抛 `HycDiagnosticException`（CI / 真机自测用）。不静默、不吞异常。
- **输入**：`InputRead` 首次读取失败不再每帧抛 `InvalidOperationException`——转成 `HYC/INPUT-001|002`
  诊断（含动作名、`expectedControlType`、绑定路径、解析到的控制值类型、修法），该字段按默认值继续、
  其他字段/玩家不受影响；`InputComponentDriverSystem` 再按写入器隔离异常（`HYC/INPUT-003`），
  一个坏写入器不再把整帧输入停掉。
- **Runtime 关键边界接入**（码表见新增的 `Documentation~/97-错误码与诊断.md`）：引导（`BOOT-001..003`）、
  StreamingAssets（`IO-001..004`）、热键（`HOTKEY-001`）、本地化（`LOC-001..003`）、行为树注册
  （`BT-001..003`）、SceneContent（`SCENE-001..005`）、UI（`UI-001..005`）、音频（`AUDIO-001..003`）、
  Cinemachine（`CINEMA-001..004`）、Sync（`SYNC-001..003`）、Tip / 命令行（`TIP-001/002`、`ARGS-001`）。
- 新增 `Documentation~/97-错误码与诊断.md`（契约 + 错误码表 + 接入进度 + 未接入清单）；
  `Documentation~/100-文件与类索引.md` 计数更新为 380 文件 / 679 类型并新增 `Runtime/Diagnostics/` 分组；
  `Documentation~/README.md` 记 47 篇。

### 修复：输入组件样例把滚轮绑成二维控制，每帧抛类型不匹配

- `Samples~/HYCSimple/Input/SampleInputAssetBuilder.cs` 的 `Scroll`（`expectedControlType = Axis` → 生成
  `InputAxis`，读 `float`）原来绑的是整根 `<Mouse>/scroll`（`DeltaControl`，值类型 `Vector2`）。`InputRead.ReadAxis`
  每次读都抛 `InvalidOperationException: Cannot read value of type 'float' ...`，且异常发生在
  `InputComponentDriverSystem.OnUpdate` 里 ⇒ **该帧所有玩家的输入组件都不写**（UI/Sense 同时失效），Console 每帧刷。
- 改为显式 `expectedControlType: "Axis"` + 绑 `<Mouse>/scroll/y`（一维滚轮），生成出的 `InputAxis Scroll` 不变，
  无需重新生成代码。要二维滚动的话把 action 设成 `Vector2` 并重新生成即可（字段变 `InputVector2`）。
- 同步 `Documentation~/41-输入组件化.md`（轴/向量绑定必须与 `expectedControlType` 一致）。

### 修复：新输入工程里 EventSystem 挂旧输入模块导致每帧异常（UI 点击全失效）

- `Runtime/FrameworkBootstrapBase.EnsureEventSystem()` 原来无条件挂 `StandaloneInputModule`。在
  Active Input Handling = Input System Package（或 Both）的工程里，该模块每帧读旧的 `UnityEngine.Input`
  （`UpdateModule` → `BaseInput.mousePosition`、`ShouldActivateModule` → `GetButtonDown`），直接抛
  `InvalidOperationException`，`EventSystem.TickModules` 中断 ⇒ **指针点击 / 悬停全部失效**（键盘导航仍走
  框架自己的 `AbsUISystem` + `HotkeyManager`，看起来"只有鼠标坏了"）。
- 现在按工程输入设置分派：`ENABLE_INPUT_SYSTEM` 下挂 `InputSystemUIInputModule`（`OnEnable` 自动
  `AssignDefaultActions`）并**只保留指针动作**——`move` / `submit` / `cancel` 置 null，导航继续归
  `AbsUISystem.UpdateByFocusManager` + `HotkeyManager`，避免一次按键被模块与框架各处理一次；
  仅旧输入工程（`ENABLE_LEGACY_INPUT_MANAGER` 且未定义 `ENABLE_INPUT_SYSTEM`）才仍用 `StandaloneInputModule`。
- `Samples~/HYCSimple/Talent/Editor/HYCSimpleTalentSampleBuilder.cs` 的 `EnsureEventSystem()` 同步改法
  （样例生成的临时场景同样会带旧模块，Play 时每帧刷红）；样例面板不是 HYC 窗口、没有框架焦点管理器接管键盘
  导航，故保留模块默认动作；`HYCSimple.Talent.Editor.asmdef` 增加 `Unity.InputSystem` 引用。
- 同步 `Documentation~/30-ECS-UI-总览.md`（焦点与导航）、`Documentation~/60-引导与世界-Bootstrap.md`
  （新增「UI 前置：EventSystem 与输入模块」小节）。

### 已知限制（本版未修）

- 对话树下拉的 `AssetDatabase.FindAssets("t:...")` 存在全限定名 / 短名两种写法，部分编辑器入口可能列不出资产；需在 Unity 内实测。
- `DialogueSession` 的 128 步循环保护是 `Run()` 局部变量，`Complete()` 回退子栈时递归调用会另起计数；自跳 Jump 图仍可画出死循环。
- 对话样例的 `ClosePanel()` 未退订旧 Session；`DialogueSaveData` 只持久化旗标 / 已读，不支持恢复选项等待态。
- 示例包仍有绕过工厂手填 `dialogueId` / `npcId`、改写宿主 `World.DefaultGameObjectInjectionWorld` 的路径，缺 `CanTakeOver()` 守卫。
- `ConstantCatalogWindow` 仍为 IMGUI；删光常量类后「生成全部」不清理旧生成文件；Excel 往返不携带常量默认值。
- `DialogueGraphWindow` 校验失败不阻断保存；`NpcInteractionService.facingAngle` 暂未参与朝向计算。
- `HycDiag` 聚合以 `Time.realtimeSinceStartup` 为时基，严格模式下 60 秒内的重复 Error 不抛异常。
- `EnsureEventSystem` 只保留指针动作，非 HYC 窗口的普通 UGUI 键盘 / 手柄导航不可用。

## [2.3.0] - 2026-11-18

### 修复：服务端产物不进客户端包体（SceneContent）

- **规则**：服务端不产 Blob、服务导出目录不进客户端。`Editor/SceneContent/SceneContentExporter.cs`
  不再写 `Assets/StreamingAssets/SceneContent/server/<guid>.blob`；改为把服务端 payload 写成
  `{ServerExportDir}/SceneContent/<guid>.json`（默认 `Exports/Server/`，纯 JSON，扁平 float + payloadJson，
  另带 key / guid / assetPath / version）。客户端仍只写 `<guid>.blob` + `index.json`；
  `SceneContentBlob.BlobVersion = 3` / `LevelGuid` / 往返自校验 /
  `SceneContentManifest.ManifestVersion = 1` 全不动，存量客户端 blob 零重导。
- `Editor/DataEditor/ConfigDataSettings.cs` 新增 `IsServerExportDirInsideAssets(dir)`，导出器与
  `ConfigDataSettingsWindow` 共用：目录落在 Assets 内时导出器报 Error 拒绝、设置窗口保存时拦截并常驻提示
  （IMGUI 提示块始终绘制，只换文案 / 级别，控件集合逐帧一致）。
- `Runtime/SceneContent/SceneContentLoader.cs` 保留 `Load` / `LoadByKey` 的 `side` 参数（宿主兼容），
  传 `SceneContentSide.Server` 明确报 Error 并返回 false，不再从包体读服务端数据；
  导出器检测旧 `SceneContent/server/` 残留目录并报 Error 提示删除。
- `SceneContentSide.Server` 语义改为「payload 字段裁剪」，枚举值不变。
- 同步 `Documentation~/14-场景内容物-SceneContent.md`、包内 `AGENTS.md`；`scripts/verify-gate.sh`
  新增第 10 项静态断言服务端产物边界，头部注释编号与实际检查项对齐。

### 修复：存档崩溃不丢档（SaveManager）

- 主档缺失 / 损坏时 `Get<T>` 回退读 `.bak` 并写回主档；不支持 `File.Replace` 的平台改为
  「先备份再覆盖写」，删掉 `File.Delete(path)` 与写入之间「两份都不在」的崩溃窗口。
- 空 payload 按合法空档处理，不再被误判成坏档而从旧备份回滚数据。
- `Delete<T>` / `DeleteAll` 连 `.tmp` / `.bak` / `.corrupt_*` 一起清，避免删除后被 `.bak` 复活；
  `Has<T>` 把 `.bak` 计入。类注释里的绝对化保证改成实际语义。

### 修复：批量 ID 重派发不再卡死编辑器（ConfigIdService）

- `Reissue` 批量前先做一次网络可用性预检，断线整体放弃，不再让 N 个资产各自重连超时（N×5s）。
- 网络构造器请求失败不再静默 `ConfigId.Generate()` 本地兜底（会破坏多机唯一性且无人察觉），
  只有本地构造器才就地兜底；`EnsureUniqueBeforeExport` 在派发数不足时直接拦下导出。

### 变更：新增 `ConfigAssetIndex` —— 全包唯一配置资产索引（统一数据源 + 增量更新）

- 新增 `Editor/DataEditor/ConfigAssetIndex.cs`：以规范化资产路径为主键的「配置数据库」，
  `Entry` 存 `Path` / `Guid` / `AssetType`（精确类型）/ `Folder` / `FolderGuid` / `TypeFolder` /
  `Asset`（**懒加载**，首次访问才反序列化）。派生视图 `All()`、`ByType(Type)`、`CountByType(Type)`、
  `ByFolder(folder)`（含任意深度子目录）按 `Revision` 缓存，结构不变时 O(1)。
  索引只登记事实、不做业务过滤，各调用方沿用原有过滤条件 ⇒ 接入前后行为一致。
- **增量更新、避免重建**：`OnPostprocessAllAssets` → `Upsert` / `Remove` / `Move` 只动受影响的桶；
  域重载后静态字典清空且 Unity 不重导入未变动资产 ⇒ `[InitializeOnLoad]` + `delayCall` 补一次
  `Rebuild()`（整个会话唯一一次全量扫描）；`projectChanged` 防抖 150ms 仅在导入钩子未处理过本次变更时
  才 `Reconcile()` 做 GUID 差集对齐（外部 VCS 拉取兜底），日常 Ctrl+S 零额外扫描；菜单「刷新」显式
  `Reconcile()` 不重建结构。每次结构变更 `Revision++` 供调用方判断派生缓存是否过期。
- **回调安全**：`TryPeek(path)` 是唯一纯内存查询，可在禁止调用 AssetDatabase 的
  `AssetModificationProcessor.OnWillMoveAsset` 里使用；其余查询会 `EnsureReady()`。
- **接入方（全部改为读索引）**：`ConfigAssetLayout` 的类型文件夹缓存并入索引（`Register` /
  `Unregister` / `WarmupTypeFolderCache` 保留公开签名转调）；`ConfigDataTree` 的 `InstallFiles` /
  `LoadAssetsUnder<T>` / `HasAnyAssetOfType` / `GetFolderStats` 与 `ConfigDataWindow` 的模板枚举保存；
  `ConfigEnumCodeGen.LoadAllEnums`、`ConfigIconApplier` 的 `SyncAll` / `FindTemplateForType` / 菜单兜底
  （走 `ByTypeAssignable`，含派生类型以对齐 `FindAssets("t:Type")` 语义）；
  导出的 `CollectConfigAssets` / `CollectConfigTypes` / `ExportFolder` / `CollectAssets`。
  旧的 `mFolderStatsCache`、`ComputeFolderStats`、`CountByType` 全部删除。
- **刻意不接**（语义不同，硬套会改变行为）：数文件夹全部资产的 `FindAssets("", folder).Length`、
  框架级模板目录 `FrameworkTemplatesFolder`（包内资产）、`ConfigExcelImporter` 的按名搜索与
  `ConfigExcelPendingImport` 中间态、`DuplicateIdGuard` 的 `TalentTreeAsset`、`GUIDrawer` 的 `BTTreeAsset`。
- **导出注入**：`ConfigExportRunner.GroupByExactType` 一次遍历按 `GetType()==键` 精确分组，
  窗口计数与实际导出资产同源（修掉旧 `IsAssignableFrom` 口径导致的派生类计数虚高）；
  经 `ConfigExportService.ExportAll(..., suppliedAssets)` → `ConfigBaseExport.ExportAllCore(..., suppliedAssets)`
  注入，**均为新增可选参数**，既有调用与生成的 `XxxExport` 代码零改动。
  千余作业不再各自跑一次全工程 `FindAssets`。
- 索引计数同步 367/657 → 368/660；`Documentation~/90-编辑器工具链.md` 新增「配置资产索引」章节。

### 修复：数据编辑器左树右键菜单卡顿（统计缓存 + 单次扫描）

> 本条目的 `mFolderStatsCache` / `ComputeFolderStats` 已被上面的统一索引取代，保留作为演进记录。

- 根因：文件夹 / 根目录右键在 `menu.ShowAsContext()` **之前**同步跑三次全量 `AssetDatabase.FindAssets`
  （`CountExportableAssetsByType` 一次 + `CountAssetsUnder` 两次），且前者对每个 GUID 做
  `LoadAssetAtPath<ScriptableObject>` 触发 N 次资产反序列化。上一轮左树优化（懒加载 / 标签缓存）
  只覆盖**行绘制路径**，右键菜单是独立路径、从未受益，所以菜单弹出前会出现 Unity 的 "Hold on" 等待框。
- **单次扫描**：新增 `ComputeFolderStats`，一次 `FindAssets("t:ScriptableObject", folder)` 同时数出
  可导出配置类型 / 枚举定义 / 配置模板；用 `AssetDatabase.GetMainAssetTypeAtPath` 取类型替代
  `LoadAssetAtPath`，`ConfigDataSettings.Namespace` 提到循环外。过滤规则与
  `ConfigExportService.ExportFolder` 一致，菜单里的计数不变；两个旧的统计方法删除。
- **按路径缓存**：`mFolderStatsCache` 缓存统计结果，`GetFolderStats` 命中即 O(1)。失效挂在
  `BuildRoot`（每次 `Reload` 必经），因此增删改、外部导入（`projectChanged` 防抖后 Reload）自动失效，
  不需要在每个写操作里逐点清理。缓存值是 ValueTuple，未新增类型。
- **菜单「刷新」= 显式重建缓存**：`RefreshFromMenu` 清缓存 + `Reload`；文件夹右键额外传入路径，
  立即重算该目录，使刷新后的第一次右键直接命中缓存且计数为刷新时刻的最新值。
  文件 / 虚拟文件夹 / 外部节点的「刷新」只清缓存 + Reload，下次右键懒算。
- `EnableBuildProfiling = true` 时多打一行 `FolderStats` 耗时（仅缓存未命中时），可据此核对缓存是否生效。
- 未新增文件与公开类型，`Documentation~/100-文件与类索引.md` 计数不变。

## [2.2.0] - 2026-11-14

### 变更：导出通用化 —— `Editor/Export/` 通用导出层（所有导出共用模态清单窗）

> 本条目最初只服务配置导出（`ConfigExportWindow`）。同批已把它抽象成通用层并**删除旧窗**
> ——两层都还没发版，不构成破坏性变更。现在任何导出只需提供「作业行 + 可选准备/收尾回调」。

- 新增 `Editor/Export/`（命名空间 `HYC.Framework.Editor.Export`）三层：
  - `HyExportTypes.cs`：`HyExportRequest`（标题 / 说明 / `destructive` / 作业表 / `prepare` / `finalize` / `onFinished`）、`HyExportJob`（行名 / 计数 / 单位 / `Func<bool> run`）、`HyExportSummary`、`HyExportError`、`HyExportPhase`、`HyExportRowState`、`HyExportRow`、`HyExportLevel`。
  - `HyExportEngine.cs`：静态状态机。`Run(request)` 绑定请求 →（`AssetDatabase.StartAssetEditing` 批模式走同步路径，否则弹模态窗）→ 汇总 → 回调；`Step()` 由窗口每帧调用，`Preparing` / `Working` / `Finalizing` 三段各自「先画一帧文案、下一拍才干活」；`Working` 又分两拍（先标行 `Active`，下一拍执行），所以每行都看得到「进行中 → 打勾」。`Report(level, context, message)` 供作业体收集检查错误。
  - `HyExportWindow.cs`：模态清单窗（**导出中无关闭按钮**），三态 **预览 → 执行 → 完成**：预览态只画列表 + `取消` / `执行`，零副作用；`destructive` 的请求需连点两次「执行」（按钮文案变「确认执行?」）替代原来的 `EditorUtility.DisplayDialog` 确认框；完成后给结果条与「关闭」。
- **点击导出菜单不再弹确认框**：危险操作的说明文字直接进列表顶部（`HyExportRequest.description`），确认动作就是窗内的执行按钮。`ConfigDataTree.CleanAndExportAll` 里的 `EditorUtility.DisplayDialog("全量清理后全量导出", …)` 已删除。
- `ConfigExportRunner` 重写为**薄适配器**（不再自带窗口与状态机）：四个入口 → `Precheck`（ID/GUID 预检，必须在弹模态窗前，模态循环里不能弹框）→ 拆成作业行 → `Launch`。`ConfigExportWindow.cs` 与其 `ConfigExportPhase` / `ConfigExportRowState` / `ConfigExportRow` / `ConfigExportProgress` 全部删除。
- `ConfigExportRunner` 的 `prepare` 承担落盘与清理（`SaveFolder` + `ClearBlobDir`，仅全量导出），`finalize` 承担整个操作的**唯一一次** `AssetDatabase.Refresh()`；中止 / 取消时 `finalize` 不跑，由收尾补一次（已完成类型的产物还是要落盘）。
- `ConfigEnumCodeGen` 的 `WriteFile` / `Export` 新增 `refresh` 开关（默认 `true`，存量调用零改动）：批量导出枚举时逐枚举各自的 `Refresh` 会变成 N 次全量刷新，统一交给 `finalize` 刷一次。
- 窗口 `SafeClose()` 与项目「关闭窗口一律 `EditorApplication.delayCall`」约定的**刻意偏离**已写在 XML 注释里：`delayCall` 走 `EditorApplication.update`，而模态循环不泵 update，照约定写会把窗口永久留住（用户无法关闭）。改为同步 `Close()` + `mClosing` 幂等 + 关完 `GUIUtility.ExitGUI()` 中止本帧剩余布局，并在 `OnGUI` 里对 `ExitGUIException` 重新抛出（那是正常退出信号，不是绘制异常）。
- 尚未迁移：BT / SceneContent / Map / Audio 的导出仍走各自老路径，后续按同一模式接入本层。

### 变更：配置导出改为模态列表进度窗（分帧推进 + 末尾单次 Refresh）

- 新增 `ConfigExportRunner` 统一驱动「全量 / 文件夹 / 单类型 / 单实例」四种导出入口：先做 ID/GUID 预检（可能弹重新派发对话框，必须在模态前），再开模态窗，由窗口 `OnGUI` 每帧调 `HyExportEngine.Step()` 推进一步——每帧只走**一个**配置类型，且分两拍（先标「进行中」让窗口画一帧，下一拍才执行），所以每行都看得到「进行中 → 打勾」，编辑器全程不出现 Unity 的 "Hold on (busy for …)" 等待框。
  - 为什么推进在 `OnGUI` 而不在 `EditorApplication.update`：`ShowModalUtility()` 走原生 `MakeModal` 模态消息循环，**阻塞调用方且不跑 `EditorApplication.update`**，只泵 GUI 事件。
  - 状态推进与行移除只在 `EventType.Layout` 阶段做一次，保证同一帧 Layout / Repaint 看到完全相同的可见行集合（否则 IMGUI 报 Layout / Repaint 不匹配）。
  - 落盘 / 清理 / 末尾 `Refresh` 三段原子重活各用两拍执行：第一拍只更新阶段文案，第二拍才干活，避免那段时间界面还停在上一阶段文案、看起来像卡死。
- `ConfigBaseExport` 新增 `CheckErrorSink` 可插拔错误接收器 + `ExportCore`/`ExportAllCore` 增加 `refresh` 开关；循环内 `AssetDatabase.Refresh()` 改为由调用方在**末尾统一 Refresh 一次**（N 类型 = N 次全量刷新是卡死主因，原 `ConfigExportService.CleanAndExportAll` 循环每类型刷一次 + 末尾再刷一次）。
- `ConfigExportService` 透传 `refresh` 开关，并在 `CleanAndExportAll` / `ExportFolder` 循环末尾各刷新一次；`CollectConfigTypes` / `ClearBlobDir` 提升为 public 供 Runner 复用。
  `ExportSingle` 不再自己做 `BeginExportOperation`/`EndExportOperation`——检查结果汇报归顶层驱动方（模态窗内 `DisplayDialog` 会变成嵌套模态）。
- `BuildErrorWindow` 新增 `MarkReported()`：模态导出窗结束后统一开错误窗，据此避免再弹一次「未发现问题」。
- 行数统计复用预检那次 `CollectConfigAssets` 的结果，不再为每个类型各跑一次全工程 `FindAssets`（窗口弹出前的隐藏卡顿源）。
- `ConfigDataTree` 四个导出入口（全量 / 文件夹 / 单类型 / 单实例）改为接入 Runner，移除同步完成弹窗；结束后只刷新**已打开**的数据配置窗口左树，不主动创建窗口。
- 批模式（CI）不走模态，仍走同步路径（同样末尾单次 Refresh）。

### 修复：「取成员」对生成类引用走反射导致侧类型静默缺失（CS0246 根因）

- `ConfigTemplateCodeGen` 新增 `ResolveMember`（+嵌套类 `ResolvedMemberInfo`）作为「取成员」成员类型解析的**唯一入口**：
  引用目标是**本工程生成类**时改从模板定义解析（含继承链 `FindFieldByName`，按字段 `type` 映射 C# 类型），**零反射、不依赖编译态**；
  只有手写 `[CfgAsset]` 类仍走反射（预编译安全）。
  根因：原实现一律 `Type.GetType` 反射，而 codegen 阶段生成类尚未编译（甚至因缺基类侧类型处于坏装配态）→ 拿不到成员 →
  `GenerateSideType` / Blob 元素类型静默返回 null → 基类侧类型不落盘 → 派生侧类型 **CS0246**。
  侧类型 / 服务端类型 / Blob 三条导出路径已统一改用该入口。
- `WriteSideFiles` 改为返回 `bool`：侧类型生成失败时 `Debug.LogError` 打出模板名 + 具体字段原因，不再静默吞掉。
- doc11 补「`Member` 的成员类型从哪来（零反射优先）」；doc100 索引同步（646 类型，新增 `ResolvedMemberInfo`）。

### 修复：音频总览资产创建后无脚本（`AudioCatalogAsset` 缺 MonoScript）

- `AudioCatalogAsset`（`[CfgAsset]` 的 `ScriptableObject`）原与 `AudioCatalog` 静态类等 7 个类型共处
  `Runtime/Audio/AudioCatalog.cs`。Unity 只为「类名 == 文件名」的类型生成 MonoScript，而该文件的同名主类是
  静态类 `AudioCatalog`，因此 `ScriptableObject.CreateInstance<AudioCatalogAsset>()` + `AssetDatabase.CreateAsset`
  产出的资产 `m_Script` 为 `0`，`entries` / `folders` 无法序列化，配置表所有 `AudioEvent` 下拉为空。
- 修复：把 `AudioCatalogAsset` 原样拆到独立文件 `Runtime/Audio/AudioCatalogAsset.cs`（类名 / 字段 / 方法 /
  命名空间零变更），其余类型（`AudioEntry` / `AudioFolderNode` / Blob 行 / `AudioCatalog` 静态查询 /
  `AudioCatalogBlobSystem`）保留在 `AudioCatalog.cs`；后者顺带移除随类失效的 `using System.IO` /
  `using HYC.Framework.Config`，并更新文件头注释指向新文件。
- 创建入口仍是 `AudioCatalogAssetLocator.LoadOrCreate()`：该类型非 `ConfigBase`、且不含 `ID` / `GUID` 字段，
  **不能**走 `ConfigAssetFactory`（`Create` 内无条件 `AssignNewId` → `ConfigIdService.TryWriteId` 反射找不到
  `ID`/`GUID` 会返 false，工厂随即删除资产并抛「缺少 ID/GUID 字段」）。它是手写 `[CfgAsset]` 单例，由专属
  Locator 创建属预期设计。
- doc100 索引同步（363 文件 / 645 类型，`Runtime/Audio` 组 8）；README 计数同步为 363 / 645
  （原 360 / 640 为历史遗留漂移）。

### 修复：`BuildDefaultOverrides` 继承链构建断言分支错误

- `ConfigAssetFactory.BuildDefaultOverrides` 原把「无基类模板」与「继承链构建失败」用 `||` 短路 + `out var` 合并判断，
  在 `baseTemplate == null` 短路时 `chainError` 未由方法赋值，不同 C# 实现下存在未赋值 / 误报风险；
  现拆为两步：先判 `baseTemplate == null` 再调 `TryBuildInheritanceChain`，错误信息更准确。

### 新增：模板字段默认值 + 配置工厂 API 大扩充（`CreateOrGet` / `CreateWith` / 流式规格）

- **模板字段默认值**：`ConfigTemplateField` 新增 `useDefault` + 五个按值槽（`defaultNumber` / `defaultEnumValue` /
  `defaultReal` / `defaultFlag` / `defaultText`）；支持范围由 `ConfigFieldTypes.DefaultSlotOf`（新增 `ConfigDefaultSlot`
  枚举）唯一判定，v1 只收标量值类型与字符串族 + 枚举（按数值存、生成期反查成员名）。
  唯一真源 `ConfigDefaultValue`（Editor）：读取 → `TryValidate`（范围 / NaN / 枚举成员存在性）→ `FormatLiteral`
  生成字段初始化器；只落主类字段声明（侧类型 / Blob 是 struct 不允许初始化器），导出链路无感。
  模板编辑器新增默认值折叠区（`DrawDefaultValueBlock`），生成期双重校验。
- **`ConfigAssetFactory` API 扩充**：幂等 `CreateOrGet<T>` / 创建即填值 `CreateWith<T>` / 自定义名单批量
  `CreateMany(Type, IEnumerable<string>)` / 泛型批量 `CreateMany<T>` / 可变参数 `CreateTemplates(params)` /
  建模板 + 生成代码一条龙 `CreateTemplatesAndGenerate` / 追加删字段 `AddFields` / `RemoveFields`（幂等）/
  查模板 `FindTemplate`；`TemplateSpec` / `TemplateFieldSpec` 流式构建器（`Unique` / `Base` / `InFolder` /
  `Fields` / `Desc` / `ReadOnly` / `AsList`）与类型化字段助手（`Int` / `Long` / `Float` / `Bool` / `String`…，
  直传默认值）。
- **新文档 `Documentation~/16-配置工厂API速查.md`**：AI / 脚本专用速查表，覆盖工厂全部公开方法签名、
  参数、异常与示例（README 篇数 45→46）。
- doc11 补「四·D 默认值」说明；doc100 索引同步（362 文件 / 645 类型，DataEditor 组 62）。

### 新增：派生默认值覆盖 + 自引用字段（`self` 关键字）

- **派生默认值覆盖**：`ConfigTemplate` 新增 `baseDefaultOverrides`（按字段名对齐的影子条目，编辑器自动同步、用户不可见）。
  派生模板可在基类字段的只读定义上「就地改默认值」，生成形态为派生主类构造函数逐字段赋值（非初始化器），
  只对新建资产生效、不回填存量；基类字段 `readOnly` 时禁止覆盖（生成期硬报错）。
  新增 `ConfigDefaultValue.MakeOverrideSnapshot` / `TryValidateOverride`（基类删/改名/改只读/类型不支持均不静默丢弃）；
  工厂 `TemplateSpec.OverrideDefaults(...)`、批量窗口与 Excel 导入同步支持。doc11 新增「四·E」。
- **自引用字段**：`Reference(name)` 单参 / `SelfReference(name)` / `Reference(name, "self")` 三种等价写法，
  输入口 `self` 经 `ConfigTemplateCodeGen.ResolveRefArgument` 解析为「当前命名空间 + 本模板 className」。
  `ConfigFieldTypeMenu` 在「模板已建、代码未生成」时按短类名显示（不再误报「未选择」）。
- `ConfigDefaultValue` 仍是默认值唯一真源，新增校验覆盖到派生链；doc16 速查同步这两组 API。

### 变更：数据编辑器左树性能优化（懒加载 + 手风琴 + 防抖）

- **懒加载**：`ConfigDataTree.BuildRoot` 只构建根的一层子节点，子文件夹首次展开时填充、折叠时剪枝释放；搜索态自动切回全量构建。
- **手风琴（单展开）**：同一时刻只保留一条展开分支，展开新文件夹自动折叠其余；含当前选中项的文件夹不剪枝。
- **标签缓存**：文件节点前缀标签与资产引用构建期一次算好（`CacheLabel`），行绘制不再每帧 `LoadAssetAtPath`。
- **外部变更防抖**：`projectChanged` 爆发合并为静默 150ms 后一次 Reload（`ConfigDataWindow`）。
- 新增剖析开关 `ConfigDataTree.EnableBuildProfiling`（默认关闭）。doc12 补「左树性能行为」小节。

### 新增：配置模板批量创建（`CreateTemplates` / `GenerateTemplates` / 批量窗口）

- **`ConfigAssetFactory.CreateTemplates(IEnumerable<TemplateSpec> specs)`**（新增嵌套类 `TemplateSpec` / `TemplateFieldSpec`）：
  一次性建 N 个模板，与 `CreateTemplate` 行为一致（自动归置 `配置模板/`、文件名冲突加序号、自动挂 ConfigBase 基类模板、
  `unique` / `fields` 均可指定），但全程只做**一次** `SaveAssets` + **一次** `Refresh`；
  任一条规格失败**整体回滚**（删除本批已建资产后 rethrow），不留半批产物。
- **`ConfigTemplateCodeGen.GenerateTemplates(IEnumerable<ConfigTemplate>)`** 返回 `(ok, failed, errors)`：
  逐条容错写各模板代码文件，末尾统一 `FinalizeGeneration()`（重写查询门面 + 清理旧命名空间残留 + 一次 `Refresh`）——
  N 个模板从「N 次 Refresh + N² 次门面磁盘扫描」降到「1 + 1」。单模板 `WriteFile` 语义不变（内部重构出 `WriteFileCore`）。
- **手动批量窗口 `ConfigTemplateBatchCreateWindow`**：Project 窗口右键模板文件夹 →
  `Assets/HYC Framework/Config/Create Templates (Batch)...`（pri 100，validate 校验选区为文件夹），
  按行粘贴 `显示名,类名[|字段:类型,...]` 批量建模板，可选一键生成代码。
- doc12「程序化创建」小节补批量三入口说明。

## [2.1.0] - 2026-11-08

### 新增：ECS 内容导出编辑器 + 给 AI / CI 的 Unity CLI 入口

按编辑器窗口 mockup 落地首个版本，模块位于 `Editor/ContentExport/`（13 个 `.cs`），
解决「ECS 构建产物只导一部分 / 想看到 Added·Removed·Changed / 分阶段热更新发布」三件事。

- **catalog 合并**：官方 `PublishContent` 每次只产出本次构建目录的全量快照、不合并上一版。
  本模块用镜像 struct 读出上一版 full catalog，按 `RemoteContentId.Hash` 覆盖 / 新增 / 保留 / 真删，
  重建 `ContentSets[].Ids` 下标，再写新 full catalog，**最后**才切 `catalogs.bin`。
  内容 hash 文件（`hash[0]hash[1]/hash`）只追加不覆盖，旧文件保留供在线客户端与回滚。
- **镜像 + 自检**：`ContentExportMirror.g.cs` Copy 官方 internal `RemoteContentCatalogData` 的 3 个纯数据 struct；
  导出前用反射字段树 + `UnsafeUtility.GetFieldOffset/SizeOf` 做布局指纹比对。
  自检**不设独立菜单**，只在 HYC Settings 的 `Content Export/Mirror Layout` 只读显示，
  不一致时只有「提示 → 确定 → 按当前 Entities 版本重写镜像」一条路径；
  因需 Unity 重编译，本次导出会明确终止并提示重跑。
- **入口**：菜单 `HYC Framework/Tools/ECS Content Export`（pri 103）；
  HYC Settings 新增 `Content Export/General` 8 个可持久化字段。窗口为 9 页签纯 IMGUI：
  顶部 `GUILayout.Toolbar` 切页、操作按钮放在各自页内（不设全局动作条），
  Groups 页为 `TreeView` 左树 + `GUIDrawer.SlideRect` 可拖分栏 + 右侧详情，
  统一用 Unity 默认 `EditorStyles`，不自创配色。
- **AI / CI 入口**：新增 `ContentExportCLI`（`-executeMethod` 可用的 10 个无参命令），
  通过 `cli-request.json` 传参、`last-report.json` 回传结构化结果，
  AI 判定成败不解析 Console。命令含 `Help / VerifyLayout / WriteStatus / ExportAll /
  ExportSelected / ExportGroup / ExportEntry / DryRunDiff / SwitchPointer / Rollback`；
  另有窗口直连用的 `ExportAllNow / ExportSelectedNow / DryRunDiffNow` 与
  `ExportGroupById / ExportEntryById / SwitchPointerToPath / RollbackTo`——**不读请求文件**，
  避免工程里残留的 CI `cli-request.json` 覆盖窗口内的 HYC Settings。
- **文档**：新增 `Documentation~/92-ECS内容导出与AI调用指南.md`；同步 README 篇数 44→45、
  索引 347/595→360/639、`MenuLayout.md`、90 号菜单表、02 号操作手册、`AGENTS.md §8`。
- `Editor/HYC.Framework.Editor.asmdef` 补 `Unity.Scenes.Editor` 引用（`PublishContent` 所在程序集）。

### 修复：模板继承模板后 `ConfigAssetFactory` 创建抛 `AmbiguousMatchException`

`ConfigAssetFactory.IsUniqueType` 原用单数 `Attribute.GetCustomAttribute(type, typeof(CfgAssetAttribute), true)`。
`[CfgAsset]` 声明为 `AllowMultiple = true` + `Inherited = true`，而代码生成器给每个生成类无条件写一条特性
⇒ 「模板 B 的 `baseTemplate` 指向模板 A」时，`BeltConfig` 的继承链上有 2 条（自身 1 + 继承自 `EntityProto` 1），
单数版要求恰好 1 条，**在反射读取阶段**（`inherit: true` 的参数上）直接抛 `AmbiguousMatchException`，
与 `Unique` 是 true 还是 false 无关。`Create` 与 `CreateMany` 两条路径都受此影响，
即「多级模板继承」这一文档内场景的工厂创建完全不可用（单层之所以不暴露，是因为链底 `ConfigBase`
由框架预编译提供、本身未标注 `[CfgAsset]`，链长恒为 1）。

现改为只读**本体直接标注**的特性（`GetCustomAttributes(..., inherit: false)`），并用数组版而非单数版，
保证任何情况下都不再抛。生成器保证每个生成类本体恰好一条，语义与原意等价。

同时把框架内读 `[CfgAsset]` 的其余 6 处统一为同一条规则（**只认本体**），此前它们用 `inherit: true`，
在派生类上会连基类那条一起收进来，靠 .NET「派生优先」的返回顺序侥幸取对：

- `ConfigTypeDisplay.GetShortName`（类型的短显示名）
- `ConfigDataTree.SearchName`（树节点搜索名）
- `ConfigDataTree.GetCfgItems`（拼 `FindAssets("t:Xxx")` 过滤串，顺带消掉派生类被收集两次）
- `ConfigDataTree.CloneAsset`（复制前判 `Unique`，**与 `ConfigAssetFactory.IsUniqueType` 是同一判定，两份必须同语义**）
- `TalentConfigPicker.Refresh`（天赋编辑器「配置引用」选择器的类型枚举）
- `ConfigCreateWindow.InitializeCategoryData`（创建器分类，并删掉「无本体特性时回退继承链」的死分支）

依据：配置类一律由模板生成、生成器对每个生成类无条件写一条 `[CfgAsset]`（`ConfigTemplateCodeGen`
中 `CfgAsset(` 仅出现在该特性行本身的三个分支），框架内 3 个非生成类型（`AudioCatalogAsset` /
`ConfigEnumDefinition` / `ConfigTemplate`）也都各自在类型本体标注 ⇒ 本体必定有，继承链兜底无用。

### 修复：HYC Settings 注册表跳过静态类导致设置项不显示

`HYCSettingsRegistry.Build()` 原用 `type.IsAbstract` 一刀切跳过类型，而 C# 静态类编译后是
`abstract sealed` —— 注册表文档承诺收集「静态字段 / 无参 void 方法」，实现却把所有静态宿主排除。
现改为只跳过「抽象且非 sealed」的真正可继承抽象类。修复后 `ContentExportSettings` 的
静态字段与只读布局状态方法才会出现在 HYC Settings 里。

### 修复：类型定义资产的 Inspector 不再显示字段编辑 UI（字段设计收归窗口）

**根因**：11-06 拍板的「字段必须在窗口内设计，不推给原生 Inspector」被误读成「不要用 Unity 默认绘制」。
实现时把 `SceneContentTypeDefEditor` 内嵌进 `SceneContentWindow` 后，仍让 `.asset` 的原生 Inspector
通过同一个 `[CustomEditor]` 取用该编辑器，导致整套字段编辑 UI 出现在资产 Inspector 里
（文档甚至写成「两处等价」）。

- `SceneContentTypeDefEditor` 新增 `IsEmbedded`：`OnInspectorGUI` 在资产 Inspector 上下文直接返回，
  主体不画任何编辑控件；`OnHeaderGUI` 保持干净的资产名头部（仍无 Unity 默认「?」）。
- `SceneContentWindow` 两处 `Editor.CreateEditor` 统一走 `CreateEmbeddedEditor()` 并置 `IsEmbedded = true`，
  窗口右侧仍完整显示 显示名 / 类名 / 字段列表 / 保存·生成代码·校验。
- 文档 14 §3.1 / §3.2 删掉「两处等价」，改为「字段设计只在窗口内，资产 Inspector 不显示编辑内容」。
- **无生成代码改动、无 Breaking**，不需要重新生成类型代码；纯 IMGUI 行为调整。

### 新增：SceneContent 业务 key 映射清单（补齐运行期身份断层）

**问题**：Blob 以资产 GUID 命名，但 `AssetDatabase` 只在编辑器可用、程序化重建 prefab 还会换 GUID；
关卡加载器运行期只有业务身份（配置 id / Addressables 地址 / 资产名），框架却要求「由加载器持有 GUID」
又不提供任何机制 —— Demo 甚至要人工把 GUID 抄进 Inspector，与「无手填 id」自相矛盾。

- 新增 `Runtime/SceneContent/SceneContentManifest.cs`（`SceneContentManifest` + `SceneContentManifestEntry`）。
  导出期维护 `StreamingAssets/SceneContent/index.json`：`{ version, entries: [{ key, guid, assetPath }] }`。
- `SceneContentExporter.Export(Object, string alias = null)`：可选参数，**源码兼容旧调用**。
  key 优先级「显式 alias > Addressables 地址 > 资产名」；`ExportAll()` 自动推断。
  每次导出成功后 **upsert** 清单（同 key 后写覆盖 ⇒ 关卡重建换 GUID 后重新导出即自愈；
  不同 key 指向同一 guid 允许共存）；不同资产撞同一 key 打 Warning 提示改用显式 alias。
- `SceneContentLoader.LoadByKey(string key, ISceneContentSpawner[, side])`：走 `StreamingAssets.ReadText`
  读清单 → 查 key 换 guid → 复用 `Load`。清单缺失 / 为空 / 解析失败 / key 未命中各有独立 Error，
  未命中会**列出全部可用 key**。`Load(guid,…)` 保留为底层通道。
- **不动 Blob**：`SceneContentBlob.BlobVersion` 仍为 3、`LevelGuid` 字段与 WriteSide 往返自校验不变
  ⇒ **存量已导出 blob 零重导**。清单结构版本独立用 `SceneContentManifest.ManifestVersion`（当前 1）。
- **WebGL / Android 无需额外接线**：构建期 `StreamingAssetsManifestBuilder` 递归枚举 StreamingAssets
  （排除 `aa/` / `.meta`）把 `index.json` 写进 `hyc_streaming_manifest.txt`，
  随 `FrameworkBootstrap.InitializeAsync` 的 `PreloadAsync()` 预取；读它走 `StreamingAssets.ReadText`。
- 顺带订正 `ISceneContentSpawner.cs` XML 注释里残留的 `Load(int, …)` 旧签名。
- 样例：`HYCSimpleSceneContentDemo` 改演示 `LoadByKey`、去掉 Inspector 手填 GUID，`AI-NOTES.md` 同步。
  SnowBros 接入：`LevelLoadSystem` 删除 `LevelSceneContentGuid` 硬编码字典，改用 `LevelConfig.MapAddress`
  调 `LoadByKey`；`SnowBrosLevelSetup` 导出时显式传 `LEVEL_ADDRESS` 作 alias。

⚠️ **尚未进 Unity 编译 / 运行验证**。

### 破坏性：场景内容物改为资产 GUID 绑定（移除 A 来源与 `SceneContentAuthoring`）

**关卡身份从「手填 `levelId` + 描述器组件」改为「关卡资产 `.meta` 的 GUID」**，彻底去掉 `SceneContentAuthoring` 组件与 A 来源（显式实例条目）：
- 导出器直接对**关卡 Prefab / Scene 资产**调用（`SceneContentExporter.Export(Object)`），用 `AssetDatabase.AssetPathToGUID` 取 GUID 命名 Blob（`StreamingAssets/SceneContent/<guid>.blob` 与 `…/server/<guid>.blob`）；运行时从关卡加载器持有该 GUID。
- 原因：Unity 运行期无 `gameObject → 资产 GUID` 的 API，组件零手动、不用关卡名、无手填 id 三者只能由加载器持有 GUID 同时满足。
- `SceneContentLoader.Load(int levelId, …)` 改为 **`Load(string guid, spawner[, side])`**（`LoadBytes(byte[], guid, spawner)` 同步改签名）；**无 `[Obsolete]` 重载**，调用方需一次性迁移（SnowBros `LevelLoadSystem` 已加 `LevelSceneContentGuid` 映射 + `ResolveSceneContentGuid`）。
- 删除 6 个文件：`SceneContentAuthoring.cs(+.meta)`、`SceneContentAuthoringInspector.cs(+.meta)`、`SceneContentCapturer.cs(+.meta)`、`SceneContentInstance.cs(+.meta)`、`SceneContentPreviewer.cs(+.meta)`、`SceneContentEditorGUI.cs(+.meta)`；原嵌套的 `SceneContentEntryData` 迁出为独立文件 `Runtime/SceneContent/SceneContentEntryData.cs`（保留为 B 源传输结构）。
- Blob 结构：`SceneContentBlob.LevelId`（`int`）→ `LevelGuid`（`BlobArray<byte>` 存 UTF-8 GUID）；`BlobVersion` 2 → 3。导出器写后做 TryRead 往返自校验（比对 Blob 内 `LevelGuid` 与资产 GUID）。
- `ExternalAssetFilter` 类型黑名单移除 `SceneContentAuthoring`（改由 `SceneContentTypeDef` 承接）；导出入口由「关卡根挂组件」改为「Project 选中 Prefab/Scene 资产」（`SceneContentWindow.ExportSelectedMenu` / 菜单 `Export Blob (Selected)`）。

⚠️ **尚未进 Unity 编译 / 运行验证**。
> 本节描述的是 GUID 绑定落地时的中间状态；其中的 SnowBros `LevelSceneContentGuid` 硬编码字典
> 与「待回填 GUID」问题，已由上一节「业务 key 映射清单」根治（改用 `LoadByKey`，无需任何 GUID 回填）。

### 调整：生成组件 Inspector 简化（内定参数不可编辑 + 去掉定位按钮 + 现代布局）

**`SceneContentMarkerBaseEditor`** 改为「只读信息 + 跳回类型设计」的轻量面板：
- 派生内定参数（localPos / worldPos / path / localEuler）按 `BuiltInParameterNames` 在可编辑区**跳过**，只在下方只读区块出现一次，**不再被当成可编辑字段重复画出**。
- 去掉「定位定义资产」「定位生成脚本」两个按钮，只保留单一主操作「**在 Scene Content 编辑器中打开**」（`SceneContentWindow.OpenAndSelect`，回到窗口并选中该类型定义）。
- 布局整理：头部信息卡（组件名 + 生成提示 + 分隔线）+ 单一强调按钮 + 轻量元信息（类型定义名 / 内容 id，仅异常时弹警告）；`内定参数` 区块默认折叠，降低视觉拥挤。
- 用户每实例字段（如 `Type: Player`）仍可在原生区填写（消费 `[ReadOnly]` / `[CfgVisibleWhen]`）——目前仅此一处能填每实例值；若日后要「全部只读、编辑收归窗口」，需先在窗口加逐实例编辑面板。

**边界**：窗口类型行的右键菜单（加到 GO / 定位生成脚本 / 重新生成）未动，仅清理组件 Inspector 内联按钮。
⚠️ **尚未进 Unity 编译 / 运行验证**。

### 调整：类型定义资产对齐数据配置（创建即按显示名命名 + Inspector 头部去「?」）

**资产改名（对齐数据配置 `ConfigTemplateEditor.SyncTemplateAssetName`）**：新增 `SceneContentTypeCodeGen.SyncTypeAssetName(def)`，
保存 / 生成代码 / 创建资产时把 `.asset` 文件名同步成（净化的）显示名，用 `AssetDatabase.MoveAsset` 搬家、**保留 GUID、不破坏引用**，
冲突自动加序号；已是目标名则不动。创建统一收口到工厂 `SceneContentFactory.CreateType`，创建即同步，不再生成固定的 `NewSceneContent.asset`。
净化规则：`/`、`\` → `-`，其余文件系统非法字符 → `_`，空结果回落 `未命名`（与 `ConfigTemplateCodeGen.DisplayNameToAssetName` 同语义）。
- **⚠️ 存量资产**：已有的 `NewSceneContent.asset` 不会自动改名，回到 Unity 对该资产点一次「保存」或「生成代码」即触发同步。

**Inspector 头部**：`SceneContentTypeDefEditor` 重写 `OnHeaderGUI`，只画资产图标 + 只读资产名，
**不画 Unity 默认头部的「?」帮助图标**（资产名由上述同步逻辑管理，不在头部手改，避免与显示名脱节）。

⚠️ **尚未进 Unity 编译 / 运行验证**。

### 新增：场景内容类型定义工厂类 `SceneContentFactory`（AI / 程序化创建唯一入口）

对齐数据配置的 `ConfigAssetFactory` 与行为树的 `BTAssetFactory`：场景内容类型定义资产的创建**统一收口到工厂**，
禁止散落 `ScriptableObject.CreateInstance<SceneContentTypeDef>()` + 手填 className / 手拼路径落盘。

- `SceneContentFactory.CreateType(displayName, className, targetFolder)`：归置默认文件夹（`SceneContentTypeCodeGen.DefaultTypeFolder`）→ 临时名 `NewSceneContent.asset` 创建 → `NormalizeIdentifiers` 清理不可见字符 → `SyncTypeAssetName` 按显示名改名 → 保存 / Refresh；`className` 为 null 时回落 `NewSceneContent` + 序号，`targetFolder` 为 null 时落到默认文件夹。
- `SceneContentFactory.CreateTypeMany(prefix, count, targetFolder)`：批量创建（显示名 = prefix + 序号）。
- 私有 `EnsureFolder` 从生成器迁入工厂，生成器不再持有「资产创建」职责；`SceneContentWindow` 两处创建入口（菜单 `NewTypeAssetMenu` / 窗口 `NewType`）已改调工厂。
- 类型定义**不参与发号服**（无 ID/GUID，本质是代码模板 / 生成源），故工厂不派发 ID。

⚠️ **尚未进 Unity 编译 / 运行验证**。

### 调整：设计树按显示名「/」拆分类别层级（对齐数据配置资源树）

`SceneContentWindow.RefreshDesignTree` 重写：左树不再按「生成状态」分 `已生成 / 未生成` 两组，
改为**按类型定义显示名里的「/」拆成分类层级**——`场景内容/出生点` → `场景内容`（组）→ `出生点`（叶子），
没有分类段的归入「（无分类）」组；**未生成代码的叶子末尾加「 (未生成)」标**（沿用数据配置 `ConfigDataTree` 的标法）。
类型定义即「类型资源」，组织方式与 `ConfigDataTree` 一致。删除不再使用的 `TypeNode` 辅助方法
（叶子改为内联构造，需带分类名与「未生成」标）。

⚠️ **尚未进 Unity 编译 / 运行验证**。

### 新增：Scene Content 字段对齐 Config Editor（只读 + 关联参数显隐规则）

**字段定义**（`SceneContentFieldDef`）新增两项，与配置模板字段完全同构：
- `readOnly`：组件 Inspector 中禁用该字段输入，仅影响展示、不影响导出。
- `visibility: List<ConfigVisibilityCondition>`：关联参数（AND）。目标字段只能是同类型内的 bool / enum 标量字段（不含自身与列表字段）；bool 条件给勾选值，enum 条件给多值 MaskField。**复用** `ConfigVisibilityCondition`，不另造结构。

**编辑器**：`SceneContentTypeDefEditor` 字段行加第 5 行 Foldout「只读 / 关联参数（显隐规则）」。展开后是只读勾选 + 条件列表（目标字段下拉 / 值控件 / ×）+「+ 添加条件」；行高由 `elementHeightCallback` 按条件条数动态计算，与绘制共用同一份展开索引集合（`HashSet<int>`，允许同时展开多行）和条件数量。无效条件以「（已失效）」占位保留并给黄字提示，不静默丢弃。

**生成器**：新增 `AppendFieldRules`，把规则发射成字段特性 `[ReadOnly]` 与 `[CfgVisibleWhen("字段", true/false)]` / `[CfgVisibleWhen("字段", "值1", "值2")]`；生成文件补 `using HYC.Framework.Config;`。无效条件（目标丢失 / 是列表 / 指向自身 / 类型不符 / enum 值列表为空）不发射，求值时视为满足、字段保持显示 —— 与 `ConfigTemplateCodeGen` 同一套语义。

**统一 Inspector**：`SceneContentMarkerBaseEditor` 从 `DrawDefaultInspector()` 改为逐字段自绘，反射读 `[CfgVisibleWhen]`（AND 求值）/ `[ReadOnly]` 决定跳过 / 禁用字段。规则随生成物走，不依赖定义资产在运行期存在。

**⚠️ Breaking**：改了生成代码 ⇒ 已生成的 `<类名>.cs` 必须点「生成全部代码」重新生成。
**边界**：本次只对齐「只读 + 显隐规则」；检查规则（非空 / 非 0 / 范围）、取成员、资源类型提示属于配置导出专用，未搬。
⚠️ **尚未进 Unity 编译 / 运行验证**。

### 重构：生成组件改用公共基类 + 统一 CustomEditor（Inspector 专属面板）

**结构（Unity 惯用做法）**：新增 `Runtime/SceneContent/SceneContentMarkerBase.cs`（抽象 `MonoBehaviour`，
提供 `PreviewLevelRoot`）；生成器吐出的类从 `: MonoBehaviour, ...` 改为
`: SceneContentMarkerBase, ISceneContentMarker, ISceneContentMarkerPayload`；
`Editor/SceneContent/SceneContentMarkerBaseEditor.cs`（原 `SceneContentMarkerInspector.cs` 重命名，
`.meta` 保 GUID）用 `[CustomEditor(typeof(SceneContentMarkerBase), true)]` 一次性接管全部派生类，
先 `DrawDefaultInspector()` 画用户可配字段，再追加专属面板。**撤掉** `finishedDefaultHeaderGUI`
全局回调那套绕路实现 —— 它虽零侵入，但不是 Unity 惯用做法，且按钮画在 header 回调里没有官方先例。
官方同类范式：Timeline `MarkerInspector` / Cinemachine `CinemachineComponentBaseEditor`
（Unity PackageCache 里 `[CustomEditor(typeof(X), true)]` 共 43 处）。

**面板**：身份条（生成类提示 + 类型定义名 + 内容 id）；三个直达按钮（`打开类型设计并选中`
→ 新增 `SceneContentWindow.OpenAndSelect(def)`、`定位定义资产`、`定位生成脚本`）；
`设计字段（N）`（字段名 / 类型 / 客户端·服务端导出方式，`None` 标「不导出（隐藏）」）；
`隐藏参数（内定）`（`BuiltInParameterNames` 4 个 key + 只读当前值）；可折叠的 payload 预览。
定义按内容 id 反查并缓存；id 对不上但类名对得上时给「生成代码与定义不同步」警告。
`BuiltInParameterNames` 提为公共唯一真源，`ReservedMemberNames` 改为引用它。

**⚠️ Breaking**：改的是生成代码，**已生成的 `<类名>.cs` 必须点「生成全部代码」重新生成**，否则仍是旧的
`: MonoBehaviour`，不会用上统一 Inspector。⚠️ **尚未进 Unity 编译 / 运行验证**。

### 修复：Scene Content 类名 / 字段名含零宽字符时误报「不是合法的 C# 标识符」

**现象**：类型定义资产的 `className` 从聊天 / 文档复制粘贴后末尾带进 `U+200C`（零宽不连字），Unity 文本框与报错里都看不见，但 `char.IsLetterOrDigit` 判 false ⇒ 生成失败并提示「类名「UnitBirthPoint」不是合法的 C# 标识符」，看上去像校验器误判。

**修复**：`SceneContentTypeCodeGen.NormalizeIdentifiers(def)`（新增公共方法、幂等）在生成 / 保存 / 校验前统一清掉类名与字段名里的不可见字符（`U+200B`~`U+200D`、`U+FEFF`、`U+2060`、`U+00A0`、`U+00AD` 及控制字符）并 Trim，有改动则标脏。`WriteFile` 防御性调用一次，覆盖窗口「生成全部代码」与程序化入口；编辑器三个按钮（保存 / 生成代码 / 校验）也各自调用并 `SerializedObject.Update()` 同步 UI。`Validate` 的报错改用 `VisibleIdentifier` 把隐字符显形成 `\uXXXX`，并追加「含不可见字符，点保存或生成代码会自动清理」的可操作提示；字段名同样处理。**不动** `ConfigTemplateCodeGen.IsValidIdentifier`（配置模板 / 枚举 / UI 多处复用，改它影响面过大）。

**⚠️ 注意**：`ContentTypeId` 是 `className` 的 FNV-1a 哈希，清掉零宽字符后 id 会变。尚未生成代码 / 导出数据的定义无影响；若已有按旧 id 导出的数据，需重新导出。

### 变更：Scene Content 窗口重构为「类型设计 / 内容总览」双页签 + 内定参数自动导出

**窗口定位纠正**：`SceneContentWindow` 原先是「选一个 `SceneContentAuthoring` + 内嵌其 Inspector」的启动台，不是编辑器。现改为两个内层页签：**类型设计** = 左侧类型列表（标注已生成 / 未生成）+ 右侧内嵌 `SceneContentTypeDefEditor`，**字段就在窗口内设计**，动作含新建类型 / 刷新 / 保存 / 生成代码 / 校验；**内容总览（只读）** = 点「刷新」自动扫描工程内全部场景与单独 Prefab，左树按 `场景 / 单独 Prefab → 场景或资源 → 挂内容脚本的 GO` 组织，右侧显示用户填写值、内定参数、客户端 payload 预览（直接调 `ToPayloadJson`）与「在 Project 中定位」——**只发现、不改写**，不修改任何定义资产。未打开的场景临时 Additive 加载、扫完即关。

**内定参数**：`SceneContentTypeCodeGen` 在生成的 `ToPayloadJson` 里、用户字段之前恒写 `localPos`（`transform.localPosition`）、`worldPos`（`transform.position`）、`path`（`SceneContentRefPath.GetPath(levelRoot, transform)`）、`localEuler`（`transform.localEulerAngles`），三者为 `[x,y,z]` 数组、`path` 为字符串。用户不填、不在类型定义字段列表里、客户端 / 服务端两侧都有；`levelRoot` 由 `SceneContentAuthoring.GetMarkerEntries` 传入关卡根。四个名字加入 `ReservedMemberNames`（连同校验文案），用户字段撞名会被生成期拦下，避免产出重复 JSON key。`SceneContentJsonWriter` 的 `Key`/`BeginArray`/`Value(float/string)` 已源码实证，导出自校验只验版本 / levelId / 条数，不受 payload key 增加影响。

**⚠️ Breaking / 删除**：`SceneContentTypeDef.scanPrefab` 字段、`SceneContentPrefabScanner.BuildFieldDefs`（及 `MapField`）、`SceneContentTypeDefEditor` 的关卡扫描 UI / `Scan` / `ReverseFillFields` 一并移除——「扫描 prefab / 反填字段」是给旧手工组件做迁移用的，新功能从零设计、没有旧组件要迁移。`SceneContentPrefabScanner.Scan` 保留为**只读发现**，供内容总览复用。若宿主自行调用了被删的公共成员需改走 `Scan`。**改了生成器 ⇒ 已生成的 `<类名>.cs` 必须点「生成全部类型代码」重新生成**才带上内定参数。文档：14 号 §3.1/§3.2/§3.3/§3.4/§3.6/§五 同步；索引文件计数不变（未增删文件：Runtime/SceneContent 10、Editor/SceneContent 12）。⚠️ **尚未进 Unity 编译验证**。

### 变更：Scene Content 字段类型下拉对齐 Config Editor + 抽公共菜单

**公共菜单 `ConfigFieldTypeMenu`（`Editor/DataEditor/`，含 `.meta`）**：把 `ConfigTemplateEditor.DrawTypeField` 里那份最全的类型菜单抽成可复用数据源 + 构建器——`TypeMenuPaths` 分类路径、`EnumRefItems()`（`ConfigEnumCodeGen.LoadAllEnums()`）、`CfgRefItems()`（`TypeCache.GetTypesWithAttribute<CfgAssetAttribute>()` + `ConfigTypeDisplay`）、`GetLabel()`、`BuildMenu()`。菜单项按「值类型 / Unity 数学 / Unity 对象 / 框架 / 多语言」分类，外加「引用/配置引用」「引用/枚举引用」两段动态项；`BuildMenu` 接受 `Func<ConfigFieldType, string> unsupportedReason`，返回非 null 的项用 `AddDisabledItem` **留在菜单里置灰**并附原因，不删项、不另造一套。loc 包未安装时多语言项由公共层统一置灰。公共类不碰 `SerializedProperty`、不建写字段逻辑——各编辑器自己决定选中后的行为；`ConfigTemplateEditor` 有用户暂存改动，本轮**未改**，后续可一行切过去。

**Scene Content 接入**：`SceneContentTypeDefEditor` 字段行的「类型」从原生 enum `PropertyField` 换成 `DropdownButton` + `GenericMenu`；选中「引用/枚举引用/…」自动写 `enumRefClassName`、选中「引用/配置引用/…」自动写 `refTypeFullName`，不再手填类名；类型变化时复位两侧导出设置（客户端 GameObject→`HierarchyPath`、其余→`Direct`；服务端 `None`）。第 4 行改成只读的引用说明（控件集合每帧恒定）。

**⚠️ Breaking（资产序列化）**：删除独立的 `enum SceneContentFieldType`，`SceneContentFieldDef.type` 改为 `ConfigFieldType`（配置模板那份最全清单），新增 `refTypeFullName`。早期手工建过的类型定义资产需重新选一次字段类型；本功能为新建，包内无存量资产。**生成器**：`SupportedTypes` 是「可生成」白名单唯一真源（32 项），编辑器置灰与 `Validate` 兜底都读它；值类型扩展到 `Long/Short/Byte/UInt/Double/Decimal/Char`，Unity 数学结构写成**固定分量顺序的 JSON 数字数组**，`Enum`/`Reference`/`BehaviourTree`/`Addressable`/`AudioEvent`/`LocalizedKey` 落成标量；`SceneContentJsonWriter` 补 `Value(long/double/decimal)` 重载。不支持的 14 项（资源类引用、`Gradient`/`AnimationCurve`、动画片段 / 控制器）在菜单置灰、生成期校验拦截。框架能力项生成的是普通标量字段，没有配置面板那套选择器。**改了生成器 ⇒ 已生成的 `<类名>.cs` 必须重新生成**。文档：14 号 §3.2 / §五 同步。⚠️ **尚未进 Unity 编译验证**。

### 变更：Scene Content 组件挂载入口（Add Component 分组 + 拖拽 / ＋ / 右键）

**Add Component 组别**：生成器吐的 `[AddComponentMenu]` 从 `HYC/SceneContent/<类名>` 改为
`HYC/Scene Content/<类名>`。Unity 原生 Add Component 下拉里**本来就有这个分组**（会把全部已生成类型列出来，
点一下即挂组件），本轮只是把组名对齐成「Scene Content」。⚠️ 改的是生成代码：
**已生成的 `<类名>.cs` 必须重新生成**，否则旧组件仍留在旧组别里。

**窗口三条快捷路径**（`SceneContentWindow → 类型设计` 的类型行）：拖行到 Hierarchy / Inspector 时
窗口把该类型**自动映射成生成的 `MonoScript`** 再拖出去（`DragAndDrop.objectReferences`，Unity 内建加组件；
拖的不是 `SceneContentTypeDef` 资产）；行内 ＋ 用 `Undo.AddComponent` 给选中 GO（可多选）加组件；
右键 `GenericMenu` 提供「加到选中 GO / 定位生成脚本 / 重新生成此类型代码」。加完组件把「内容总览」
标记为过期，切到该页签时自动重扫一次。

**公共解析器 `SceneContentComponentResolver`（新文件 + `.meta`）**：`ResolveScript()` 反查
`{OutputDir}/<类名>.cs` → `MonoImporter.GetScript()`，`Resolve()` → `MonoScript.GetClass()`，
`FailureHint()` 给出「还没生成代码 / 还没编译完」的中文原因。拖拽 / ＋ / 右键三处共用，
未编译一律置灰或拒绝；选中 Prefab 资产本体时提示先进 Prefab 编辑模式。Unity 2022.3.35f1c1 XML
已实证 `MonoScript.GetClass`、`MonoImporter.GetScript`、`DragAndDrop.StartDrag(string)`、
`Undo.AddComponent(GameObject, Type)`、`EditorGUILayout.BeginHorizontal()` 返回 Rect、
`GenericMenu.ShowAsContext` 均存在。

**边界**：Unity 内建的 Inspector 右键菜单不开放注入自定义项，所以「列出全部类型」走的是
Add Component 分组（原生），窗口右键是**类型行上的操作菜单**——两者不是同一件事。
文档：14 号 §3.4 重写 / §3.6 / §五；索引 345→346 文件、592→593 类型、`Editor/SceneContent/` 12→13。
⚠️ **尚未进 Unity 编译验证**。

### 变更：生成组件 Inspector 只读内定参数 + Hierarchy 右键动态类型列表

**生成组件 Inspector 补只读展示**（新文件 `SceneContentMarkerInspector.cs` + `.meta`）：订阅
`UnityEditor.Editor.finishedDefaultHeaderGUI`，按 `ISceneContentMarker` 过滤，在组件标题下画出
只读（`EditorGUI.DisabledScope`）的 `localPos` / `worldPos` / `path` / `localEuler` 与内容 id，
并直接调 `ToPayloadJson` 出**客户端 payload 预览**。不用 CustomEditor：生成组件类名各异且落在
宿主程序集，逐类生成 Editor 会多出一堆文件；`[CustomEditor(typeof(MonoBehaviour), true)]`
又会接管全工程 MonoBehaviour。header 回调**零侵入、不改生成代码、不需要重新生成**。
Inspector 里拿不到 `SceneContentAuthoring` 的关卡根，预览按 `transform.root` 算；真正导出时
`levelRoot` 仍由 `SceneContentAuthoring.GetMarkerEntries` 传入。

**Hierarchy 右键 / 顶部 GameObject 菜单动态类型列表**（新文件 `SceneContentHierarchyMenu.cs` + `.meta`）：
`[MenuItem("GameObject/Scene Content/Add Component...", false, 20)]` 是静态特性，工程里动态生成的
类型没法注册成静态子项，所以点开时用 `GenericMenu` **现场列出全部 `SceneContentTypeDef`**：
已编译的可点，未生成 / 未编译的置灰并附原因，首项标明当前目标。有选中 GO 就给全部选中 GO
加组件；Hierarchy 空白处右键（无选中 GO）则新建一个以类型显示名命名的 GO 并挂载，整步可撤销
（`Undo.RegisterCreatedObjectUndo`）。`Scene Content Window` 工具栏「给 GO 加组件」按钮调出的是
**同一份** `SceneContentHierarchyMenu.BuildMenu()`，两条入口共用 `SceneContentComponentResolver`
的判定，不各写一套。

**边界**：Unity 内建 Inspector 右键菜单不开放注入自定义项，「列出全部类型」仍以
`[AddComponentMenu("HYC/Scene Content/<类名>")]` 的原生分组为准；本菜单是另一条入口。
⚠️ `GenericMenu.ShowAsContext()` 从 `[MenuItem]` 回调弹出依赖 Unity 菜单命令的 GUI 事件上下文，
静态校验覆盖不到；若实测不弹出，用工具栏按钮那条入口（在真实 GUI 事件里，确定可用），
或后续改为自建弹窗。**Unity 编译 / 运行未验证**。

文档：14 号 §3.4 补两条路径与 Inspector 只读展示；`MenuLayout.md` 新增
「GameObject/ 下的场景内容挂载入口」小节（该坐标系不参与三档 priority）；
索引 346→348 文件、593→595 类型、`Editor/SceneContent/` 13→15；README 索引行同步。

### 变更：Scene Content Window 窗口骨架照抄 ConfigDataWindow（左侧 Unity TreeView）

**首版自造轻量分组树（Foldout + 自绘隔行底色），左侧大片空白、与配置窗口不一致，已推倒重做。**
现在 `OnGUI` **照抄** `ConfigDataWindow` 的绝对 Rect 坐标系（工具条 `0..22`、搜索栏 `22..48`、
左树 `48..底`、右侧内容区占满剩余），左栏换成真正的 `UnityEditor.IMGUI.Controls.TreeView`：

- **新文件 `Editor/SceneContent/SceneContentTreeView.cs`**（+ `.meta`）：`SceneContentTreeNode`（`payload`
  由窗口解释）+ `SceneContentTreeView : TreeView`。行样式**照抄 `ConfigDataTree`**：
  `showAlternatingRowBackgrounds = true` ⇒ **隔行深浅底色铺满整块 rect，连没有数据的空行也铺**；
  `rowHeight = EditorGUIUtility.singleLineHeight + 6`；`AssetDatabase.GetCachedIcon` / `Folder Icon`
  行图标；`LabelStyle` 垂直居中；`GetContentIndent + 16` 缩进；`ExpandAll()` 默认展开。
  行内 ＋ 的画法照抄官方 Input System 包 `InputActionTreeView.RowGUI`（`GUI.Button` + `GUIStyle.none`）。
- **两个 TreeView 实例**：设计页按「已生成 / 未生成」分组，总览页按 `场景 / Prefab → 资源 → GO` 分组；
  共用一个 `SearchField`，搜索直接走 `TreeView.searchString`（不再手写过滤）。
- **交互全部保留**：`SelectionChanged` 选中、`ContextClickedItem` 右键、`CanStartDrag` +
  `SetupDragAndDrop` 拖出 `MonoScript`、行内 ＋ 给选中 GO 加组件。
- **右侧空态照抄 `ConfigDataContainer.DrawCenteredHint`**（`BeginVertical + FlexibleSpace + wordWrap`）。
- **分界线照抄**：竖线 + 搜索栏下 / 工具条下横线，`GUIDrawer.SlideRect` 可拖动调宽。

**功能不变**：双页签、窗口内设计字段、内容总览只读扫描与 payload 预览、顶部一行工具条。
API 实证（2022.3.35f1c1 安装目录 XML）：`TreeView.showAlternatingRowBackgrounds` / `rowHeight` /
`ExpandAll` / `SetExpanded` / `FindItem` / `SetSelection` / `GetContentIndent` /
`SetupDepthsFromParentsAndChildren`、`CanStartDrag(CanStartDragArgs)`、
`SetupDragAndDrop(SetupDragAndDropArgs)`、`ContextClickedItem(int)`、`SelectionChanged(IList<int>)`、
`TreeViewItem.AddChild` 全部存在；行内按钮用法由官方 `com.unity.inputsystem` 的
`InputActionTreeView.RowGUI` 实证。⚠️ **Unity 编译 / 运行未验证**（沙箱禁编译），需进 Unity 编译确认。
索引：348→349 文件、595→597 类型、`Editor/SceneContent/` 15→16。

### 新增

- **`ConfigAssetFactory.CreateTemplate`（模板创建收口）**：新增 `CreateTemplate(displayName, className, folder)` 作为 `ConfigTemplate` 资产创建的唯一入口——folder 为空时自动归置到 `根目录/配置模板/`，文件名由 displayName 净化而来、冲突自动加序号，自动挂框架级 ConfigBase 基类模板。模板是无 `ID`/`GUID` 的框架基础设施资产（不参与发号服），此前对模板调 `Create`/`CreateMany` 会因派发 ID 失败而整体回滚（无法创建）；同时把两处绕开工厂的散落创建（`ConfigTemplateCodeGen.CreateTemplateAsset` 的 `CreateInstance` + 手拼路径、`ConfigExcelImporter.ExecuteNewTemplate` 模式①建模板）收口改调工厂，`CreateTemplateAsset` 保留旧签名内部委托。

- **数据配置窗口支持纳入外部资产（虚拟文件夹「外部配置」）**：从 Project 窗口把资产拖到左侧树的**空白区**（拖到真实目录行仍是原来的移动行为），松手后弹确认框列出资产名，确认即在树底部虚拟文件夹「外部配置」下登记一条**引用**——资产本体不移动、不复制、不改名。该文件夹有独立配色，选中时右栏显示用法说明；右键成员可「移除（只删引用）」「定位资源」「在 Inspector 中打开」。只收单个主资产，文件夹与预制体 / 脚本 / 代码等黑名单类型会被拒绝，并给出具体原因。
- **外部配置：`.inputactions` 只给跳转按钮**（`InputActionsAssetEditor`，约 130 行）：右栏显示资产名 / 路径 + 居中的「在官方编辑器中打开」，点了进 Input System 自己的窗口。
  - 三个候选都评估过：**嵌官方编辑窗口**（动作表 / 绑定编辑 UI）—— 做不到，`EditorWindow` 39 个公开成员没有 Embed / Attach / Reparent / Host，`docked` 只是只读状态，官方窗口是 `internal`，`rootVisualElement` 是 UITK VisualElement 而本窗口是 IMGUI；**嵌原生 Inspector** —— 能嵌但不是编辑界面，且导入器那套会带进 Asset Post Processors 等无关控件；**自建编辑界面** —— 与官方重复演进、包一升级就腐化（实现过一版 714 行，已移除）。
  - 术语定死：**「官方编辑器」= 独立的编辑窗口（嵌不进来）**；**「原生 Inspector」= Project 选中资产时的属性面板（能嵌，但不是编辑界面）**。需求说「把官方编辑器放进来」时指的永远是前者。
- **配置模板支持「唯一」（Single）**：`ConfigTemplate` 新增 `unique` 字段，模板 Inspector 在「基类模板」下方提供勾选框（默认不勾）。勾选后生成 `[CfgAsset("...", 0, unique: true)]`，即既有的 `CfgAssetAttribute.Unique` 语义（创建器不再提供二次创建、`ConfigAssetFactory.Create` 拒绝重复、`CreateMany` 不支持批量）。此前该能力只能靠手写特性获得，模板产出一律 Multiple。


### ⚠️ Breaking（2.1.0 升级必读）

本版含**删除公共类型与语义反转**。曾按破坏性评估过 3.0.0，最终为保持版本序列连续定版 2.1.0（未发 3.0.0）。逐条对照迁移：

| # | 破坏性变更 | 替代写法 | 需重生成配置代码 |
| --- | --- | --- | --- |
| 1 | `OpenWindowPart<T>(...)` 四个重载全部移除；`BaseWindowPart`、`AbsParentBaseWindowSystem` 类**已删除** | `Open<T>(parent, args)` / `Open<T>(view, parent)` | 否（宿主手写代码改） |
| 2 | 低层已注册表 `HYC.Framework.Config.ConfigManager` 改名 `ConfigRegistry` | 宿主查询统一用门面 `{ns}.ConfigManager.{Type}`；仅自建加载系统调 `ConfigRegistry.Register` | 否 |
| 3 | `world.GetCfg{ClassName}(id)` / `GetCfg{ClassName}List` 扩展**已删除**（blob 行值拷贝违反 EA0001，未命中读垃圾） | `ref var row = ref ConfigManager.{Type}.GetByID(id)`；宽松判断用 `Contains(id)` | 是 |
| 4 | `ConfigTemplateField.exportTarget`（Client/Server/Both）字段**已移除** | 两侧各自 `clientExport` / `serverExport`，该侧不导出就选 `mode = None` | 是 |
| 5 | 导出中止语义：原「有任何检查项即中止」→ **仅 Error 级中止**（Info/Warning 只展示） | — | 否（行为放宽） |
| 6 | 服务器侧 Unity 类型（Sprite/Texture2D/GameObject/AudioClip/Material/Mesh/…/AnimationClip/AnimatorController + Color/Color32/Gradient/AnimationCurve）**强制只能「不导出」** | 服务器下拉已不提供其它选项；历史存档若仍是「直接导出」会被生成期红字拦截，改回「不导出」 | 是 |
| 7 | 生成代码命名空间默认从 `HYC.Sample.Generated` 改为 `{命名空间root}.config`（root 留空取公司名，回落 `Default`；枚举为 `{root}.Enum`） | 在 HYC Settings → CodeGen 设定 root | 是 |
| 8 | `HYC.Framework.Runtime.GameLog`（含嵌套 `DebugLogExt`）**已删除**（全仓库零引用，与 `Log` 职责重叠） | 日志落盘用 `Log.Open(dir)`；需要给 `Debug.Log` 加时间戳请自行实现 `ILogHandler`（记得能还原） | 否 |
| 9 | 生成代码目录统一收口到 `Assets/HYC/Generated/`（`Config`/`UI`/`Attr`/`Talent`/`BT/Nodes` 分子目录，单一真源 `GeneratedPaths`）；Attr/Talent 命名空间从向导硬编码收口为 `{root}.Attr` / `{root}.Talent` | 存量旧目录跑菜单 `HYC Framework/Config/Migrate Generated Code` 一键搬迁；重新生成 Attr/Talent 后把宿主 `using` 改到新命名空间 | Attr/Talent 重生成后是 |

> 升级步骤：① 按上表改宿主代码 → ② `Regenerate All Config Code` → ③ 逐表确认单侧字段已改「不导出」 → ④ 跑一次工具栏「检查」。

### Added

- **地图编辑器：命名值层（多网格）+ 道具占地 + 规则排序（`Runtime/Map/*` + `Editor/Map/*`，62 号文档同步）**：把「一格一个字节」这条约束真正用起来——此前它只能表达「这格是什么材质」，于是「能不能踩」被迫寄生在地形材质上，地形种类一旦为通行服务而膨胀，「浅水可走 / 深水不可走」这类需求就再也表达不了。三块改动：
  - **命名值层**：`MapTileSet.extraGrids`（`MapGridDef` = 一层名字 + 一张值表 `List<MapMaterial>`）定义「有哪些层、每层有哪些值」；`MapAsset.extraGrids`（`MapGridLayer` = 一份 `byte[]`）存数据本体；`MapAutoRuleSet.sourceGrid` 决定「这一层的规则看哪份数据」。规则本身**不知道「网格」这个概念**——它只是拿一个 `CellAt` 委托求值，所以同一条规则写法作用在地形层还是通行层，只取决于传进去哪一层的 reader。**多个规则集读同一层**（`sourceGrid` 相同）是常规用法：一个网格铺好几层视觉（河流压在草地上）。**第 0 层是特例字段而不是数组第 0 项**：`materials` / `MapAsset.cells` 是初版就有的序列化字段，挪进列表会让已配好的资产数据作废，故第 0 层保留原名、其余层走 `extraGrids`，对外只有一套 `GridXxx(int grid, …)` 访问器（`GridName` / `ValuesOf` / `ValueCount` / `ValueOf` / `CellValueOf` / `IndexOfKey` / `IsWalkableIn` / `WalkableGrid`），用起来没有特例感。（本条修正上面地图条目里「只存一层『每格是哪种材质』」的说法：地图是 **N 层**，每层都是 `width × height` 字节。）
  - **通行层独立**：`MapTileSet.walkableGridIndex` 指定哪一层负责通行判断（默认 0 = 地形层自己的 `walkable`）。指到独立通行层后，地形层的 `walkable` 不再参与判断。编辑器调色板对「不是通行层」的值行画一个**橙色小点**——勾了不生效必须看得见，否则就是「明明勾了怎么还能走过去」这种最难查的误判。`MapView.IsWalkable` 改走 `tileSet.WalkableGrid`。
  - **道具占地（footprint）**：`MapPropDef.width / height`（锚点**左下角**）+ `prefab`（框架**不自动实例化**，生成时机/生命周期/对象池都跟玩法强相关）。占地不可重叠：`SetProp` 放新的之前先删掉重叠的旧道具；`GetPropIndexAt` 改**覆盖式**命中（点到 3×3 树的任意一格都能整个删掉）；新增 `PropSize` / `PropBounds` / `CanPlaceProp`。画布按整块矩形画 + 锚点那格加深色，笔刷预览在放不下的位置变红（不等点下去才发现没反应）。`MapValidator` 改为按占地矩形两两查重叠。
  - **规则排序**：`MapAutoRules.SortBySpecificity(List<MapAutoRule>)` —— 按「约束位数」降序重排，两个入口「按特化度排序」（组内）/「排序本层」（该层所有组各排一遍，**不动组顺序**——组顺序是「一套过渡压另一套」的语义，打乱它会破坏「先铺过渡再铺底色」）。**用插入排序而不是 `List.Sort`**：后者不稳定，同分规则的相对顺序会随机器变，那等于「同一份配置在不同机器上画面可能不同」。
  - **Blob v2（⚠️ 不兼容 v1）**：`BlobVersion` 1 → 2，新增 `GridCount`、`Cells` 从「单层」改成**扁平多层**（第 g 层占 `[g·W·H, (g+1)·W·H)`）。旧 `.blob` **读不出来**（直接报版本不符），升级后每张地图都要重导一次——这是有意的：让旧文件读失败，比让它被当成 v2 解析出一张乱七八糟的图好得多。指纹同时扩到覆盖**所有层名 + 所有值 key**（层级或值顺序一变，旧地图索引就整体错位，只能靠它拦住）。`MapBlobLoader.Validate` 加 `GridCount ≥ 1`、`cells.Length == GridCount·W·H`、层数一致、**逐层**值越界。
  - **编辑器**：调色板顶部「编辑网格」下拉（切层即作废矩形预览——不同层的格子值含义不同，混着看会误判）；右侧新增「网格」区（改层名 / 加层 / 删层定义 / 定通行层）——**加层同时改瓦片集与地图资产**，**删层只删定义、不删数据**（数据只增不减，误删定义还能改回来），并把指向被删层的 `sourceGrid` 与 `walkableGridIndex` 夹回第 0 层（否则会留下「读第 3 层而只有 2 层」这种只在运行时才炸的悬空引用）；值的增删**只允许追加与删末尾**（值下标直接写进 Blob，中间插入会让后面所有值整体平移，旧地图静默错位成一张「看着正常但全错」的图）。光标信息改成**逐层报值**（哪层是什么 + 只有通行层标可走/阻挡）+ 逐层报 `Evaluate` 结果（带「读哪层」）；画布渲染分三遍：第 0 层值底色 → 当前编辑层半透明色标 → 各层瓦片。
  - 自检：`Runtime/Map`（8 文件）与 `Editor/Map`（7 文件）过 `hyc_verify.py` 三项全 0；索引 100 号 338 文件 / **572 → 574 类型**（新增 `MapGridDef` / `MapGridLayer`）。
  - ⚠️ **尚未进 Unity 编译验证**。宿主侧需重跑 `Tools/Tests/Update Public API Snapshot`（累计删除 `MapAutoTile` / `MapWetness` / `MapTerrainDef`，新增 `MapGridDef` / `MapGridLayer`）。

- **瓦片地图系统 `HYC.Framework.Map`（规则式自动拼接 + Blob 导出 + 装载器 prefab，新文档 `Documentation~/62-地图编辑器.md`）**：解决 tilemap 手摆的两个死结——「边缘对不上」（干沙挨着水该变湿沙）与「数据在场景里」。核心取舍：**地图只存一层「每格是哪种材质」**，铺哪张瓦片由**规则**在加载时算，所以 512×512 地图在磁盘上是 256KB 出头，且**换美术、改规则、加图层都不用重导地图**。
  - **模型 = 规则，不是固定 16/47 查表**（与 LDtk Auto-Layer Rule 同构）：`MapAutoRule` = 一个 **3×3 邻域图案 → 一到多张候选瓦片**；`MapAutoRules.Evaluate` 是**唯一求值器**，编辑器画布与运行期 `MapView` 走同一条路径 ⇒ 不存在「编辑器里看着对、跑起来不对」。图案行优先、y 向上（上排 0-2 / 中排 3-5 / 下排 6-8，`Center=4`），每格取值 = 格子值（`-1` 通配 / `0` 必须为空 / `n` 必须材质 `n-1`）。相比固定表，它多出的是「邻居是谁」这一维：三种材质挤在同一格角上也能各写一条规则解决，而 47-blob 结构上做不到（它每一位只记「同类 / 不同类」）。
  - **A + B = C 过渡瓦片**：过渡图 C 是**与 A、B 同尺寸的一整格**（不是半格窄条）。编辑器带**过渡向导**：选材质 A / B、填 16 张过渡图（位序 `N=1 / E=2 / S=4 / W=8`），一键生成 16 条互斥规则（中心固定 A、四条边按位填 A 或 B），组插在组列表最前（过渡优先于底色规则）。这 16 张就是 Tiled Wang 集 / LDtk Rules Wizard 产出同一套。需要内凹角修正时在 16 条之后补几条带对角约束的规则即可，不必去找整套 47 张图。
  - **多层读同一份数据**（pure auto-layer）：一格数据只能属于一种材质，但视觉常要叠——最典型是「河流是画在草地上的地上物」。两个规则集读同一网格，底层对「河」这格铺草、上层对同一格铺水面；数据一份、材质一种，视觉是叠的。`ruleSets` 的**列表顺序就是图层顺序**（index 0 在最下），`MapView.Layers[i]` 恒对应 `ruleSets[i]`（空层也建）。
  - **规则组可整组启停 + 规则可带概率**（照 LDtk 抄的两处）：`MapAutoRuleGroup.active` 一键关掉整组，调某套过渡时画布上就只剩这一套；`MapAutoRule.chance` 小于 1 时按**格坐标散列**判定，不是 `Random`（同一格每次加载、每台机器、每次回放结论一致；用随机数抖会在联机/回放里表现为「两边花纹不一样」）。种子取自图案内容而非规则下标，调换顺序不会让整张地图花纹重排。候选多张瓦片同理按坐标散列稳定挑一张。
  - **可行走写在材质上、派生不入档**：`MapMaterial.walkable`（河流/岩浆关掉，草地/花草打开），`MapView.IsWalkable(x,y)` 对地图外 / 空格 / 未加载一律 false（地图边界不该被走出去）。碰撞只由**勾了「生成碰撞」的那一个**规则集生成，且**只给不可走的格子**挂 `TilemapCollider2D`——多层都开会给同一格叠出多个碰撞体。同一张 Sprite 要「一处挡一处不挡」必须造两份 `Tile`，因为 `Tile.colliderType` 是**资产属性**不是实例属性。
  - **数据模型**：`MapTileSet`（材质表 `materials` + 扁平瓦片池 `tiles` + 规则集 `ruleSets` + 道具类型 `props`）→ `MapAsset`（`[PreferBinarySerialization]`，宽高 + `byte[]` 网格 + 道具落点）→ `MapBlob`（只存材质索引 + 道具 id，附**材质 key** 的 FNV-1a 指纹）→ `MapView`（读 Blob 建 `Grid` + 每规则集一层 `Tilemap`）。**三个列表刻意分开**：材质是玩法语义（存档/寻路/伤害只认它），瓦片是表现；一旦让材质自己持有一套固定槽位瓦片，就退回「一种材质只能有一种长相」。指纹只覆盖材质 key，**瓦片与规则不进指纹**——换美术不该逼着重导地图。材质下标 +1 偏移是刻意的：0 留给「空」。
  - **编辑器 `HYC Framework/Map/Map Editor`(74) + `Export Blob (Selected)`(75) / `Export All Blobs`(76) / `Export Prefab (Selected)`(77) / `Validate Maps`(78)**：画笔 / 擦除 / 填充 / 矩形 / 道具五工具，笔刷 1–9，缩放 0.35–3×，网格开关，**「只看层」**（调规则时只渲染当前层）。左侧材质调色板（每行带 `walkable` 勾选，可直接改）+ 道具；右侧地图设置 / 瓦片池 / 规则集 / 规则组 / 规则列表 / **3×3 图案编辑器**（左键下一档、右键上一档，值循环「通配 → 空 → 各材质」）/ 选中规则的候选瓦片横条 + `chance` + `breakOnMatch` / 过渡向导 / 导出。**光标信息逐层报出 `Evaluate` 结果**（「层2 水面：瓦片 7」或「不铺」），规则没配好时这是唯一能定位到具体一层的地方。画布**先铺材质底色再叠各层瓦片**，于是「瓦片没配图」（露底色）与「规则没命中」（露更深空底色）是两种不同视觉。**矩形拖动期间只写内存副本**（规则求值全部读副本，画布已是最终效果），松手才提交，拖出画布或 Esc 放弃；一笔一次撤销（不是一格一次）；拖动用 Bresenham 插值补格（材质笔刷与道具摆放共用同一份实现）；道具稀疏、一格一个。
  - **导出**：`Assets/StreamingAssets/Map/<mapId>.blob`，导出后读回自校验（尺寸 / mapId / 格子数 / 道具数 / 指纹），任一不符直接报错而不是静默产坏文件；prefab 产出的是**装载器**（`MapView` + mapId + 瓦片集），不把几万格烘成 Tilemap——否则每张瓦片都要建 Tile 资产、地图一改就得重建。
  - 命名空间刻意不叫 `HYC.Framework.Tilemap`（会遮蔽 `UnityEngine.Tilemaps.Tilemap` → CS0118/CS0234）。文档：62 号重写为规则模型（原理 / 操作 / 过渡怎么配 / 可行走 / 排错 / 刻意不做的事）；索引 100 号补 `Runtime/Map/`、`Editor/Map/` 两组；`MenuLayout.md` 补 `Map/` 74–78 与 Assets/Create 入口。
- **分屏相机可各转各的视角，且「视角不同也能并拢」(`CinemachineSeamFraming.SetOrbit` / `CinemachineDualView.SetOrbit` + 样例右键转视角)**：双人分屏里两个角色看不同角度是常态，原来没有任何入口 —— 框架把 `Follow` 换成锚点后 `FollowOffset` 无人可写，宿主自己去写又会在合屏时被覆盖。现在跟随偏移由 `CinemachineSeamFraming` 统一持有（`m_OrbitA/B`）：分屏时**各写各的环绕角**，合屏时**两侧混合成同一个方向与长度** —— 方向取两侧单位向量的平均（两侧大致反向时退回 A 的方向，避免「正上方俯视」这种退化视角），长度取「两侧原长度的较大者」与「装得下两人的最小长度」的较大者（只放大不缩小，FOV 不碰）。锚点相同 + 偏移相同 ⇒ 两台相机位姿完全一致，所以**两侧视角本来就不一样，点合屏照样能并拢**。偏移改为**每帧整份写死**（不读上一帧的 `FollowOffset`），`blend` 回到 0 时天然就是原值 —— 顺带干掉上一版 `m_DistanceApplied` 的插值残留补丁。样例 ① 增：右键按住拖动转鼠标所在那一侧的视角（左右转圈、上下抬压，IMGUI `Event.current` + `e.Use()` 吃掉事件避免 Game 视图弹右键菜单）、合屏后两侧一起转、面板「两侧视角复位」。文档同步：59 号 §2.1（API 表）/ §3.8（新增「右键转视角」小节）/ §6.2 / 验收清单；58 号 §4.7（并拢要点 3/4/5 重写）；样例 `README.md` / `AI-NOTES.md`。

- **工具栏「仅场景运行」按钮（`Editor/PlaySceneToolbarButton.cs` + `Runtime/BootstrapGate.cs`，`60-引导与世界-Bootstrap.md` 新增「仅场景运行（调试用：跳过引导）」）**：调试单场景时不想拉起整套框架引导。在主工具栏 play 控件右侧注入 `▶ Scene` 按钮（tooltip `Play Scene Only (skip framework bootstrap)`）：点击置 `SessionState["HYC.Framework.PlaySceneOnly"]` + `BootstrapGate.ShouldSkip` 并进入 Play；`FrameworkBootstrap.Initialize` / `FrameworkModeBootstrap.Initialize` 顶部查该闸门，为真即 `return false` ⇒ Entities 自动建默认世界，只跑当前场景、跳过引导。宿主**零改动**——只要把框架 `Initialize` 返回值透传给 Entities（`return new FrameworkBootstrap().Initialize(name);`）；完全自定义的宿主 bootstrap 想用可自己加一行 `if (HYC.Framework.Runtime.BootstrapGate.ShouldSkip) return false;`。已知待验证：跳过引导后默认世界会自带创建框架里未标 `[DisableAutoCreation]` 的 system（如 `FrameworkCleanupSystem`），若 `UpdateGroup_Root` 非 player-loop 根组可能刷 warning；样例 Demo 系统均为 `[DisableAutoCreation]` 不受影响。

- **`CinemachineDualView.CombineAroundPlayers()` —— 合屏改成「两台相机慢慢并拢」(`Runtime/Cinemachine/CinemachineSeamFraming.cs` / `CinemachineDualView.cs`)**：原「合成一个屏」只有一条路 —— `Combine` 用 `SeamState.Push = ±1.5` 把接缝推出屏幕，观感是**一侧被挤走**；两人并没有靠在一起，跟「双人合作走位」的意图不符。新增并拢路线：`CinemachineSeamFraming` 在 `Bind` 时把两台 rig 的 `Follow` 从「各自角色」换成框架托管的跟随锚点（`[HYC Seam Follow A/B]`），缓存 rig 里的 `CinemachineFollow` 与原始 `FollowOffset`；`GroupBlend` 以指数衰减（`GroupSpeed`，默认 3.5）从 0 平滑到 1，过程中把锚点插值到**两人中点**、把 `FollowOffset` **等比放大**拉远（保持俯角，**不动 FOV** —— FOV 归 `CinemachineViewSplitter` 的补偿管）。收尾时两台相机的位置 / 朝向 / 距离完全一致，左右两半才真的并成一张连续图。配套：`MergeBlend` 公开只读进度；接缝光带与缝隙宽度按 `MergeBlend` 淡出、退回分屏时按基准恢复；`blend` 归零那一帧补一次精确还原 `FollowOffset`（否则插值残留会一直挂着）；`Separate` 里显式 `GroupBlend = 0` 让两台相机各自撤回。`Combine` 语义同时收正为**溶化**（`Crossfade = ±1`、`Push = 0`），固定机位没有可并拢对象时`CombineAroundPlayers` 打警告并退回溶化。`SameWorldSplitDemo` 面板按钮改接 `CombineAroundPlayers()`；`DualStyleSplitDemo`（固定机位、`AutoFraming = false`）保留 `Combine`。文档同步：59 号 §2.1（两种合屏的对照表 + `MergeBlend`/`GroupSpeed`）、§3.1、坑清单 15/16、验收清单；58 号 §4.7（新增「合屏 = 并拢成一景」机制说明）；样例 `AI-NOTES.md` 面板对照表与验证清单。

- **样例 ① 改成「同一个大场景 + 双人分屏」（`Samples~/HYCSimple/Cinemachine/SameWorldSplitDemo.cs` + `Scenes/SameWorldSplitDemo.unity`，替换原 `SeparateWorldsDemo`）**：原来 ① 演示的是「两个世界相距 200 m、各看各的」，实际项目里更常见的是**一块地图、两个角色、一人一半屏**——两半是同一张地图的不同角度，而不是两张地图。新版：一个 90×90 的地面 + 中央高塔 + 两排拱门 + 散落箱子，红蓝两个角色，两台 rig 各带 Brain + 各自跟随一个角色（输出通道由 `CinemachineViewSplitter` 自动分流），走 `Composite` 接缝合成 ⇒ 接缝可任意角度 / 占比。**Game 视图可直接操作**：按住发光接缝拖分屏线、按住红/蓝方块拖角色（`Event.current` 分发，`ViewportPointToRay` × 角色水平面求交），面板另有「两个角色回原位」。图层策略改成 `~(1 << 5)`（除内置 UI 层外什么都看）——「两半是同一张地图」不靠 cullingMask 实现。文档同步：59 号 §1.3 / §6.2、58 号 §4.9 / 样例表、样例 `README.md` / `AI-NOTES.md`。

- **接缝光带 `SeamState.GlowWidth / GlowColor / GlowPulse`（+ `CinemachineDualView.SetGlow() / ClearGlow()`）**：沿接缝叠一条**加法混合**的发光带（高斯带 + 细亮芯 + 可选呼吸），让「切在哪儿」肉眼可见。纯视觉，不参与 `SignedDistance`，不影响玩法判定。动机：一条数学上存在的线在画面上是不可见的，做成可拖拽的分屏线时用户根本不知道往哪儿按。
- **`DualStyleSplitDemo` 支持在 Game 视图里直接拖拽**：按住发光接缝拖 → 分屏线跟鼠标走；按住橙 / 青方块拖 → 角色在世界里跑，方块压到接缝上逐像素变形；`FollowPlayers` 模式下拖角色 → 接缝自动跟着两人连线转。鼠标读 `Event.current`（IMGUI）而不是 `Input.GetMouseButton*` —— 后者在「Active Input Handling = Input System Package」的工程里直接抛 `InvalidOperationException`，样例不该逼使用方改设置。写法见 59 号 §3.8。

- **输入组件生成器：自动生成的输入 asmdef 补 `Unity.Collections` 引用（DC0061 修复）**：`InputComponentGenerator.EnsureAsmdef` 产出的 asmdef 引用 `Unity.Entities`，而 Entities 1.0 公开暴露 `Unity.Collections.AllocatorHandle`，DOTS 程序集校验（DC0061）要求依赖 `Unity.Entities` 的程序集也必须**直接**引用 `Unity.Collections`，否则宿主编译报 `Assembly X relies on Unity.Entities which uses the Unity.Collections AllocatorHandle type but does not have a reference to Unity.Collections`。新增 `Unity.Collections` 到生成 asmdef 的 references（模板与类注释同步）；并修正 `Samples~/HYCSimple/Input/{UI,Sense}` 两个样例 asmdef（导入 HYCSimple 会复现同一错误）。宿主**已存在**的输入 asmdef 不会被覆盖（生成器跳过已有文件），需手动补 `"Unity.Collections"` 一行或删除后重新生成。

- **Cinemachine 接缝合成：任意角度 / 弯曲 / 合并 / 双世界 / 跨缝穿越（`Runtime/Cinemachine/` 4→11 文件 + Resources shader + 58 号新文档）**：把「分屏线」从 `Camera.rect` 的**轴对齐矩形**升级成**参数化接缝**。**根因判断**：`Camera.rect` 只能轴对齐矩形，斜切 / 弯曲在数学上不可能表达（业界同结论：Plume3D `SplitLayout.angled` 因「半平面不是轴对齐矩形」专门切到 RT 合成路径）。正解 = 两台相机各渲**整屏** RT + 合成 shader 逐像素择一。**① 核心抽象**（`CinemachineSeamState`）：`struct SeamState { Point / Angle / Curvature / GapWidth / Feather / Noise / NoiseSpeed / GapColor / Push / Crossfade }` + `enum SeamSource { Authored / FollowPlayers / Transform }` + `SeamPresets.FromLayout`。斜切 = 改 `Angle`、弯曲 = 改 `Curvature`、加宽/抖动 = `GapWidth`/`Noise`、合并 = `Push` 推出屏幕 + `Crossfade` 叠化 —— 全部一套参数，布局只是特例。`SignedDistance` 与 shader `SeamDistance` **逐项手抄一致**（改一处必须改两处，否则「玩法判定在 A、画面画在 B」）。**② 合成器**（`CinemachineSeamCompositor`）：双整屏 RT（LDR `RenderTextureFormat.Default` —— 每路相机 tonemap 已写进 RT，用 HDR 会让 UI 采样后再变换导致发灰过曝；`RenderTextureReadWrite.Default` 跟随项目色彩空间）+ 合成后端抽象 `ISeamCompositeBackend`，当前实现 `CanvasSeamCompositeBackend`（`ScreenSpaceOverlay` Canvas + 铺满 `RawImage` + `new Material(shader)`）。**选 Overlay Canvas 而不是 `OnRenderImage`/RendererFeature 的原因**：框架 `package.json` 零渲染管线依赖、全包此前零 `.shader`，不能用「必须 URP」绑架使用方；Overlay Canvas 是唯一 Built-in/URP 通吃且不改使用方 Renderer 资产的路。默认 `sortingOrder = -100`（压在 HUD 之下），不加 `GraphicRaycaster`（避免吃 UI 输入）。**③ shader**（`Resources/HYC/SeamComposite.shader`，全包第一个 shader）：有符号距离 + 抛物线曲率 + hash 抖动 + 缝隙带 + `Push`/`Crossfade`，`UnityCG.cginc` + `vert_img`（Built-in/URP 都能编，不用 URP 的 `Blit.hlsl`）；**放 Resources 是因为合成材质运行期 `new` 出来、没有序列化引用，只靠 `Shader.Find` 打包必被剥离（Editor 正常、Build 黑屏）**；RT 采样按 `SystemInfo.graphicsUVStartsAtTop` 补 Y 翻转（已实证：SRP core 14.0.11 `LensFlareCommonSRP.cs` 同样用法），接缝数学仍用视口左下原点。**④ 双档 `RenderMode`（不破坏 57 号已发布 API）**：`enum ViewRenderMode { Viewport, Composite }`，默认 `Viewport` ⇒ 老工程行为一字不变；`SetLayout` 在 Composite 下转 `SeamState`，新增 `SetSeam`；**`Quad`/`PiP` 是半平面表达不了的四宫格/小窗，强制回落 `rect` 路径**。`RenderMode` **只有 getter**（两种模式相机 aspect 不同，切了必跳变），降档走单向 `DowngradeToViewport()`。**⑤ 取景协调**（`CinemachineSeamFraming`）：Composite 下相机渲整屏再裁 ⇒ 角色会停在屏幕正中（也就是接缝上），必须按「角色应落在自己那半中心」反算瞄准偏移 `dist * tan(vfov/2) * aspect * 0.5 * bias`，给每台相机一个运行时瞄准锚点；`Mode = None` 时完全不动 rig。**⑥ 玩法查询**（`CinemachineSeamTracker`）：`IsWorldPointOnSideA` / `SignedDistanceOnScreen`（目标在相机背后返回 `NaN`）+ 跨缝事件 `SideChanged`；`CommitSeam` 做 epsilon 比较，避免 FollowPlayers 每帧刷事件。**⑦ 双世界**（`CinemachineDualWorld`）：同一物理空间两套美术 = 相机各带不同 `cullingMask`（共享 + 自己侧，并剔掉对侧）；层默认名 `HYC.WorldA/B/Shared` + Inspector 覆盖 + 都拿不到就 LogError（框架**不改** `TagManager.asset`）。**⚠️ 关键坑：`LayerMask.NameToLayer` 对不存在的层返回 -1，而 `1 << -1` 在 C# 不报错（位移量按低 5 位掩码）⇒ 等价 `1 << 31` = 第 31 层**，层名打错一个字会悄悄把第 31 层渲进来，故 `TryResolveMask` 一律先判 `layer >= 0`。**⑧ 合并时间轴**（`CinemachineSeamMerge`）：不新造相机系统 —— 切机位交给 `CinemachineBrain.DefaultBlend`（`CinemachineBlendDefinition(Styles,float)` 已实证），接缝 `Push`/`Crossfade`/`Feather` 各跑同一条曲线，正反双向 + `Completed` 事件。**⑨ 跨缝穿越**（`CinemachineSeamCrossing`）：跨缝物体独立层 → 第三台相机（透明底）→ 合成 shader 在 `|s| < width` 带内**按 alpha** 覆盖；位姿挂 `Camera.onPreCull` 同步（`LateUpdate` 追会晚一帧，运动时接缝两侧有视差抖动）；启动时把该层从主相机 `cullingMask` 剔掉防重影、停止时还原。**调研依据**（58 号 §零，按证据强度分档）：接缝可动可转可加宽 = 评测一致；「同物理两套美术 + 部分物体两侧功能不同」= GDC 2026 关卡设计师 Hannes Gille 演讲明述；「跨世界 portal 原型因成本砍到只留终章」= 同演讲；「全部渲两遍、不能靠镜头作弊」= 80.lv 技术访谈原话；Hazelight 未公开引擎层实现（旁证：Marvel Rivals 团队 GDC 2025 称受 It Takes Two 启发后走 UE 本地双人分屏）。**⑩ 游戏层门面**（`CinemachineDualView`）：把上面九件事收成四个动词 —— `Separate(SplitStyle.Vertical|Horizontal|Diagonal|FollowPlayers|FollowTarget, 时长)`、`Combine(时长, keepSide, releaseComposite)`、`Tint(玩家编号, 颜色)` / `Tint(色A, 色B)` / `ClearTint()`、`Follow(transform)`；内部自动挂 `CinemachineViewSplitter` + `CinemachineSeamCompositor`，自己跑 `Push`/角度补间与 `SeparatedChanged` 回调；**单侧染色**由 shader 新增 `_TintA`/`_TintB` 承担（alpha = 强度，按接缝权重分别叠加），染色绑的是**玩家编号**而不是屏幕左右，所以横切/竖切/斜切/跟着角色切，变色的永远是那个人那一侧。**边界**：合成不做渲染管线选型、不做输入配对、不做双听者混音（§6.2 只留接口）。计数：文件 311→319、类型 525→542（新增 `SeamState`/`SeamSource`/`SeamPresets`/`SeamPass`/`ISeamCompositeBackend`/`CanvasSeamCompositeBackend`/`CinemachineSeamCompositor`/`SeamFramingMode`/`CinemachineSeamFraming`/`CinemachineSeamTracker`/`CinemachineDualWorld`/`MergeProfile`/`CinemachineSeamMerge`/`CinemachineSeamCrossing`/`ViewRenderMode`）。⚠️ **尚未进 Unity 编译验证**。

- **Cinemachine 接缝合成：动态分割（加权比例 + 取景跟随实时接缝，`CinemachineSeamState` / `CinemachineSeamCompositor` / `CinemachineSeamFraming` / `CinemachineDualView`）**：补上「跟着人切」缺的第二维与第三维。**① 加权分割**：`FollowPlayers` 原先把接缝写死在两人投影的**中点**（垂直平分线），两侧永远对半；现改为按 `SplitWeight`（0..1，默认 0.5）在两人之间取点 —— 0.5 仍是垂直平分线，偏离即「一大一小」。角度本来就跟两人连线走（一左一右是竖线、一上一下是横线、斜站是斜线，带 150°/s 转速上限与死区），于是「两人一起挤到屏幕左边 → 接缝跟过去 → 左边那半自然变窄」这个动态占比是**自然涌现**的，不需要额外的曲线驱动。**② 最小占比兜底**：新增 `SeamState.ClampShare(minShare)`（默认 0.15）—— 两人贴到一起时接缝会滑到屏幕边把一侧压成零宽，那半屏彻底没有人，玩家会以为死机；`ClampShare` 把接缝沿法向推回来，保证两侧都不低于下限。**③ 取景必须跟着接缝走**（这是原实现的真 bug）：`CinemachineSeamFraming` 的偏置原写死「半屏宽度 × 0.5」，接缝一旦被加权推偏或上下/斜切，角色就被推出框。现改为按**实时接缝**反算 —— `GetNormalSpan` 给出屏幕四角在法向上的投影范围（以接缝为原点），叠加 `NormalOffset`（接缝相对屏幕中心的偏移）后反解出「自己那半的中心」，**两个坑都踩过并写进 58 号 §4.3**：偏移必须以屏幕中心为原点（少加 `NormalOffset` 只在接缝偏置时才现形，对半切完全正常，极易漏测）、偏移方向必须沿**法线**而不是相机 `right`（否则上下切全错）。接缝不穿屏（合并/单屏）时偏移归零，角色自然回到画面正中，不复用旧的死值。**④ 门面暴露**：`CinemachineDualView` 新增 `SplitWeight` / `MinShare` / `SideAShare`（实时占比，可直接驱动 UI/音效）/ `AutoFraming`（默认开，关掉则完全不动 rig 的 Follow/LookAt）与 `Framing`，并在 `Separate` 时自动接管取景、`Combine(..., releaseComposite: true)` 降档回 `rect` 路径时主动交还（rect 模式相机自带半屏画幅，接管反而错）。**⑤ 已知闭环**：接缝由相机 A 的投影算出、相机 A 又按接缝取景，二者互为因果；靠 `SplitWeight` 的收缩系数（1/3）+ 死区 + 转速上限收敛，若要绝对稳定给 `SetFollowTargets` 传一台只算投影不渲染的参考相机即可拆开（58 号坑 22）。计数不变（无新类型）。⚠️ **尚未进 Unity 编译验证**。

- **Cinemachine 双变体：A 相机看箱子、B 相机看蘑菇（`Runtime/Cinemachine/CinemachineDualVariant.cs` + 58 号 §4.8）**：`CinemachineDualWorld` 早就有「同物理两套美术」的分层能力，但缺一个把它用起来的组件 —— 两套视觉体的层要么手工设、要么到处 `SetLayerRecursively`，漏一个子物体就会出现「一个箱子上半是箱子下半是蘑菇」。新增 `CinemachineDualVariant`（挂逻辑根）：Inspector 填两个视觉体 + 两侧层名，`Apply()` 递归设层；层名解析失败**报错而不是静默留在默认层**（静默的后果是两台相机同时看到两份美术、叠在一起）；变体子树里有碰撞体时告警（重复物理）；可选 `m_FollowTarget` 供外部视觉体每帧跟随（已是子物体则自动跳过）；`SetSideVisible` 做逐侧开关；公开静态 `SetLayerRecursively` 供「临时让这物体两边一样」把子树挪回共享层。**核心结论写进文档**：切换点由**接缝位置**决定而不是由物体决定 —— 合成是屏幕空间逐像素择一，物体跨在接缝上就是左半 A 变体 / 右半 B 变体，飞到哪边看到哪边，所以「香蕉飞到右屏变成回旋镖」「椰子落到半屏变保龄球」**零代码、零交叉检测**；随之而来的三个后果也写明：① 半拉切换是特性不是 bug（要利落就加 `GapWidth` 或闪光遮住）② 两台相机取景不同会让跨缝物体的两半轮廓错开，要严丝合缝就交给 `CinemachineSeamCrossing` 重投影带 ③ 逻辑体唯一、碰撞体只在逻辑根、玩法代码不引用变体、一份 Animator 驱动两套 `SkinnedMeshRenderer`（`bones` 指同一套骨骼）。**并钉死一个顺序坑**：`DualWorld.Apply()` 是整体重写 cullingMask，在 `Crossing.StartCrossing()` 之后调它会把跨缝层的剔除冲掉 → 出现重影；约定 `DualWorld` 先配完、`Crossing` 最后启动。文档另给了三条实现路径对比（分层双体 / `onPreCull` 换资源 / CommandBuffer 手绘）与「不需要两套完整世界，只有需要变体的物体才做两份」的边界。计数：文件 319→320、类型 542→543（新增 `CinemachineDualVariant`）。⚠️ **尚未进 Unity 编译验证**。

- **Cinemachine 镜像相机 + 「两种分屏不是一回事」的边界（`Runtime/Cinemachine/CinemachineDualMirror.cs` + 58 号 §4.9）**：把「完全分离的两个场景」与「同场景视觉分叉」这两条路钉死，因为选错的代价是 2 倍像素、且**不可回退**。**边界结论**：① 完全分离 = 只用 `CinemachineViewSplitter`（默认 `Viewport`/`Camera.rect`，每帧 1× 像素，两台相机各跟各的玩家、各渲自己那半屏，A 走 A 变、B 纹丝不动）+ `DualWorld` 分层控制两侧各看哪套内容；② 同场景视觉分叉 = `CinemachineDualView`（`Composite`，2× 像素）。**判断标准一句话：两半需不需要拼成一张连续画面。** 文档写清了 ② 为什么不能用 `rect` —— rect 下相机宽高比是半屏，同垂直 FOV 下水平视野被压窄（16:9 全屏 hFOV≈91°，半屏只剩≈54°），两半根本不是同一张图切开的，接缝必然错位。**新增 `CinemachineDualMirror`**：② 的前提是两台相机看同一张图，手摆两台相机一有相机运动立刻崩，故用组件保证 —— 每帧复制位姿 / FOV / 正交尺寸 / 近远裁剪面，**唯独不碰 `targetTexture`/`rect`/`cullingMask`/`depth`**（那几项正是让两台相机不同的东西），也不复制 `aspect`（合成下两台都是整屏本来一致，复制反而在过渡帧把半屏比带过去）；同步点挂 `Camera.onPreCull` 而非 `LateUpdate`（Cinemachine 在 LateUpdate 摆完真相机、执行顺序不确定，只有出图前同步才当帧一致）；镜像目标上若还挂着 `CinemachineBrain` 会告警一次（位姿已被接管，Brain 白算且可能与其他系统差一帧）。**① 的四个生产级坑也写进文档**：灯光互相照亮（层分灯，Built-in 下 `Light.cullingMask` 与相机 cullingMask 联动、URP 需走 Rendering Layers 待实测）、Fog/Ambient 是全局 `RenderSettings` 两场景无法各自不同（天空盒可以，因为 `clearFlags` 是 per-camera）、单 `AudioListener` 导致另一侧无声（框架不管，需自行声道分配）、两套实时阴影共用一份 shadowmap 预算。另明确 **① 不要挂 `CinemachineDualView`**：它的装配引导会调 `SetSeam`，而 `SetSeam` 把 `RenderMode` 切成 `Composite` 且 `DowngradeToViewport` 是单向的（切的时候画面还会跳）。计数：文件 320→321、类型 543→544（新增 `CinemachineDualMirror`）。⚠️ **尚未进 Unity 编译验证**。

- **文档：59 号《Cinemachine 分屏与双世界 · 使用指南》（`Documentation~/59-Cinemachine分屏与双世界-使用指南.md`，438 行）**：此前分屏只有「设计文档」（58 号，1285 行，含调研与决策）与 57 号的一小节，**没有面向使用者的用法文档**。补齐：① **30 秒选型表**（两块地图不相干 → `ViewSplitter` 1× 像素；同场景两侧不同 / 任意斜切 → `DualView` 2× 像素）② 两条路各自的**装配层级图 + 检查清单**（机位与 `Camera` 平级、镜像侧关 Brain、`AudioListener` 唯一）③ **API 速查**（`CinemachineDualView` / `ViewSplitter` / `SeamState` + `SeamCompositor` / `DualVariant` + `DualMirror` + `DualWorld` + `SeamCrossing` / `SeamTracker` / `SeamMerge`）④ **七个常见需求的可复制片段**（Boss 关分屏染色、压比例、斜切弯曲留缝、香蕉变回旋镖、切机位、每半屏 HUD、降档省像素）⑤ 11 条用户层坑 + 验收清单 + 与两个样例场景的对照。同步：`Documentation~/README.md` 导航加 59、篇数 39→40、顺手修正两处过期数字（示例五块→七块、索引 310/521→321/544）；`200-游戏接入清单` 的相机行改指向 59 作入口；57/58 头部互相指路（57 只讲装配、58 只讲原理）。

- **Cinemachine 多 rig 必须分流输出通道（`CinemachineViewSplitter` 自动分配 `OutputChannel`）**：CM 3 的 `CinemachineBrain` **不是**「只看自己层级的机位」—— 它从 `CameraUpdateManager` 的**全局**机位表里挑优先级最高的那台，唯一的过滤是 `IsValidChannel`（`vcam.OutputChannel & brain.ChannelMask`）。于是两份 rig 各带 Brain、又都用默认通道时，两个 Brain 会挑到**同一台机位**，表现为「两半画面内容一模一样」，而且**不报任何错**（比报错难查得多）。`CinemachineViewSplitter.Register` 现在按登记顺序自动分配：第 1 份 `Default`、第 2 份起 `Channel01/02…`（上限 9 份），把该 rig 的全部机位 `OutputChannel` 与它 Brain 的 `ChannelMask` 一起收窄；新增 `ManageOutputChannels` 可关（宿主自己管通道时用）。这也是样例 ① 能真正看到「两半内容不同」的前提。58 号坑清单补 30。⚠️ **尚未进 Unity 编译验证**。

- **Cinemachine 双屏样例改用 CM 机位 + 修两处「切进合成就黑屏」（`Samples~/HYCSimple/Cinemachine/` + `CinemachineSeamCompositor` / `CinemachineViewSplitter`）**：两个样例原先用「普通 Camera + 自己的跟随脚本」，与框架推荐结构不一致。现改为**机位一律是 `CinemachineCamera`**：① 每侧一台跟随机位（`CinemachineFollow` + `CinemachineRotationComposer`，`Follow`/`LookAt` 由 `CinemachineRigBinder.SetTargets` 下发）；② 一台固定机位（不挂 Body/Aim，CM 直接拿机位的 Transform 当画面位姿）。底层 `Camera` 只挂 `CinemachineBrain` 负责出图，`DemoFollow` 删除。**层级铁律**：机位与 `Camera` 必须**平级** —— 机位做 Camera 的子物体时，Brain 写回 Camera 的位姿会经父子关系反喂给机位，跟随机位收敛发飘、**固定机位原地不动**（每帧读到自己在哪就写回自己在哪）。另记两条 CM 细节：`PrioritySettings.Enabled` 默认 false（只写 `Value` 的机位被当优先级 0，`Priority = int` 赋值才会打开）；机位必须在 `CinemachineRigBinder` 之前建（binder 在 `Awake` 一次性扫描缓存，晚建的机位它看不见，`Cameras` 为空 ⇒ `FovPolicy` 补偿也不生效）。**顺带修掉两个会导致黑屏的真缺陷**（都是「两档 `RenderMode` 切换有状态、进合成要重新武装」这一族）：① `Camera.rect` 路径会把没进槽位的相机 `enabled = false`，切进合成后没人再打开 ⇒ **另一半永远黑**；`ApplyCameraTargets` 现在强制 `enabled = true`。② 切去 `Quad`/画中画/同屏时 `Suspend()` 了合成器，切回来时 `SetTargets` 对同一对 rig 幂等早退、不会自动恢复 ⇒ **整屏黑**；`TryBindComposite` 现在显式 `Resume()`。58 号坑清单补 26–29。⚠️ **尚未进 Unity 编译验证**。

- **Cinemachine 双屏样例：两个打开即 Play 的场景（`Samples~/HYCSimple/Cinemachine/` + `SetLayers` + `NormalOffset` 符号修正）**：把前两轮的能力变成**能看见的东西**。样例刻意不依赖任何外部美术、不改 Tags and Layers —— 全部用内置 Cube/Sphere/Plane 在 `Awake` 里搭（`DemoFactory` 统一上色，**克隆 primitive 自带材质**再写 `_BaseColor`/`_Color`，所以 Standard 与 URP 通吃，不 hardcode 管线材质名），层用**无名层 28/29**。**① `Scenes/SeparateWorldsDemo.unity`（完全分离）**：两个世界在 X 轴相距 200 m，各一台相机跟进自己那半屏的方块，走 `Camera.rect`（1× 像素）；拖 `World A/Player` 时左半屏跟着走、右半屏纹丝不动 —— 这就是「A 屏场景变、B 屏不变」的最小可验证形态；面板切 `ViewLayout.Vertical/Horizontal/Single`。**② `Scenes/DualStyleSplitDemo.unity`（同场景视觉分叉）**：一份场景（地面/背景墙/柱子都在共享层）+ 5 组「同位置 A 是 Cube、B 是 Sphere」的变体 + 两个可拖玩家，走 `Composite`；`AutoFraming = false`（固定机位，否则被取景偏移推开）+ `CinemachineDualMirror` 保证两台相机看同一张图；面板覆盖竖/横/斜/跟两人四种切法、A 侧占比 30%/50%/70%（固定接缝时用 `GetNormalSpan` 反算接缝位置，跟随模式下改 `SplitWeight`）、单侧染色/清染色。**顺带修两处真问题**：① `CinemachineDualVariant` 原先只按**层名**解析层，而 `LayerMask.NameToLayer` 对无名层返回 `-1` ⇒ 新增 `SetLayers(层号A, 层号B)`（层号非负时跳过名字解析，仍优先推荐命名层，因为 `CinemachineDualWorld` 也按层名配 mask），错误信息里也点明这条出口；② `SeamState.NormalOffset()` 里 `Push` 的符号写反了（`SignedDistance` 是 `s = dot(p-P,n) + Push` ⇒ 等值线在 `dot(P,n) - Push`），表现为「合并补间期间跨屏占比与取景偏移反向偏一个 `Push`」，而 `Push = 0` 时完全看不出来 —— 与 58 号坑 20 同属「只有接缝被动过才现形」家族，已修并写进坑清单 24/25。另补 `HYCSimple.asmdef` 的 `Unity.Cinemachine` 引用（样例触碰的框架类型成员签名里带 `CinemachineCamera`，asmdef 引用不传递，缺了可能 CS0012）。样例 README 新增「Cinemachine 双屏样例」整节：两个场景怎么跑、拖什么、按钮对应哪个 API、两条路的分界线表、两个坑。⚠️ **尚未进 Unity 编译验证**（含手写 `.unity` YAML 是否被 2022.3 接受）。

- **场景内容物模板层：场景内容类型定义 → 生成标记组件（`Runtime/SceneContent/` +5 文件、`Editor/SceneContent/` +4 文件 + 14 号文档重写 §二/§三/§四/§五）**：此前的场景内容只有「手写 marker 组件 + 关卡根挂 `SceneContentAuthoring`」这条最小路径——mono 得自己写、GO 引用还会被 `JsonUtility` 序列化成 `instanceID`（跨会话不稳定）。本次把锁定的模板层补齐，形成「配模板 → 生成组件 → 挂点 → 前后端分别导出」的闭环。**类型定义资产**（`SceneContentTypeDef`）：**刻意不标 `[CfgAsset]`、不进配置数据编辑器**（它不是配置数据：无 ID/GUID、不参与发号与导出；配置创建器必走 `ConfigIdService.TryWriteId` 会被「该类型没有 ID/GUID 字段」拒绝）——入口是菜单 `HYC Framework/Scene Content/New Scene Content Type`（pri 73），资产落 `Assets/HYC/SceneContentTypes/`，编辑走 `[CustomEditor]` 自定义 Inspector（字段面板 + 关卡 prefab 扫描 + 反填字段 + 生成/校验/保存）。全套与配置模块零耦合（`LoadAllTypes` 按类型全工程扫，不依赖 `ConfigDataSettings.RootFolder`）。**字段模型**：`SceneContentFieldType`（Int/Float/Bool/String/Enum/GameObject）+ `isList` + 两侧独立的 `SceneContentFieldExport`（`SceneContentExportMode`：Direct/Text/HierarchyPath/AssetName/AssetPath/AssetAddressable/None）。**刻意不复用 `ConfigFieldExportMode`**：那边投影的是 Blob（BlobString/FixedString/Member 为定长布局服务），这里投影的是 JSON payload，语义不同；独立枚举也顺带避开了「改 Config 枚举要同步 6 处」的连带风险。**生成器**（`SceneContentTypeCodeGen`）：按定义吐 `Assets/HYC/Generated/SceneContent/<类名>.cs`（`MonoBehaviour + ISceneContentMarker + ISceneContentMarkerPayload`，含字段声明与按侧分支写 payload 的 `ToPayloadJson`）与 `SceneContentTypes.g.cs`（全类型 id 常量表 + `SceneContentTypeNames.Get`），命名空间 `{root}.scene`（`HYCSettings.SceneContentCodeNamespace` 派生，`GeneratedPaths.SceneContent` 收口落点）；生成前做全量校验——类名/字段名合法且不撞 MonoBehaviour 成员与生成方法体局部名（`w`/`i`/`levelRoot`/`side`）、id 不撞车、枚举定义存在、导出方式与字段类型相容（GameObject 只能走路径族），非法组合在生成前拦住而不是吐一份编译不过的码。**内容类型 id**：`SceneContentTypeId.Compute` = 类名 UTF8 的 FNV-1a 32 位哈希（与属性系统 `AttributeKey::Hash` 同族）——设计期常量集合，不走发号服、跨机稳定；改类名 = 换 id，已导出 blob 需重导。**GO 引用的稳定表示**：新增 `SceneContentRefPath`（`Gate/Door#1` 相对关卡根层级路径，同级重名才带下标，`GetPath`/`Resolve` 互逆）+ `SceneContentJsonWriter`（生成代码逐字段拼 JSON：逗号/转义/`InvariantCulture` 全自动）；`AssetPath`/`AssetAddressable` 靠运行期静态委托 + Editor 侧 `[InitializeOnLoad]` 注入解析器（`SceneContentRefProviders`）——生成代码在运行时程序集，不能直接调 `AssetDatabase`。**payload 契约**：`ISceneContentMarkerPayload.ToPayloadJson(levelRoot, side)`，`SceneContentAuthoring.GetMarkerEntries(side)` 优先走它、未实现才退回 `JsonUtility`（文档明确「退回时只能放标量」）。**前后端两侧**：`SceneContentSide` + `SceneContentLoader.Load(levelId, spawner, side = Client)`（默认参数不破坏既有调用）+ 导出器 `ExportSide` 双写 `StreamingAssets/SceneContent/<levelId>.blob` 与 `…/server/<levelId>.blob`（`SceneContentAuthoring.exportServer` 可关），`Collect(authoring, side)` 按侧投影。**顺带修正**：`SceneContentResolvers.TryResolve` 原「未注册就报错」改为「自定义解析器 → 内置兜底 `SceneContentMarkerResolver`（读 prefab 上标记组件自己的 id）」，挂了生成组件即等于注册；`SceneContentWindow` 换目标/点列表时未 `DestroyImmediate` 旧 `UnityEditor.Editor` 造成实例泄漏，已补释放；窗口顶部加「生成全部类型代码 / 导出全部 Blob」常驻按钮。**另修数据编辑器一处菜单文案 bug**：`ConfigDataTree` 的占位项原写「（没有可导出 / 可生成的内容）」，半角 `/` 被 `GenericMenu` 当子菜单分隔符，渲染成主项「（没有可导出」+ 子菜单「可生成的内容）」——改为「（没有可导出或可生成的内容）」并加注释警示。**索引同步**：顺带补上 `Runtime/Cinemachine/`（1→3）与 `Editor/Cinemachine/`（3→4）两处此前漏登记的分组，否则分组和与总数不符。计数：Runtime/SceneContent 5→10、Editor/SceneContent 8→12。

- **依赖底座：`com.unity.inputsystem` 1.7.0 → 1.14.0（引入 Cinemachine 后的必须抬升）**：CM 3.1.5 的 `CinemachineInputAxisController` 在 `CINEMACHINE_UNITY_INPUTSYSTEM`（inputsystem ≥1.0.0 即定义）守卫下使用了 `InputAction.activeValueType`——该成员 **Input System 1.8 才加入**（1.7.0 源码实证无此成员，1.14.0 `Actions/InputAction.cs:636` 实证有），宿主停留在 1.7.0 时包编译直接 CS1061×3（CM 3.1.3+ 引入该用法但未抬高自身依赖声明，CM 3.1.2 实证尚未使用）。框架底座抬到 **1.14.0**：Unity 2022.3 实证在跑（TD 工程 2022.3.62f3 + 1.14.0）、成员在盘可查、地板低于 1.17（对宿主升级压力更小）。宿主 manifest 里的旧 `1.7.0` 是最低请求，Unity 解析取所有请求的最高版本 ⇒ 引入本包后自动升到 1.14.0，无需改宿主。

- **同步层 P1：帧同步（Lockstep）ECS 底层落地（`Runtime/Sync/` 11 个 .cs + 61 号文档 + 索引/README/CHANGELOG）**：`ITransport` 传输抽象（Send 用 `ReadOnlySpan<byte>` 零拷贝、收包事件参数因 ref struct 不能作泛型实参退为 `byte[]`）+ `LoopbackTransport` 同进程回环（`CreatePair` 双端联调 / `CreateSolo` 单人确定性录制）；帧同步三件套——`LockstepDriver`（A0 组，泵传输→远端输入入汇→位掩码齐帧判定→`SyncTickSingleton.CurrentTick/AdvancedCount` 推进→输入历史 64 tick 窗口回收）、`LockstepInputSystem<TInput>`（泛型输入汇：`SampleLocal` 虚方法采本地、本地入库+二进制发远端、`NativeHashMap<int2,TInput>` 双端输入库、`PruneBefore` 回收）、`LockstepLogicSystem`（`OnUpdate` 封闭为闸门：仅 `AdvancedCount` 变化才触发 `Step(tick)`，逻辑与渲染帧率解耦、两端同 tick 同序；`TryGetInput<TInput>` 按玩家取本 tick 输入）；确定性工具 `SyncRandom`（splitmix64 纯整数位运算 + `ForTick(tick,seed)`，禁 `UnityEngine.Random`）；二进制 `BlitIO`（blittable memcpy 读写，unsafe 收敛框架内）；装配入口 `SyncBootstrap.Install`（建 Role/Tick/PlayerTable 三单例、Driver `AddSystemToUpdateList` 入 A0、注册已存在输入汇、**校验游戏侧组特性**）。固定步长复用框架既有 `FixedRateCatchUpManager`，不另造时钟。**关键约束（源码实证）**：Entities ILPP 用 Cecil 直读类型特性（`StaticTypeRegistryPostProcessor.InjectGetSystemAttributes` 读 `sysDef.CustomAttributes`，抽象基类与开放泛型不进 systemList）⇒ **游戏侧具体系统类必须自带 `[UpdateInGroup]`/`[UpdateBefore(typeof(LockstepDriver))]`**（泛型基类特性不继承），缺失症状=输入推进降半速/逻辑脱离固定步长，Install 期 LogError 兜底。P2/P3 路线（快照重连/观战、状态同步 Authority-Replica-插值）写入 61 号文档。计数：文件 274→285、类型 464→482（接入无第三方网络依赖，真实传输由宿主实现 `ITransport`）。**同周期修正**：`LoopbackTransport.PeerCount` 原为硬编码 `=> 2`，`CreateSolo` 复用同一类 ⇒ 单人模式 `PlayerCount=2`、位掩码永远凑不齐、Driver 死等——改为构造期注入（pair=2 / solo=1），且 `CreateSolo` 收口为无参、固定 0 号玩家（齐帧掩码按连续低位编号，非 0 号 solo 同样凑不齐；多玩家回放输入注入属 P2）；`CreatePair` 两端必须各装一个 World，单 World 只装一端同样不推进（61 号文档坑 7 已补掩码陷阱说明）。**编译修正（Unity 实编译反馈）**：`BlitIO.cs` 缺 `using System;` ⇒ `Span<>`/`ReadOnlySpan<>` 报 **CS0246**（同目录 `ITransport.cs` 有该 using 故未报），补 using 解决；两个基类的 `OnUpdate` 原写 `sealed override`，Entities 源生成器把方法改名成 `__OnUpdate_<hash>` 后触发 **CS0238「cannot be sealed because it is not an override」**，去掉 `sealed` 保留 `override`（`OnCreate` 不受影响，源生成器不重命名它）；「游戏侧子类禁止 override OnUpdate」写入 61 号文档坑 8。另 `BlitWriter.Write` 对栈上局部变量写 `fixed (T* source = &local)`，报 **CS0213**（局部变量本身即 fixed expression，不能再 fixed 取址），改为在已 `unsafe` 的方法内直接 `&local`。
- **同步层 P1 补充：`SyncSessionSystem` 链路监控（`Runtime/Sync/SyncSessionSystem.cs`，A0 组 `[UpdateAfter(LockstepDriver)]`，随 `SyncBootstrap.Install` 自动创建入组）**：轮询传输 `ITransport.IsConnected`，**仅边沿触发**实例事件 `LinkLost`（已连→断）/ `LinkRestored`（已断→连），供宿主弹断线 UI / 回主菜单（P1 无重建动作，重链快照追赶属 P2）。**首观测只记基线**——初始即连通/断开均不触发，杜绝开局误报「恢复」。事件为**实例**事件（经 `GetExistingSystemManaged<SyncSessionSystem>()` 订阅，宿主退局时退订）——静态事件会跨 World 泄漏重复触发，刻意不用；配套 `LockstepDriver.IsConnected` 公开属性（未绑定视同断链）。计数：文件 285→286、类型 482→483。
- **生成代码统一收口到 `Assets/HYC/Generated/`（`Editor/GeneratedPaths.cs` + `Editor/GeneratedFolderMigration.cs` + 6 个生成器/向导/设置窗口改动 + 7 处文档 + MenuLayout + CHANGELOG）**：此前生成代码散落 5 个目录（配置 `Assets/GeneratedConfigs`、UI `Assets/GeneratedUI`、属性 `Assets/HYC/Generated/Attributes`、天赋 `Assets/Talent/Generated`、BT 节点 `Assets/BTTrees/Nodes`），宿主工程里四处找生成物。现统一收口为 `Assets/HYC/Generated/{Config, UI, Attr, Talent, BT/Nodes}`。**单一真源 `GeneratedPaths`**（Editor 根目录静态类）：总根 + 5 个模块子路径常量，`HYCSettings` 的两个默认值、`UILayerCodeGen.OutputDir`、Attr/Talent 两个向导默认目录、`BTNodeCreatorWindow` 全部改为引用它——挪总根只改一处。**命名空间体系补齐**：Attr/Talent 原先在向导里硬编码 `HYC.Framework.Attr.Generated` / `HYC.Framework.Talent.Generated`（不走 root，是 root 机制的两个缺口），现由 `HYCSettings.AttrCodeNamespace` / `TalentCodeNamespace` 派生 `{root}.Attr` / `{root}.Talent`（静态属性不能做 ScriptableWizard 字段初始值，改在 `Show()` 里填 + `OnWizardUpdate` 兜底，与 catalog 的域重载兜底同模式）；HYC Settings → CodeGen 预览补 UI/Attr/Talent 三行，覆盖全部生成产物命名空间。**存量迁移工具**（`GeneratedFolderMigration`，菜单 `HYC Framework/Config/Migrate Generated Code`，pri 8，仅检测到旧目录残留时可用；设置窗口「生成目录」行下也有引导按钮）：逐文件搬迁（`.meta` 一起走、GUID 不变）、目标已存在时内容相同去重 / 内容不同记冲突**不覆盖**（BT 自定义节点是半手写文件，禁静默覆盖）、搬空后删旧目录树、同步更新仍指向旧默认的 `OutputDir`/`EditorDir` 设置值；只处理框架旧默认目录，用户自定义输出目录不在迁移范围。**明确不动**：二进制 Blob（ConfigBlob/BTBlob/Localization）落 StreamingAssets 是运行期加载契约，不属于代码收口范围。**存量安全**：HYCSettings 是序列化 SO，老工程里已存的旧 `OutputDir` 值优先于新默认——不迁移就仍落旧目录，不会新旧齐飞双定义。计数：文件 272→274、类型 462→464；文档同步 12（OutputDir/EditorDir 表）、02（枚举/UI 路径）、11（门面路径）、31（UILayer.g.cs）、53（天赋默认目录/ns）、54（3 处路径+ns）、91（CodeGen 组描述）、100（索引两行+计数）、Samples Attr AI-NOTES/GameAttrKey 注释；`ConfigTemplateCodeGen.LegacyOutputDir` 保留为迁移工具的旧目录常量。

- **Cinemachine 相机装配（`Runtime/Cinemachine/`（1）+ `Editor/Cinemachine/`（3）+ 文档 `57-Cinemachine相机装配`，依赖 `com.unity.cinemachine` 3.1.5）**：把「虚拟相机 rig」做成一键生成 + 窗口调配的完整链路。**依赖接入**：`package.json` dependencies 加 `com.unity.cinemachine: 3.1.5`（锁 3.1.5 实证版本，避开 3.1.5↔3.1.7 的 API 漂移；CM 自身依赖 `com.unity.splines` 与 `com.unity.modules.imgui` 随传递安装，无需手工加；CM 3.1.x 最低 Unity 2022.3 与框架环境相符），Runtime / Editor 两个 asmdef 的 references 各加 `Unity.Cinemachine`（Editor 侧只用 CM 运行时类型，不引 `Unity.Cinemachine.Editor`）。**新建 rig**（`HYC Framework/Cinemachine/New Rig`，pri 81）：在**预览场景**（`EditorSceneManager.NewPreviewScene`，不弄脏使用方当前打开的场景）里搭「Camera（MainCamera tag）+ CinemachineBrain（DefaultBlend EaseInOut 0.5s）+ RigTarget 占位 + 默认四机位」后 `SaveAsPrefabAsset` 落盘，finally 里销毁并 `ClosePreviewScene`；默认机位 FreeLook(OrbitalFollow+RotationComposer) / ThirdPerson(ThirdPersonFollow+RotationComposer) / Framed(PositionComposer+RotationComposer) / PanTilt，优先级 20/10/5/0、FOV 50/40/45/60，全部指向 RigTarget。**Rig Editor 窗口**（`HYC Framework/Cinemachine/Rig Editor`，pri 80，`CinemachineRigWindow`）：`PrefabUtility.LoadPrefabContents` 直开 rig prefab 内容编辑——左栏机位列表（+ /复制/删除/↑↓），右栏「名称 → 类型 Type 下拉（EnumPopup）→ 公共参数（Follow/LookAt/Priority/FOV/Near/Far）→ 类型配方参数 → 折叠「更多 More」全部管线(Body/Aim/Noise)+扩展组件并可 + 添加/移除」三级递进；**参数一律用 `SerializedObject` + `PropertyField` 渲染 CM 组件自身序列化字段（跳 `m_Script`），CM 升级新增参数自动出现在窗口里，框架零维护**——这是与「自建平行 schema + 运行期打 blob 动态组装 profile」方案的根本分歧：blob 是给 ECS 消费的 blittable 行数据，CM 是 GameObject/组件系统，prefab+Addressables 就是 Unity 原生的「现组装」。**机位类型配方表**（`CinemachineRigKind.cs`，internal）：5 种类型 → CM 3.1 非 deprecated 组件配方；`CmComponentCatalog` 维护管线 11 项 / 扩展 14 项目录，**按类型名经 `typeof(CinemachineCamera).Assembly.GetType("Unity.Cinemachine."+name, false)` 解析**——CM 版本升级只改清单、窗口与工厂逻辑零改动，类型缺失时优雅跳过并告警。**切类型同 Stage 清理**（`ApplyKind`）：CM 管线每个 Stage 只取首个组件，补配方组件后把同 `CinemachineComponentBase.Stage` 的旧组件 `Undo.DestroyObjectImmediate` 移除，否则「切换了类型却没变化」。**运行期**（`CinemachineRigBinder`，Runtime 唯一 public 新类型）：挂 rig 根节点，宿主 Addressables 实例化后指派 `FollowTarget`/`LookAtTarget`，`Awake` 用 `GetComponentsInChildren<CinemachineVirtualCameraBase>(true)` 统一下发（含未激活机位）；双目标留空 = 不改写（保留编辑期 RigTarget 占位，适合固定机位 rig）。**防丢与防泄漏**：窗口关闭/切 rig 时有未存改动自动 `SaveAsPrefabAsset`；域重载导致 AssetDatabase 不可用时 try/catch 只告警不抛出，保证 `UnloadPrefabContents` 仍执行（否则预览场景泄漏）；组件移除走 `_pendingDestroy` 延后到 OnGUI 末尾执行（避免边遍历边销毁造成同帧控件集合错位，IMGUI 铁律）。**API 均经源码实证**：`Undo.AddComponent(GameObject, Type)`→Component（Timeline 1.8.6 `TimelineHelpers.cs` 实证）、`EditorSceneManager.NewPreviewScene()/ClosePreviewScene(Scene)`（2D Tilemap `GridSelection.cs` 实证）、`LensSettings.Default`/`Lens` 公共字段、`CinemachineBlendDefinition(Styles,float)`/`DefaultBlend` 公共字段、`PrioritySettings` 双向隐式转换（写即 Enabled=true）、`Follow`/`LookAt` 为基类抽象属性。菜单全英文通过闸门；无 where 约束、无 InitializeOnLoad，过 CS0080/CS0592 静态检查。计数：文件 268→272、类型 455→462；文档 35→36 篇；`MenuLayout.md` ①内容制作档补 Cinemachine 80–81（`Cinemachine(81)→Tools(100)` 差 19 恰为档间分隔线）；doc90 菜单表同步补全（该表原缺 13 行旧条目，一并按源码补齐至全量 35 项）；README/100 索引计数同步。

- **Cinemachine 运行期访问层（`Runtime/Cinemachine/` 1→3、`Editor/Cinemachine/` 3→4 + 57 号文档 §五/§六/§七）**：补上「prefab 生成之后，代码怎么拿相机、怎么切机位」这一层——此前 binder 只在 `Awake` 下发一次 Follow/LookAt，宿主 `InstantiateAsync` 之后再赋属性**不生效**（Awake 早跑完），且没有任何列机位/切机位入口。**① 门面扩充**（`CinemachineRigBinder`）：`Cameras`（惰性扫描缓存）/ `Active`（优先级最高且启用）/ `Get(RigKind|string)` + `TryGet` / `SwitchTo(RigKind|string|CinemachineCamera)` / `SetTargets` + `ApplyTargets` / `ActiveChanged` 事件 / `Rescan`；属性 setter 改为**赋值即下发**，`Awake` 仍兜底一次。**② 切换语义**：CM 3 没有「激活相机」API，活跃相机 = Priority 最高者；首次扫描快照各机位基础优先级，切换时目标抬到「基础最高 + 10」、其余复原基础值（反复切换不膨胀、原梯度不破坏），并明确 **Priority 归 binder 所有**（宿主手改会被下次切换复原）。**③ 机位类型标记**（`CinemachineRigCameraTag`，Runtime）：类型枚举 `RigKind` 从 Editor 下沉到 Runtime，每个机位节点带标记声明自己的类型——不靠节点名（可随意改）、也不靠组件配方反查（用户手工加减组件会误判）；窗口新建/切类型时自动写入，Save 时给缺标记的机位补上。**④ 生成式机位访问器**（`CinemachineRigAccessorCodeGen`）：保存/新建/打开 rig 时生成 `Assets/HYC/Generated/Cinemachine/{prefab 名}Cameras.g.cs`（落点 `GeneratedPaths.Cinemachine`、命名空间 `HYCSettings.CinemachineCodeNamespace` = `{root}.Cinemachine`），提供 `FreeLook(rig)` / `ToFreeLook(rig)` / `Count` / `Names`；内容未变不重写，不同目录同名 prefab 自动加目录名/短 GUID 区分，prefab 改名或删除后旧文件在下次生成时清理。计数：文件 307→310、类型 518→521。

- **Cinemachine 同屏 / 分屏一键切换（`Runtime/Cinemachine/CinemachineViewSplitter.cs` + 57 号文档 §5.5）**：多人同屏与分屏此前只能自己写 `Camera.rect`，且清单里没有任何「谁占屏幕哪块」的入口。新增 `CinemachineViewSplitter`（场景一份）：`Register(rig)` 登记实例化好的 rig → `SetLayout(ViewLayout)` 一键切 **Single / Vertical（左右）/ Horizontal（上下）/ Quad（2x2）/ PictureInPicture（满屏 + 右下小窗）**；`Focused` 决定同屏与画中画的主视角，`SetLayout(layout, rigA, rigB)` 可指定槽位顺序，`LayoutChanged` 供 HUD 与画质档挂钩。实现只写 `Camera` 的 `rect` / `depth` / `clearFlags` / `enabled`（超出槽位数的 rig 只关 `Camera.enabled`、不 `SetActive`，CM 状态不丢、切回无跳变；画中画小窗用 `Depth` 清屏不遮主画面），并可选独占 `AudioListener`（`ManageAudioListener`，消 Unity 多监听器告警）。**FOV 补偿** `FovPolicy`：`None` / `KeepHorizontal`（tan(v/2) 按「整屏宽高比 ÷ 视口宽高比」等比缩放）/ `Overscan`（只放大不缩小）；写的是各机位 `Lens.FieldOfView`——相机 FOV 每帧由 CM 按镜头回写，直接改 `Camera.fieldOfView` 会被覆盖；Quad 与画中画的每格宽高比与整屏一致，不产生补偿。**边界**：实例化/销毁、输入分路、每格 HUD、音频听谁、过场冲突全归宿主，框架只做视口调度。计数：文件 310→311、类型 521→525。

- **Excel 导入模式③：仅按主键对账配置（`ConfigExcelImporter.ExecuteConfigOnly`，导入窗口「Execute: Reconcile Configs by ID」按钮接线）**：「拖入 Excel → 生成/更新模板与配置」功能族三模式全部落地。模板零接触，只按主键 ID 对账配置行（C1 新增/C2 更新/C3 跳过/C4 孤儿，语义同模式②；无主键列时窗口校验直接拦下）。目标类已在域内（模板未变、无需重编译）→ 立即对账并删载荷；类还没编译出来（全新检出、生成代码从未编译过）→ 挂载荷等编译后由 `ConfigExcelPendingApplier` 对账。三模式执行按钮全部可用（孤儿删除开关仅模式①置灰）。

- **Excel 导入模式②：更新模板 + 对账配置（`ConfigExcelImporter.ExecuteUpdateTemplate` / `ReconcilePending`，导入窗口「Execute: Update Template + Configs」按钮接线）**：「拖入 Excel → 生成/更新模板与配置」功能族模式②落地。**模板合并**：按字段名把 Excel 草拟并进既有模板——存量字段原地更新（保序避免无谓重排引发重编译），Excel 新增的追加，Excel 没有的移除；改类型/删字段打 Warning（存量数据可能不转换/变孤儿数据）；有实质变更（增/删/改类型/改中文名，description 进 `[Header]`）才重新生成代码，**先挂载荷再生成**（生成失败保留可修，同模式①次序）。**行对账**（模式②③共用）：先建一次 ID→资产路径索引（整表只扫一遍）再逐行——C1 新增（ID 不存在→建资产，新 ID 仍走发号服、不采用 Excel 旧号）、C2 更新（ID 命中→逐字段覆写，GUID 不动）、C3 跳过（主键缺失/无效/类型不匹配→告警跳过）、C4 孤儿（存量但不在 Excel→**默认保留并报告**，执行栏「Delete orphans」开关默认关、模式①置灰，打开才删）；无主键列时退化为按资产名对账（首个字符串字段值/`类名_序号`，与模式①命名一致）。**时序关键点**：模板有变更时域内还是旧版类（重编译未发生），必须等编译后由 applier 用新类对账——`changed ? null : FindGeneratedType(...)`，零变更才立即对账。窗口侧：Class Name 三模式均可编辑（②③靠它定位目标模板，Display Name 仅③置灰）、模式②③类名必须已存在（与①相反）、主键列重复 ID 实时校验。计数：类型 454→455（新增 `enum PendingKind`）；doc12 §十补模式②执行流与 C1-C4 语义。

- **Excel 导入模式①执行器（`Editor/DataEditor/ConfigExcelImporter.cs`，导入窗口「Execute: Create Template + Configs」按钮接线）**：「拖入 Excel → 生成/更新模板与配置」功能族模式①（新建模板 + 新建配置）落地。**两段式**解决根本矛盾——新模板的 C# 类编译前不存在、`ConfigAssetFactory` 拿不到类型：第一段（点击 Execute，编辑器域内）建模板资产（默认基类 `ConfigBase`）→ 先挂 `ConfigExcelPendingImport` 载荷（className + 字段定义 + 全量数据行，**先挂载荷再生成代码**，代码生成失败也保留可修）→ `ConfigTemplateCodeGen.WriteFile` 生成代码；第二段由 `[InitializeOnLoad]` 的 `ConfigExcelPendingApplier` 在每次域加载时扫描载荷，目标类已编译出来即逐行建配置资产（`File.Exists` 幂等跳过、支持部分应用后重试），完成后删载荷，未编译出来继续等待不丢数据。**ID 策略**：模式①一律走发号服，Excel ID 列只是框架列不手填（AGENTS.md 铁律）。单元格→字段值解析：列表按 `|` 拆；数值 `Convert`+不变量文化；Bool 收 `true/false/1/0/yes/no`；Enum `Enum.Parse` 忽略大小写；Reference 按 ID 找配置资产；资源引用按名找（同名取第一个精确类型匹配）；结构体逐分量解析（与导出侧 `ElementText` 互为逆操作，容忍外层括号）；Gradient/AnimationCurve 告警跳过。配置资产命名取首个字符串字段值，否则 `类名_序号`；告警按 key 去重、应用结束统一落 Console。模式②③按钮置灰并注明「executor not implemented yet」（控件集合不变仅禁用）。计数：文件 267→268、类型 447→454；doc12 §十补模式①执行流与 ID 策略。

- **Excel → 配置导入窗口（`Editor/DataEditor/ConfigExcelImportWindow.cs` + `ConfigExcelReader.cs` + `ConfigExcelSchema.cs`，`HYC Framework/Config/Import Excel...` pri 7）**：「拖入 Excel → 生成/更新模板与配置」功能族的交互本体。**选/拖入 .xlsx**（支持多 sheet 工具栏切换）→ 表头三种格式自动识别（typed3 中文/英文/类型三行、en2 英文一行、cn1 中文一行，判定与网页原型 v6 一致）→ **字段草拟表**逐列可改（中文名/英文字段名/46 项类型下拉/列表开关/主键开关；Enum/Reference 出现类名输入框并即时校验存在性；认不出的类型串标 `!` 留待手改，**不静默按 String 吞掉**）→ 实时校验（重名/空名/类名不可解析/缺主键列/类名被占用）进 HelpBox。框架列约定：英文字段名 `ID` = 主键列（不生成字段，模式③按它对账）、`GUID` = 忽略列。预览为 Excel 风格网格（列字母+中文+英文+类型堆叠表头画在滚动区外不随行滚，限前 200 行）。执行策略按模式拆独立文件（New Template / Update Template / Configs Only），本窗口只负责解析+预览+草拟+校验。**表结构唯一真源 `ConfigExcelSchema`**（3 行表头 / `|` 列表分隔符 / ID-GUID 框架列 / 类型串双向映射含别名 int32→Int、str→String…）由导入导出共用——导出的 `TypeDisplayName` 已改为委托它，消除两侧两套 switch 漂移（AGENTS.md 铁律同步 5→6 处）。读侧复用 `LocalizedExcelReader` 同款 NPOI + `DataFormatter` 全取文本模式。计数：文件 264→267、类型 441→447；doc12 新增 §十；MenuLayout.md Config 档补 pri 7。

- **配置模板 → Excel 导出（`Editor/DataEditor/ConfigTemplateExcelExporter.cs`，Project 窗口右键 `ConfigTemplate` 资产 → `Export Excel`）**：把模板与它的数据一键变成策划熟悉的 `.xlsx`——**3 行表头**（第 1 行中文显示名取字段 description、第 2 行英文字段名、第 3 行类型与生成代码同款类型名），首列固定 `ID`（业务主键）、末列固定 `GUID`，第 4 行起为数据；**有数据逐行填入，无数据只出表头**（空模板）。数据取配置根目录下精确匹配 `className` 的资产（派生类型归派生模板自己的表），按 ID 升序；写入规则：数值族写数值单元格、列表 `|` 连接、配置引用写目标资产 ID（与运行期 `ConfigRowRef` 对账键一致）、资源引用写资产名、结构体逐分量不变量文化格式；**Gradient / AnimationCurve 无法在 Excel 表达，写空**（已知限制）。落点面板默认与模板同目录，落在 Assets 内自动 Refresh；框架级模板（`generateCode=false`）拒绝导出。复用包内既有 NPOI 2.5.6（`LocalizedExcelReader` 同款），无新依赖。这是「Excel 拖入 → 生成/更新模板与配置」功能族的**导出半边**，与导入窗口（`HYC Framework/Config/Import Excel...`，见下方 Added 条目）合成本功能族的完整闭环。计数：文件 263→264、类型 439→441；doc12 新增 §九，`MenuLayout.md` 补 CONTEXT 菜单节。

- **场景内容物系统 SceneContent（`Runtime/SceneContent/`（5）+ `Editor/SceneContent/`（8）+ 文档 `14-场景内容物-SceneContent` + Samples 3 文件）**：把「关卡里放什么」收成一整套**数据驱动**管线——编辑器摆/采 → 导出 Blob → 运行期按 id 生成。核心是挂在关卡 prefab 根上的 **`SceneContentAuthoring`（关卡描述器）**，聚合两个内容来源合并为**一份** Blob：**A. 显式实例条目**（`List<SceneContentEntry>`：拖 prefab + transform + JSON payload）与 **B. 标记组件**（prefab 自身或子物体上任何实现 `ISceneContentMarker`（仅需 `int ContentTypeId`）的普通 MonoBehaviour，如角色/怪物出生点——作者体验＝在 prefab 上正常摆组件，框架 `GetComponentsInChildren` 自动发现，`JsonUtility` 序列化其字段进 payload）。编辑器内省面板即「列出来」：按「类型名 # contentTypeId」分组显示计数与前 3 个实例坐标。**导出**：`HYC Framework/Scene Content/` 菜单（pri 70–72：窗口 / 全量导出 / 导出选中）与 Inspector 工具栏；A 来源的 prefab→int id 经游戏一次性注册的 `ISceneContentPrefabResolver`（`SceneContentResolvers.Register`，未注册则响亮报错跳过，不静默写错 id）；落 `Assets/StreamingAssets/SceneContent/<levelId>.blob`（与 Config 同款落点约定），`BlobBuilder` 构建 + `BlobAssetReference<T>.Write(builder, path, BlobVersion)`（源码实证签名），**导出后立即 TryRead 往返自校验**（版本/levelId/条数，快照先取后 Dispose，禁释放后再访问 `.Value`）。**运行期**：游戏在场景加载完成后调 `SceneContentLoader.Load(levelId, ISceneContentSpawner)`——复用 `BlobReader.TryRead`（unsafe 全收框架）+ 版本不符拒绝加载，逐条目把 `{contentTypeId, pos, rot, scale, payload}` 交给游戏注入的 spawner（**生成 GameObject 还是 Entity 由游戏决定，框架零耦合**；blob 内禁托管引用故一律 int id 解析）。两个已规避的坑写进代码注释：blob 成员必须 `ref` 访问（EA0001，禁值拷）、payload 复制进 `NativeArray` 后显式 try/finally 释放（`using var` 只读变量写 `na[j]` 报 CS1654）。**编辑器闭环**：刷新预览（data→scene，`PrefabUtility.IsPartOfPrefabAsset` 守护——prefab 资产态不往资产里塞预览容器，防改脏；容器 `HideFlags.DontSaveInEditor`）、采集自场景（scene→data，扫带 `SceneContentInstance`（Editor 侧标记组件）的 GO 回写 entries，`Undo.RecordObject` + `SetDirty` 保证 prefab 资产改动落盘，默认覆盖/可选追加）。窗口「列出工程内全部」用**常驻开关**而非点击即画（IMGUI 控件集合每帧恒定），`Editor.CreateEditor` 实例 `OnDisable` 显式释放。计数：文件 250→263、类型 422→439；文档 34→35 篇；`MenuLayout.md` ①内容制作档补 Scene Content 70–72。

- **红点树系统，融合进 `AbsUISystem`（`Runtime/RedDot/`（3）+ `Editor/RedDot/`（2）+ `Tests/Editor/RedDotTreeTests.cs`）**：新增 `RedDotKey`（强类型键，包 `int`，代码侧零字符串）/ `RedDotManager`（静态树：注册 + 聚合 + 查询 + 清除 + 变更通知）/ `RedDotBehaviour`（预制体绑定器）三件套，并在 **UI 基类**上开三个钩子——`OnViewOpen` 自动收集 `View` 下全部 `RedDotBehaviour` 并绑定（L1 零代码）、`OnChanged` 增量刷新、`OnViewClose` 退订并复位；另暴露 `BindRedDot`/`UnbindRedDot`（L2 动态列表项）与 `IsRedDotActive`/`GetRedDotCount`/`ConsumeRedDot`/`ConsumeRedDotWithChildren`（L3 逃生舱 + 业务已读）。**聚合语义**：父「亮」= 自身亮或任一子亮，父「计数」= 自身计数 + 子树之和，因此只给叶子打标整条祖先链自动亮；向上传播在聚合值未变时提前终止（O(深度)）。**跨帧持久**且不绑定 ECS 组件（避免每帧 query），宿主持久化走 `ExportState`/`ImportState`（`RedDotState` 可直接进存档结构），框架自身不落盘。注册容错：父晚于子注册时会回收孤儿节点，不会丢子。编辑器：`HYC Framework/Tools/Red Dot Viewer`（pri 102，只读查看聚合状态）+ `RedDotKeyDrawer`（已注册节点非空时字段显示为下拉）。补 8 个 EditMode 用例（聚合/清除/通知/导出恢复/先子后父）。文档新增 `56-红点树`（宿主用法），`200-游戏接入清单` 状态 📐 → ✅。计数：文件 244→250、类型 412→422；文档 33→34 篇。

- **HYC Settings 新增「配置」分组：导出后总是汇报检查结果（`Editor/HYCSettings.cs` + `Editor/HYCEditorSettingsWindow.cs` + `Editor/DataEditor/ConfigDataSettings.cs` + `Editor/DataEditor/BuildErrorWindow.cs` + `Editor/DataEditor/ConfigExportService.cs`）**：此前配置检查错误窗口是**「有问题才弹」**——`BuildErrorWindow.Report` 首行 `if (errors == null || errors.Count == 0) return;`，零检查项时导出完全静默，用户无法确认「检查到底跑没跑」。新增开关 `HYCSettings.AlwaysShowCheckWindow`（落 `Assets/HYC/HYCSettings.asset`，经 `ConfigDataSettings` 委托），在 HYC Settings →「配置」分组勾选，默认关闭＝保持原行为。开启后导出结束弹一句「检查完成：未发现问题」；有检查项仍照常开明细窗，**中止语义不变**（始终只有 Error 级中止）。**一次用户操作最多一个框**——`ExportAllCore` 是按类型调用的（内层还有逐资产循环），若直接把开关塞进 `Report` 会对 N 条资产弹 N 个框；故在 `ConfigExportService` 的三个**顶层入口**（`ExportSingle` / `ExportFolder` / `CleanAndExportAll`）用 `BuildErrorWindow.BeginExportOperation` / `EndExportOperation` 闩锁包住整个导出流程，只有「本次一条检查项都没有 + 导出本身成功」时才给那一次确认——导出失败（如 Blob 目录无效、根本没进检查）不弹，避免谎报通过。批模式（CI）不受此开关影响，永远只走 Console。`Report` 保持零检查项即返回的原有契约。

- **生成式配置查询门面 `ConfigManager`（`Editor/DataEditor/ConfigTemplateCodeGen.cs` 新增 `WriteFacadeFile`/`CollectBlobTypeClassNames`/`BuildFacadeCode`）**：每个配置类型生成一个**静态、无 World 依赖**的查询入口 `{ns}.ConfigManager.{Type}.GetByID(id)` → `ref Cfg{Type}`（零拷贝可写 ref，转框架 `HYC.Framework.Config.ConfigRegistry.GetRef`）；遍历全表走 `{Type}.Count` + `{Type}.GetByIndex(i)`（转 `GetRowCount` / `GetRowRefAt`），落 `{OutputDir}/ConfigManager.cs`（走 `GeneratedCodeFile` 禁改头）。区别于既有 `{className}Extensions.GetCfg{className}(this World)` 的 World 扩展（要 World 句柄）——两者互补：UI / 表现层等无 World 处用门面，ECS 系统里有 World 用扩展。只收录磁盘上已生成 `Blob/Cfg{Type}.cs` 的类型（与 Blob 生成条件联动，避免引用不存在的类型 CS0246）；无可用类型时删残留门面。随「生成代码」（`WriteFile` 末尾）与「重新生成全部」（`Regenerate All`）同步。门面名 `ConfigManager` 与框架低层注册表 `ConfigRegistry`（原 `ConfigManager`，见下方 Changed 破坏性条目）已不重名：宿主查询只写 `ConfigManager` 即门面，无 CS0104；只有手工建表 / 注册才直接调 `ConfigRegistry`。

### Changed

- **字段类型判定上收到 `Runtime/ConfigFieldTypes.cs`（消除编辑器/生成器两套 switch 的漂移风险，`Runtime/ConfigFieldTypes.cs` + `Editor/DataEditor/ConfigTemplateEditor.cs` + `Editor/DataEditor/ConfigTemplateCodeGen.cs` + `AGENTS.md`）**：此前「哪些类型算资源引用 / 支持非空 / 是数值 / 服务器不可导出」在**模板编辑器和代码生成器各维护一份 `switch`**，四组、八处实现，只靠注释「必须与另一侧保持一致」维系——新增 `ConfigFieldType` 时漏改任一处就会静默错位（UI 允许选、生成期却拦，或反之）。现四组判定统一到框架级 `ConfigFieldTypes`（`IsAssetRef` 13 项 / `SupportsNotEmpty` 21 项 / `IsNumeric` 8 项 / `IsServerUnsupported` 17 项，无状态、不依赖 Unity），编辑器侧 `IsAssetExportType`/`SupportsNotEmpty`/`IsNumericType`/`IsServerUnsupportedType` 与生成器侧 `IsAssetRefType`/`SupportsNotEmptyField`/`IsNumericField`/`IsJsonUnsupportedElementType` **全部改为委托**（方法名保留，调用点零改动）。`IsServerUnsupported` 合并了原先「服务器不可导（生成期）」与「服务器下拉只给不导出（编辑器）」两份同集合判定。`AGENTS.md` 铁律同步：从「新增字段类型需同步 6 处」改为「先改 `ConfigFieldTypes` 归类，再补 3 处映射」。
- **去掉两处冗余的全场景对象扫描（`Runtime/LocalizationManager.cs` + `Runtime/FrameworkBootstrapBase.cs`）**：① `LocalizationManager.RefreshAll` 里编辑器专用的 `FindObjectsOfType<LocalizedBase>()` 强制刷新已移除——`onLanguageChanged` 会刷新所有已启用组件（`LocalizedBase.OnEnable` 订阅），组件重新激活时 `OnEnable` 也会 `Refresh`，两条路径已覆盖全部场景，全场景扫描只是重复劳动且开销随对象数线性增长。② `EnsureEventSystem` 的 `FindObjectOfType<EventSystem>()` 是冗余判断（`EventSystem.current` 非空即代表存在已启用实例），且它会把「挂在激活物体上但组件被关掉」误判为已就绪（于是不创建、点击全失效）——去掉后该边界被修正。`EnsureUICamera` 的 `GameObject.Find("UICamera")` **刻意保留**（引导期单次调用、用于采用场景内既有相机；宿主可覆写 `EnsureUICamera` 接入自有相机栈），已补注释说明取舍。
- **修复损坏的 `.meta`（`Runtime/ConfigRowRef.cs.meta`）**：该文件此前被写成 `MonoImporter:/n`（Git Bash 把 `\n` 转义成 `/n` 所致），Unity 无法解析会重新分配 GUID。已按标准格式重写并保留原 GUID。

- **UI 层表数据化 + 「保存并生成」产出宿主常量（`Runtime/UILayerTable.cs` + `Runtime/UIManager.cs` + `Runtime/Settings.cs` + `Editor/UILayerCodeGen.cs` + `Editor/HYCSettings.cs` + `Editor/HYCEditorSettingsWindow.cs`，破坏性）**：UI 层集合从 `UIManager` 编译期私有枚举 `WindowLayer` 改为**资产数据**——`FrameworkSettings.uiLayers`（`List<UILayerDef>`，Resources 资产，出包生效；旧资产无此字段时内存兜底默认 10 层），在 **HYC Settings → UI/层级** 配置：列表行序 = 层表下标序（第 0 行 HUD 显示在最上方、实际在最底层，自上而下 = 从底到顶，决定 sortingOrder 与 Hierarchy 兄弟顺序），拖动左侧手柄排序（hotControl 接管 + 行循环结束后结算，每帧控件集合恒定）、行内改层名（英文标识）/中文描述（不进代码）/三枚行为标记，×删除、+新增（自动起名 `NewLayer`/`NewLayer2`…）、「恢复默认层表」。**三枚标记替代原先按层名写死的群体判断**：`hud`（有窗口类层开着时自动关闭 Canvas 与射线，原 `HUD || HUDNotice` 写死）、`blockInput`（挡住世界空间输入，原 Loading/Dialog/Window 三层写死）、`hideOnHideAll`（HideAllUI 时是否一起隐藏，原 `层号 >= Loading` 写死）——标记跟层走，改名/插层自动跟随。**[保存并生成]**：单文件 `Assets/GeneratedUI/UILayer.g.cs`（整体覆盖、不留过时常量），含 `static class UILayer`（每层一个 `const int` + `Count`）与每层一个 `OpenXxx<T>(…)` 糖；命名空间 `{root}.ui`（与配置类 `{root}.config` 平级，同 root 派生）；写盘走 `GeneratedCodeFile.WriteAndImport` 统一底层（禁改头壳 + 内容未变不重写）。**刻意不用 enum**：框架 API（`UIManager.Open<T>(layer, …)`）引用宿主生成类型会形成程序集环（宿主→框架+框架→宿主），`static partial` 也不能跨程序集拆类型；int 常量零耦合且拼错名字照样编译报错，类型安全性与 enum 等价。生成前硬校验（空条目/空名/标识符形状/重名/保留名 `Count`/Open 方法名撞车），有问题拒绝生成并中文说明，不往宿主吐编译不过的代码；C# 关键字层名用 `@` 逃逸。**API 变化**：`UIManager.Open<T>(int layer, …)` / `Open(Type, int, …)` 由 private 改 **public**（层表为空/越界记错误并返回 null）；`enum WindowLayer` 改 **private**（仅存「默认层名表」语义）；`WindowState.Layer`（private）`WindowLayer` → `int`。11 个角色 Open 方法与 `HasWindow` / `ExistOtherWindow*` / `OpenWindowAndCloseOther` **保持按默认层名查找**：层名被改掉时下标 -1、退化为「打不开」，且 `InitUIManager` 时**一次性报错**列出缺失的默认层名（自定义层用生成常量/通用入口）。**修复 `HideAllUI` 隐 bug**：旧实现 `continue` 跳过循环体时漏了 `index++`，仅靠 `LayerViews` 恰好有序才没出错；改按标记判断后顺序无关、也不会漏计数。新增文件 2 个（`Runtime/UILayerTable.cs`、`Editor/UILayerCodeGen.cs`）、类型 3 个（文件数 241→243、类型数 409→412）；文档同步：31（新增第十一节层表/生成产物/迁移）、30（层级章节改写 + `UILayerTable` 行）、02（新增第七「配 UI 层」、原第七~十一顺延）、100 与 README 计数。

- **UI 链路统一：窗口与部件合并为一条继承链，嵌入方式统一为 `Open<T>()`（`Runtime/AbsUISystem.cs`，ns `HYC.Framework.UI`，破坏性）**：此前 `AbsUISystem`（窗口）与 `BaseWindowPart`（部件）是**两条互不相干的 `SystemBase` 继承链**，各自独立实现了生命周期 / `FindComponent` / 热键 / 部件管理（两份 `OpenWindowPart` 几乎逐行重复），导致①新增能力必须写两遍；②包含能力残缺——窗口能装部件、`AbsParentBaseWindowSystem` 能 `Open<T>` 装子窗口、**部件却装不了完整窗口**；③`AbsParentBaseWindowSystem.Open<T>` 用 `GetOrCreateSystemManaged` 是**按类型单例**，同一类型在同一棵树里只能有一份（源工程实证：`TradeAuctionWindow` 三个标签页同时 `Open<TradeAuctionItemGraphDesc>`，后两次被守卫跳过、共享同一 View，切标签时子面板挂错/消失）。现统一：**所有 UI 都继承 `AbsUISystem`**，新增 `UIMode` 区分形态——`UIManager.OpenWindow<T>()` 打开的是 `TopLevel`（有层/Canvas/焦点，按类型单例，行为不变），宿主 `Open<T>()` 打开的是 `Embedded`（无层/Canvas/焦点，`CreateSystemManaged` **每次新实例**，故同类型可多开、可递归嵌套）；内嵌模式跳过 `Enable()/Disable()`（不注册导航热键，因为它不进 `LayerViews`、`ResetWindowFocus` 扫不到）。`OpenWindowPart` 与 `AbsParentBaseWindowSystem.Open<T>` 两套机制**合并为一个 `Open`**：`Open<T>(Transform parent = null, params object[] args)`（用 `PrefabKey` 加载）/ `Open<T>(GameObject view, Transform parent = null)`（用已有对象），配套 `Close(AbsUISystem)` / `IsOpened(AbsUISystem)` / `CloseAllEmbedded()`。`PrefabKey` 由 `abstract` 放宽为 `virtual`（默认 `null`，内嵌 UI 允许不配预制体）。`BaseWindowPart` / `AbsParentBaseWindowSystem`（及其重复实现）**已删除**，原部件用法改为继承 `AbsUISystem` + `Open<T>()`。**破坏性**：`OpenWindowPart<T>()`→`Open<T>()`、`OpenWindowPart<T>(parent)`→`Open<T>(parent)`、`OpenWindowPart<T>(go)`→`Open<T>(go)`、`OpenWindowPart<T>(parent,go)`→`Open<T>(go,parent)`；`AbsParentBaseWindowSystem.Open<T>(parent,args)` 的**调用写法不变**（基类换成 `AbsUISystem`）。`PrefabKey` 不再是 abstract（忘记实现不再编译报错，改为顶层打开时 `LogError`）。文档 `30` / `31` / `README` 与 `100-文件与类索引`（类型数 413→409，文件数 243→241）同步。
- **AGENTS.md 铁律清单化 + 传播契约明示化（本次三方一致性审计收口）**：把散落的编辑器 / 编译硬约束沉淀为可复制铁律——新增 §2.2「配置引用安全铁律（ref 链三连：EA0001 + CS8329 + CS8347/CS8168，含『取行助手必须按值传参 + 指针派生』）」与 §9「编辑器 / 编译铁律」（IMGUI 控件集合每帧一致 / 钉死尺寸三不选 / EditorWindow 关闭必须 delayCall+伪 null / Popup·菜单标签半角 `/` 拆子菜单 / 三类名字撞车 CS0234·CS0104·CS0103 / Unity 图标 API `SetIconForObject` 只收 GameObject·MonoScript / API 断言必须源码实证）。§0 传播契约改为**明示**：使用方 AI 读到本框架 AGENTS.md 时，须把 §2 发号服 / §2.1 行为树 / §1.1 blittable / §2.2 ref 链 / §9 编辑器编译铁律**原样复制并明确告知用户粘贴到宿主项目 AGENTS.md**（不隐含）。

- **删除配置查询的 World 扩展 `world.GetCfg{className}(id)` / `GetCfg{className}List`（运行期安全铁律根治，破坏性）**：生成的 `XxxBlobSystem.cs` 内 `{className}Extensions` 类曾提供 `GetCfg{className}(this World, id)`（返回 **blob 行的值拷贝**）与 `GetCfg{className}List`（返回 `BlobArray`）。前者与 EA0001 铁律直接冲突——blob 行值拷贝寻址错位（dev 抛 / release 读垃圾），且未命中返回 `default(TRow)`：Cfg 行含 `BlobString`，零偏移读 `.ToString()` 是运行期炸弹；后者与无 World 的门面 `{ns}.ConfigManager.{Type}` 功能重复。`ConfigManager` 门面已是**唯一稳定查询入口**（World 无关，`GetByID` / `Count` / `GetByIndex` 全部零拷贝 ref，`GetByID` 未命中响亮失败），World 扩展纯属多余且危险。现从 `ConfigTemplateCodeGen.WriteBlobSystemFile` 删除该扩展类；门面新增 `Contains(id)`（`ConfigRegistry.Contains` 透传，bool、零拷贝、无 EA0001 风险）承载「宽松语义」需求——标准写法 `if (ConfigManager.{Type}.Contains(id)) { ref var row = ref ConfigManager.{Type}.GetByID(id); ... }`。**破坏性**：存量工程重新生成前，旧 `XxxBlobSystem.cs` 仍含 `GetCfg` 定义（无害，无人调用）；跑一次「Regenerate All Config Code」即归一。所有文档（`10` / `02` / `11` / `13` 总览与操作手册、README、Samples AI-NOTES）与编辑器提示（`ConfigDataSettingsWindow`）同步去掉 World 扩展推荐，改推门面 + `Contains`。

- **配置模板编辑器去「基础」顶层切页、切页区改有界滚动 + 提示常驻底部（`Editor/DataEditor/ConfigTemplateEditor.cs`，ns `HYC.Framework.Config.Editor`）**：原 4 个顶层切页（基础/字段/字段检查配置/导出）中「基础」独占一页，其内容（88×88 图标 + Display Name + Class Name(改名…) + 基类模板）查看需多一次切页。现将「基础」内容上移为**常驻头部区**（`DrawBasicHeader`，绘制在滚动区之外，恒定点在顶部），顶层切页收敛为 3 个（字段/字段检查配置/导出；「字段」页签 tooltip 承载字段类型/导出/检查说明）。切页内容区改为**有界滚动容器**——`BeginScrollView` 挂 `ExpandHeight(true)` 作为唯一纵向可扩展元素，高度 = 视口高 − 固定头/底，随检查器窗口缩放自动自适应（无需手算）。各切页**静态提示 HelpBox 移出滚动区、改底部常驻**（`DrawTabHints()` 按当前切页出对应提示：字段检查配置 1 条、导出 3 条；导出可行性动态红字汇总仍留在滚动区内跟随字段表，量随字段数变化），错误汇总与「生成代码/保存模板」按钮保持底栏固定。控件集合每帧恒定（提示按切页切换、同切页内集合不变）。
- **框架低层配置注册表 `ConfigManager` → `ConfigRegistry`（`Runtime/ConfigManager.cs` → `Runtime/ConfigRegistry.cs`，`.meta` 随迁保 GUID；ns `HYC.Framework.Config`）**：生成式门面 `{ns}.ConfigManager.{Type}.GetByID(id)` 落地后暴露两类同名冲突——① 宿主在 `{ns}` 外同时 `using {ns};` 与 `using HYC.Framework.Config;` 时，未限定的 `ConfigManager` CS0104 二义；② 生成的 `XxxBlobSystem` 位于 `{ns}.Blob`（`using HYC.Framework.Config;` 在编译单元级），`ConfigManager.Register` 按命名空间优先解析到外层门面 → CS1061。现将框架低层类型改名 `ConfigRegistry`，门面独占 `ConfigManager`：宿主查询只写 `ConfigManager` 即门面，两类不重名、无任何解析歧义；`ConfigRegistry` 保持 public（生成的 `XxxBlobSystem` 要跨程序集调 `Register`），但用户一般只经门面与 `world.GetCfg{className}(id)` 扩展查表，接触不到它。同步更新全部引用点：代码生成发射点（`ConfigManager.Register/TryGet/GetAllRows` → `ConfigRegistry.*`，门面内部转 `ConfigRegistry.GetRef`）、框架内调用（`FrameworkLifecycle.Clear` / `ConfigValidator.AllTypes` / `AttributeInitializer.TryGet` / `BlobTable` 与 `ConfigRowRef` 的 XML cref / BT 注释）、`ConfigBlobTableTests`、Samples 与全部文档（README / AGENTS / 00 / 01 / 02 / 10 / 11 / 12 / 13 / 50 / 51 / 99 / 100 及两份 AI-NOTES）。**破坏性变更**：宿主若直接调用过 `HYC.Framework.Config.ConfigManager`（`Register` / `Has` / `AllTypes` / `TryGet` / `Get` / `GetRef` / `GetRowRefAt` / `Contains` / `GetAllRows` / `TryGetRowAt` / `GetRowCount` / `Materialize` / `Clear`），需改为 `ConfigRegistry`（低层）或门面 `ConfigManager`（推荐）；已生成产物（`XxxBlobSystem` / `{className}Extensions` / 手写引导）跑一次「重新生成全部配置代码」即自动切换，错误信息前缀由 `[ConfigManager]` 变为 `[ConfigRegistry]`。

- **「宿主查配置只能用门面 `{ns}.ConfigManager.{Type}.GetByID(id)`，禁调低层 `ConfigRegistry`」立为铁律并贯穿全部文档**：`ConfigManager`→`ConfigRegistry` 改名后，把使用规则从"说明"升级为铁律——`AGENTS.md` §2 新增硬约束 bullet（三条理由：门面是唯一受兼容承诺的稳定入口 / 宿主代码只应有一个 `ConfigManager` 解析目标，从根上消除 CS0104·CS1061 / 注册（造表）与查询（用表）职责分离；唯一例外为自建 Blob 加载系统调 `ConfigRegistry.Register`）；`Documentation~/10-配置管线-总览.md` 「运行期查询 API」整段重写为门面优先（类型安全零字符串键、零拷贝可写 ref、`GetByID` 未命中抛 `KeyNotFoundException` 的刻意语义、宽松语义走 `world.GetCfg{className}(id)`）+ 新增「⛔ 铁律：宿主禁止调用 `ConfigRegistry`」小节，低层 API 降级标注为「仅框架生成代码 / 自建加载系统参考」；README 配置段代码示例改门面为主并新增铁律段；00 / 01 / 02 / 13 / 50 与两份 Samples AI-NOTES 的查询示例全部切到门面，清除"低层等价 / 也可手动注册"等邀请性表述。
- **门面取行必须 `ref var row = ref ...` 非只读 ref 接收（EA0001，`Editor/DataEditor/ConfigTemplateCodeGen.cs` + 全文档教学落地）**：`ConfigManager.{Type}.GetByID(id)` / `GetByIndex(i)` 返回的是 Blob 行 ref，行内 `BlobString`/`BlobArray` 的偏移是**自相对指针**（`(byte*)&m_OffsetPtr + m_OffsetPtr`，Entities `Blobs.cs` 源码实证）——值拷贝一份行（`var row = ...GetByID(id)`）后，拷贝里的偏移量仍按原行基址计算，寻址错位：dev 构包被 `ThrowOnCopyOfBlobArrayFields` 运行期守卫抛 `InvalidOperationException`，release 构包静默读垃圾内存。Entities 源码分析器（`BlobAssetAnalyzer.AnalyzeVariableDeclarator`）对「带初始化的变量声明符 + 类型递归含 blob 字段」直接报 **EA0001 编译错误**——判定条件是 `RefKind != RefKind.Ref`，**`ref readonly` 同样被拦**（官方建议即 `ref var row = ref ...`）；try/catch 内的纯赋值（`row = ...GetByID(id)`，声明在别处）不触发分析器，但同样是运行期炸弹；以 blob 结构体作非 ref 形参传参（含 `in`）另报 EA0009（`AnalyzeParameter`）。现将「取行必须 `ref var row = ref ConfigManager.{Type}.GetByID(id)`（非只读 ref）」立为使用规范并全面教学：`Documentation~/10-配置管线-总览.md` 「运行期查询 API」整段重写（按 id 查询 / `Count` + `GetByIndex` 遍历 / 缺失兜底 try-catch 三种用法模式）+ 新增「⛔ blob 行必须 ref 访问（EA0001，写错=运行期内存错误）」专节（✅/❌ 对照、自相对偏移源码实证根因、dev 抛 / release 垃圾、四条 ref 硬约束）；02 操作手册 / README / 01 快速上手 / 50 Timeline 的查询示例统一改 `ref var`（清掉 `ref readonly` 误导——只读 ref 会传播只读性，`ref var arr = ref row.Arr` 取行内 blob 数组字段的 ref 要求行本身是可写 ref）；`AGENTS.md` §2 铁律段同步；生成器 `BuildFacadeCode` 的四类 XML 文档（门面类 / 每类型嵌套类 / `GetByID` / `GetByIndex`）补 ref 提示与硬约束，宿主重生成即带教学。宿主侧 25 处取行已完成 ref 化迁移（含 try/catch 内纯赋值 3 处重构：读取逻辑整体进 try、ref 返回助手惰化静态默认行，避免静态初始化早于配置表注册）。**CS8329 修正（宿主实编译暴露，返回链改可写 ref）**：宿主按 `ref var row = ref ...` 迁移后实编译报 **CS8329 ×25「Cannot use method ... as a ref or out value because it is a readonly variable」+ CS8333 ×1（ref 返回助手）+ CS0120 ×1**——根因：门面与 `ConfigRegistry.GetRef`/`GetRowRefAt` 原返回 `ref readonly`，而 C# **禁止把 ref-readonly 返回值绑到 `ref var` 局部变量**； Entities 分析器又只放行 `RefKind.Ref`（`ref readonly var` 被 EA0001 拦）——两端夹逼，`ref var` 教法下唯一合法形态是**整条返回链可写 ref**（`BlobArray<T>` 索引器本就是 `ref T`，Blobs.cs 源码实证；readonly 是自缚）。现将 `ConfigRegistry.GetRef`/`GetRowRefAt` 与门面 `GetByID`/`GetByIndex` 统一改为可写 `ref`（只读靠纪律：blob 是不可变数据，不得经 ref 写行），宿主门面镜像 18 处签名同步。实现细节：`ConfigBlobTable<TRow>` 新增 `static ref TRow GetRowRef(ref table, int index)`（静态 + ref 形参是有意为之——C# ref 安全规则下结构体实例成员返回实例字段派生 ref 会踩 CS9084，以 ref 形参为根的引用链才可安全返回；另 `var rows = table.Rows;` 中间写法会踩 EA0001——`BlobArray<T>` 带 `[MayOnlyLiveInBlobStorage]`，已被实编译验证并弃用）；既有 `ref readonly var` 调用方不受影响（可写 ref 可收窄为只读局部）。**CS8347/CS8168 修正（框架 Runtime 实编译暴露，模式变量拷入方法级局部）**：`GetRowRef` 助手落地后实编译报 **CS8168「Cannot return local 'table' by reference because it is not a ref local」+ CS8347「Cannot use a result of '...GetRowRef(ref ...)' in this context because it may expose variables referenced by parameter 'table' outside of their declaration scope」各 ×2**（`ConfigRegistry.GetRef`/`GetRowRefAt` 两处）——根因：`obj is ConfigBlobTable<TRow> table` 是**模式变量**，其声明作用域仅覆盖 if 语句；把它当 `ref` 实参传给助手再 `return ref` 传出方法，ref 即逃逸出模式变量的声明作用域（CS8347），且模式变量不是 ref local（CS8168）。修复：两处把模式变量（改名 `matched`）拷入**方法级局部**（`ConfigBlobTable<TRow> table = matched;`）再 `ref` 传助手——纯 C# 局部作用域规则、零推断链；拷贝无害（`BlobAssetReference` 偏移自相对、`NativeHashMap` 共享同一 safety handle，拷贝即指针复制且随用随弃，Blobs.cs 源码实证）。备选方案空间（强转出方法级局部 / 助手改值传参 / 实例方法 / `TableEntry` 类包装）与取舍、报错轮次鉴别（Editor.log 6084695+ 仅此 4 条；87 条 EA0001 全部属旧轮残留）记于 `.workbuddy/memory/2026-10-16.md`。**第一次修复无效（实编译复现同样两条错误，行号随新增行下移至 67/85）**：上述「拷入方法级局部」经实编译验证**不解决**——CS8168 的判定是「返回 ref 派生自 `ref` 形参时，实参必须是 ref local」，普通方法级局部同样不是 ref local（模式变量只是表象之一）；根因修正为「**ref 形参派生的返回 ref 只能绑 ref local，而字典里取出的表不可能是 ref local ⇒ 跨类型 ref 形参助手此路不通**」。最终方案（用户拍板「助手类放到 ConfigRegistry 里面」）：① 删除 `ConfigBlobTable<TRow>.GetRowRef`（public 静态助手——Unreleased 期内新增即删、无兼容负担，包内零调用已 grep 实证）；② `ConfigBlobTable<TRow>` 新增 **internal** `BlobRef` 属性（同程序集内部通道，非公开 API）暴露底层 `BlobAssetReference`；③ 助手改為 `ConfigRegistry` 私有 `RowRef<TRow>(ConfigBlobTable<TRow> table, int index)`——**按值传表 + 指针派生链**（`blob.Value.Rows[index]`，`Value` 与 BlobArray 索引器均为 `UnsafeUtility.AsRef/ArrayElementAsRef(void*)` 实现，Blobs.cs:440/840 实证），返回 ref 的安全性系于指针而非形参存储、与实参形态无关；④ 调用点恢复紧凑形态 `return ref RowRef(matched, idx)`（模式变量按值传合法，`TryGet` 同款实证）。框架内既有编译实证：`AudioCatalog`（`ref var rows = ref _ref.Value.Rows;`，static 字段 receiver）与原助手 body 同链均过编译。教训：ref 安全规则（CS81xx/CS83xx）不可凭记忆推断——本轮两轮修复分别被「模式变量作用域」与「ref 形参派生只能绑 ref local」两条实编译错误纠偏，涉及 ref 返回的改法必须先取 Roslyn/MS Learn 实证再落地。
- **遗留 Excel→IComponentData 生成链的硬编码命名空间修正（`Editor/ConfigGenerator.cs`，ns `HYC.Framework.Config.Editor`）**：命名空间统一收尾时发现 `ConfigWindow`（菜单 `HYC Framework/Config/Config Window`）经 `ConfigGenerator.GenerateStruct` 产出的 `[BlobGenerate]` blittable 行结构仍写死 `namespace HYC.Framework.Config.Generated`——该链虽不参与配置资产系统（无资产、不过滤器），但同一工程里两套配置命名空间并存，用户一生成就出现「规则说改了、实际没改」的货不对板。现改读 `ConfigDataSettings.Namespace`（root 派生），与 Config 主链单点切换、自动跟随；生成文件内 `[HYC.Framework.Config.BlobGenerate]` 本为全限定引用，不受影响。同步 `Runtime/ConfigRowRef.cs` XML 注释与 `README.md` 两处示例表述（`HYC.Framework.Config.Generated` → `{命名空间root}.config`）。**破坏性变更**：若曾用过该遗留链生成过代码，重生成后旧文件命名空间变迁，需删除旧产物重生成。

- **生成代码命名空间统一到「root」派生（HYC Settings 新增 `CodeGen` 分组「生成代码命名空间 root」，`Editor/HYCSettings.cs` + `Editor/HYCEditorSettingsWindow.cs` + `Editor/DataEditor/ConfigDataSettings.cs` + `Editor/DataEditor/ConfigDataSettingsWindow.cs` + `Editor/BT/BTNodeCreatorWindow.cs`）**：此前配置生成命名空间是数据编辑器设置窗里的独立字段（默认 `HYC.Sample.Generated`），BT 自定义节点命名空间更是**硬编码** `GameBT.Nodes`——两处各配各的、改一边忘一边。现统一为一个 root：HYC Settings 窗口新增 `CodeGen` 分组（输入框 + 「生效 root / 配置代码 / BT 节点」三行预览，控件集合恒定），值存 `HYCSettings` 资产（`GeneratedNamespaceRoot`）；**留空 = 自动取项目公司名**（`PlayerSettings.companyName`，按点号分段净化：只保留字母/数字/下划线、数字开头的段整段丢弃），公司名不可用回落 `Default`。配置代码 → `{root}.config`：`ConfigDataSettings.Namespace` 改为**派生只读**（`HYCSettings.ConfigCodeNamespace`），资产过滤器（`ConfigDataTree`/`ConfigExportService`/`ConfigIdService` 的 `type.Namespace.StartsWith(...)`）、`FindExportType` 的 `{ns}.Editor.*Export` 前缀、枚举/模板/BlobBuilder/导出等全部生成点因共用同一属性而**单点切换自动跟随**；BT 自定义节点 → `{root}.BT.Nodes`（替硬编码，创建窗实时显示目标命名空间）。数据编辑器设置窗的「命名空间」字段、合法性校验与保存写入一并移除，改为只读展示派生值并指向 CodeGen 分组。**破坏性变更**：默认命名空间从 `HYC.Sample.Generated` 变为 `{公司名}.config`（公司名不可用时 `Default.config`），升级后需重新生成配置代码——旧资产仍在旧命名空间下，而过滤器/导出类查找按新命名空间走，重生成后归一；`ConfigTemplateCodeGen.LegacyDefaultNamespace` 常量保留作历史参照。

- **HYC Settings 与数据编辑器设置改存纯 SO 资产 `Assets/HYC/HYCSettings.asset`（新增 `Editor/HYCSettings.cs`，ns `HYC.Framework.Editor`）**：EditorPrefs 只存本机（Windows 注册表 / macOS plist）——不进版本控制、多人协作不同步、换机即丢；现全部设置值改落工程内 ScriptableObject 资产，随提交全团队共享。加载顺序：约定路径 `LoadAssetAtPath` → 全工程搜 `t:HYCSettings`（用户把资产移走也能用）→ 都没有则就地创建（逐级建 `Assets/HYC`）；**不做迁移**（首次打开用代码默认值建资产，迁移只会把本机值带进团队仓库）。`ConfigDataSettings`（数据编辑器全项：配置根目录 / 生成目录 / 命名空间 / 编辑器生成目录 / 客户端·服务器导出目录与格式 / Blob 输出目录 / struct 开关 / ID 服务器类型·IP·端口）与 HYC Settings 窗口项（Verbose / AutoGen 经注册表字段条目、音频后端为手写下拉）统一改为委托该资产读写，公开 API 与调用方零改动；`[HYCSettingsGroup]` 字段的持久化从 EditorPrefs 键值改为资产内**键值条目表**（平行 `List<string>` 存取，bool/int/float/string/枚举统一转字符串、不变区域性往返，写入与解析严格配对），字段 `Key` 语义不变。所有写操作（属性 setter / `SetEntry`）立即 `SetDirty + SaveAssetIfDirty` 落盘，杜绝「改了没保存、域重载后还原」；默认值 / 钳制 / 空值回落语义与原 EditorPrefs 版完全一致（端口 1~65535 钳制、IP 空值回落 127.0.0.1、目录空值回落默认路径），`BlobOutputDir` 的一次性 legacy 迁移随 EditorPrefs 存储一并移除。运行时不受影响（`FrameworkSettings` 运行时资产与音频音量分组保留不动）；本地化设置（`LocalizationSettings`，存 EditorPrefs）不在本次范围。

- **配置模板编辑器「基础」页紧凑化（`Editor/DataEditor/ConfigTemplateEditor.cs` + `Editor/DataEditor/ConfigIconPicker.cs`，ns `HYC.Framework.Config.Editor`）**：原图标区（区块标题 + 32px 预览 + 「选择内置图标…」/「浏览项目图标…」/「清除」三个按钮 + 「当前: xxx」说明行，竖排 5 行约 90px）改为面板最左 **88×88 可点击缩略图列**——面上零按钮，点击即弹「选择图标」窗口（内置网格搜索 + 项目图标浏览不变，窗口内新增「清除」按钮回归默认图标，「当前」状态看缩略图本身）；同步删除「配置模板 / 基类 / 图标」三个区块标题（页签与字段名已表意）、字段标签列 200→112 给左列让宽、原常驻两行 Info HelpBox 移入「字段」页签 tooltip（hover 展开）。基础页总高 ~330px → ~120px；显示名净化、Class Name 生成后只读 + 改名流程、基类保护（清空回归 ConfigBase、未生成红底）均原样保留。缩略图内「无图标」标签每帧恒定绘制、仅按有无图标切换文案（IMGUI 控件集合一致性）。

- **枚举命名空间从「配置类命名空间」中独立为平级的 `{root}.Enum`（续命名空间统一到 root 派生）**：此前枚举与配置主类共用 `{root}.config`，用户希望枚举命名空间带 `.Enum` 以明确区分、且不在宿主代码里出现 `Generated`。现枚举命名空间改为 `{root}.Enum`（与 `{root}.config` 平级，均由「生成代码命名空间 root」派生），生成端 `ConfigEnumCodeGen` 与引用端（`ConfigTemplateCodeGen.ResolveTypeName` / `CsTypeName` 的 `using` 注入）一并切换；Settings 的 CodeGen 分组新增「枚举」一行单独显示。特意平级而非 `{root}.config.Enum` 子级——配置资产过滤器（`ConfigDataTree` / `ConfigExportService` / `ConfigIdService` 的 `type.Namespace.StartsWith(ConfigCodeNamespace)`）用前缀匹配识别配置类，子级会被误当成配置类去导出/收集。`CleanStaleNamespaceFiles` 的保留判定同步纳入枚举命名空间。

- **「宿主禁止手改框架生成物」立为铁律（`AGENTS.md` §3 新增 bullet + §0 传播契约扩展）**：凡由 HYC 生成器产出的代码文件——配置门面 `ConfigManager.cs`、Blob 结构 `Blob/Cfg{Type}.cs`、Blob 构建器 `Editor/Blob/{Type}BlobBuilder.cs`、加载 System `{Type}BlobSystem.cs`，以及行为树 / 属性 / 组件绑定等生成文件（识别特征：文件头 `<auto-generated>` 注释、位于 `ConfigDataSettings.OutputDir` 等生成输出目录）——**上游宿主（使用方工程）一律不得手动编辑**。要改必须回到源头（配置模板 / 枚举定义 / 生成器配置）经框架「生成代码 / Regenerate All Config Code」工具链重新生成；手改会被下次生成静默覆盖、且与框架 CodeGen 漂移，是配置 / 行为树 / 属性出隐性 bug 的来源。§0 传播契约新增该条，使用方 AI 须原样复制到宿主 `AGENTS.md`。唯一例外：框架公开 API 破坏性变更（如 ConfigManager→ConfigRegistry、Get→GetByID）后的**一次性迁移脚本**统一改写宿主生成物，迁移完成即恢复禁手改约束。

- **字段检查并入字段行：一个下拉三选一（二级菜单选级别）+ 模板编辑器切页全移除（`Editor/DataEditor/ConfigTemplateEditor.cs`）**：此前字段检查在独立的「字段检查配置」切页里配，且三个检查（非空 / 非0 / 范围）各自带独立级别下拉、互不排斥——「检查」与「字段」分居两页，改一个字段的校验要切页找行。现**整页移除**（`DrawChecksTab` 删除），检查内联到字段表每行的「检查」列：**一个按钮一个下拉**，点开 = 二级 GenericMenu——顶层 `不检查 / 非空▸ / 非0▸ / 范围▸`，后三项各悬停出子菜单 `Info / Warning / Error`（斜杠路径天然产子菜单；这里刻意利用 `/`，与「标签含 `/` 被误拆子菜单」的防御铁律相反相成）。**语义变更为互斥三选一**：同一字段同时只能生效一项检查，选「非0 · Warn」自动清掉「非空」「范围」——落盘仍写三个独立枚举字段（选中项写级别、其余置 `None`），序列化格式不变；历史存档里多项同时非 `None` 的遗留数据按 `非空 > 非0 > 范围` 优先级显示一项，用户下次选择时归零其余。**可选性按字段类型决定**（与生成器 `IsNumericField` / `SupportsNotEmptyField` 发射条件严格一致）：「非0」「范围」只对数值类型（Int/Long/Float/Double/Short/Byte/UInt/Decimal）有意义；「非空」只对**有真空态**的类型（字符串族 String/LocalizedKey/Addressable/AudioEvent、配置引用、Unity 对象族、行为树）有意义——**纯值类型（数值/布尔/枚举/结构体）永远有值，「非空」无从判起**，此前对 int 发射的 `data.X == default` 实为 `== 0`、与「非0」重复且语义错误。不支持的项在菜单里**根本不渲染**（不是置灰——从入口上就选不出无效组合）；字段被改成不支持的类型时已设的对应检查自动清除（`NormalizeChecksForType`，类型变更回调 `OnFieldTypeChanged` 联动）。生成器侧同步：`notEmptyCheck` 仅对 `SupportsNotEmptyField` 为真的类型发射（存量值类型遗留设置不再发射、按无效处理）；`isString` 分支补入 Addressable / AudioEvent（此前落到 `== default` 只判 null 不判空串，改用 `string.IsNullOrEmpty`）；**列表字段的非空改判 `== null || Count == 0`**——此前对 `List<string>` 发射 `string.IsNullOrEmpty(data.X)` 是生成代码 CS1503 编译错误（存量模板若给字符串列表配过非空，重生成即修复）。Min/Max **内联到主行**（此前藏在 ▶ 展开区、找不到入口）：选「范围」后才在检查列下拉右侧出现小宽 Min/Max（42px），未选时该格只有下拉按钮；`hasRange` 勾选被「范围」选择吸收（选范围=开、选其他=关），展开明细区的范围块删除（避免两处编辑同一值）。「检查」列随类型切换与导出设置复位走同一 `OnFieldTypeChanged` 钩子。**顶层切页自此全移除**——「导出」页（上轮已删）、「字段检查配置」页（本轮删）、「字段」页（只剩一页、页签失去意义）依次退场，模板编辑器现在 = 常驻头部区（图标/显示名/类名/基类）+ 一张字段表 + 底部常驻提示与按钮，无任何切页；`DrawTabHints` 更名 `DrawPageHints` 并收敛为 3 条静态提示（导出选项说明 / 检查列用法 / 资源与音频要点）。文档 11 篇「检查规则」章补「编辑器入口：一个下拉（互斥三选一）」小节、典型组合表「notZeroCheck + rangeCheck」行改为互斥表述。
- **配置模板字段「导出」列拆为「客户端导出」「服务端导出」两列 + 新增「不导出」模式（破坏性，`Runtime/ConfigTemplate.cs` + `Editor/DataEditor/ConfigTemplateEditor.cs` + `Editor/DataEditor/ConfigTemplateCodeGen.cs`）**：此前模板编辑器里「是否导出到某一侧」由单独的 `exportTarget`（`Client`/`Server`/`Both`）判定，「怎么导出」由每侧的 `clientExport`/`serverExport` 判定——**闸门与方式两处都要维护**，且字段页只能看到一个三态下拉、真正的 per-side 设置藏在「导出」页。现改为单一真源：每侧的下拉里都有 **`ConfigFieldExportMode.None`（「不导出」）**，选了它该侧产物就不含此字段；`exportTarget` 字段随之从 `ConfigTemplateField` 移除。字段页单列「导出」改为并排的**客户端导出 / 服务端导出**两列（与导出页同源、共用 `DrawSideExportPopup`，任选一处改），导出页两侧取消 `exportTarget` 闸门改为恒可编辑。codegen 侧 6 处 `MatchesTarget(f.exportTarget, …)` 统一换成 `IsExportedOnSide(f, forClient)`（= 该侧 `mode != None`），`MatchesTarget` 删除；「不导出」字段被过滤器排除，因此 `ExportFieldDeclTypeName` / `ExportFromValueExpr` 无需感知 `None`。下拉选项同步整改：**取消含义含糊的裸「直接导出」，一律写明类型名**（`直接导出(Int)` / `直接导出(string)` / `直接导出(Vector3)`…）；引用类型的「直接导出(整对象)」一并取消。默认值按字段类型自动落：值类型 → `Direct`（直接导出自身类型）；引用其他配置 → `Member` **取成员 `ID`**（含 `List<引用>`）；字符串/多语言 Key/AA 地址 → `Direct(string)`；音频事件 → `BlobString`；资源/对象 → `AssetName`。改字段类型或切换「列表」时两侧导出设置按新形态复位（类型未变则不复位，避免误清手改）；多语言 Key 切过去时服务端自动置「不导出」。历史存档里被移除的旧选项（如引用整对象）在下拉里显示为「(旧设置: Direct)」提示换掉，不静默伪装成首项。`None` 追加在枚举末尾（值 8），不动既有序号。**破坏性变更**：① `ConfigTemplateField.exportTarget` 字段移除——旧模板资产里的 `exportTarget:` 行被 Unity 忽略，曾设成 `Server`/`Client`（单侧导出）的字段升级后会变成两侧都导（默认 `Direct`），需重跑一次「重新生成全部配置代码」并逐表确认单侧字段改选「不导出」；② 引用字段默认的「整对象」直出不再提供，改为默认取成员 `ID`（标量、blittable，客户端 Blob 不再被可行性拦截）。`ConfigExportTarget` 枚举本身**保留**——它仍供枚举定义（`ConfigEnumDefinition.exportTarget` / `ConfigEnumCodeGen`）使用，与配置模板字段无关。同步更新 `ConfigNamespaceRuleTests` 三处（改用 `clientExport.mode = None` + `serverExport.mode = Direct` 保持「只导服务器」语义）与文档（11 篇「导出目标」章重写 + 模式表 8→9 种 + 新建默认值小节 + 字段表/典型组合/注意事项，02、10 篇相关行）。**收尾（同轮实测反馈）**：① 独立的「导出」切页**整页移除**（两列进字段页后它完全重复；原导出页 3 条 HelpBox 精简为 2 条移到字段页底部常驻提示，可行性红字汇总本就由顶部 `tplErrors` 公共区承载、不丢提示），`DrawExportTab` 删除；② 字段表**表头与内容错位修复**——此前所有内容列统一 `+20px` 让位展开箭头而表头不动，窄列下肉眼可见错位，现只让「字段名」列让位、其余列与表头严格对齐；③ 列宽重排（描述 0.12→0.15、类型 0.085→0.10、导出列 0.085→0.10），缓解类型名/导出模式文本截断。
- **模板编辑器字段表宽松化 v1（`Editor/DataEditor/ConfigTemplateEditor.cs`，原型 `Documentation~/prototypes/field-table-v1.html` 落地）**：上一轮把检查/导出全部并进字段行后，表格信息密度过高——Popup 文本竖排挤成一团、表头与首行「裸贴」无层次、只读行与可编辑行无视觉区分。按原型实施六项：① **表头深色带**（30px，`#1c1c1c` 深色主题 / 同档浅灰浅色主题 + 底部 1px 分隔线；表头文字比行文字暗一档），与数据行拉开层次；② **行高与控件整体放宽**（行 20→34px、控件 16→22px 并统一垂直居中、展开箭头与操作按钮同尺寸），Popup 文本不再竖排；③ **行装饰**（`DrawRowDecoration`：hover 高亮 + 行间发丝线——纯装饰绘制、不产生控件，IMGUI 每帧控件集合一致性不受影响）；④ **基类只读行整行置灰**（克隆 `EditorStyles.label`/`miniLabel` 缓存样式，绝对灰、深浅主题均可读），与可编辑行明确区分；⑤ **列宽重排**（名称 12% / 描述 18% / 类型 11% / 列表 4% / 客户端导出 12.5% / 服务端导出 12.5% / 检查列吃剩余且保底 140px / 操作列 74px 保底），导出列加宽治「直接导出(string)」截断；⑥ **检查列内部改用一套共用让步规则**（`CheckCellLayout`：下拉与 Min/Max 输入框同源计算，空间充足时 96+56×2、不足时输入框先收缩到 40、下拉保底 64），消除下拉与 Min/Max 各算各导致的错位；Min/Max 标签/间距提取为常量。操作按钮（↑/↓/×）改为 22px 并在操作列内居中。基类字段与自身字段之间的分割线由 1px 加强为 2px 中灰（上下各留白 3→5px）。检查下拉按钮文字按级别着色（克隆 `EditorStyles.miniPullDown`——3 参 `DropdownButton` 内部默认样式——仅替换文字色：Info 蓝灰 / Warning 琥珀 / Error 红，背景/边距/字体与不着色时一致）。

- **导出中止语义改「仅 Error 中止」+ 批量路径先查后写 + 全量导出补 ID 查重 + 批模式 Console 分流（`Editor/DataEditor/ConfigBaseExport.cs` + `ConfigExportService.cs` + `ConfigIdService.cs` + `BuildErrorWindow.cs`，破坏性）**：① **中止语义**——此前导出前检查 `errors.Count > 0` 即中止，Info/Warning 也拦截数据产出；现只有 Error 级中止（新增 `ConfigBaseExport.HasBlockingError`），Info/Warning 照常开错误窗口展示但不拦截（与导出前置检查语义一致）。**破坏性**：宿主持有 Info/Warning 级检查的配置此前导不出、现在可导出。② **批量路径先全量检查再统一写盘**——`ExportAllCore` 的 JSON 客户端路径原为「逐行检查→失败 return→否则写盘」交叉循环，第 N 行失败时前 N-1 行 JSON 已落盘（部分产物残留）；现拆两个循环，与 Blob 路径（先全查后统一写）、服务器路径同形态。③ **`CleanAndExportAll` 补 ID/GUID 查重**——此前只有 `ExportSingle`/`ExportFolder` 有，全量清理导出路径漏此关卡；且查重**排在清理旧 blob 之前**，用户取消时不留「旧产物已删、新产物未写」空窗。④ **批模式（CI）Console 分流**——`BuildErrorWindow.Report(errors, context)` 统一报告入口：交互模式开窗；`Application.isBatchMode` 下 `EditorWindow` 不渲染，改走 Console（Error→`LogError` / Warning→`LogWarning` / Info→`Log`）；`EnsureUniqueBeforeExport` 的三选一弹窗同理改逐条 `LogError` 并中止（此前批模式下 `DisplayDialogComplex` 不渲染会静默取消，CI 只看到「导出失败」看不到原因）。导出路径（单/目录/全量）与全量检查统一走 `Report`。doc12「四/五/七」章同步。

### Added

- **配置数据全量检查入口 `HYC Framework/Config/Check All Config Data`（新增 `Editor/DataEditor/ConfigCheckService.cs`，ns `HYC.Framework.Config.Editor`）**：全量导出前置检查——扫描配置根目录下全部配置资产，按类型实例化生成的导出类走 `ConfigBaseExport.Check` 链收集全部错误，**不落盘任何产物，纯检查**。含模板字段规则（非空/非0/范围/多语言 key）与 **ID/GUID 查重**（只读报告；重新派发对话框是导出前交互，不在这里弹）。流程：ProgressBar 逐类型进度 → 交互模式 Dialog 概览（错误/警告/提示计数）→ 开错误窗口看明细（**无错误也开窗**，让 Info/Warning 有地方看）；批模式（CI）走 Console。语义：只有 Error 级算失败，Info/Warning 仅展示。入口两处：菜单 pri 6（`MenuLayout.md` 结构图同步）+ 数据编辑器工具栏「检查」按钮（置于「全量导出」左侧，先检查后导出动线）。配套：`ConfigBaseExport` 新增公开 `Check(ConfigBase)` 包装（virtual `CheckData` 签名不变，生成的派生类无需随之重生成）；`ConfigExportService.TryCreateExporter` 由 private 转 public 供复用。

- **模板图标传播到 Unity 原生 Project 窗口（新增 `Editor/DataEditor/ConfigIconApplier.cs`，ns `HYC.Framework.Config.Editor`）**：模板 icon 此前只被数据编辑器自己的界面消费（检查器缩略图 / 数据树行 / 创建窗预览），Unity 原生 Project 窗口无感知——该模板生成的配置资产在 Project 窗口仍是默认 ScriptableObject 图标。现新增统一传播入口，把模板图标应用到**生成类型的 MonoScript（类级）**——该类型全部配置资产（Boss/Flyer/Player/Walker…）经类图标继承显示。**为什么只落 MonoScript**：`EditorGUIUtility.SetIconForObject` 官方语义只接受 GameObject / MonoScript，传 ScriptableObject 实例时图标会记到该实例的类上、同类全部资产共享（见 Fixed「图标泄漏到整个类」条）——不存在「单个模板资产自身的原生窗口图标」通道；模板自身的图标仅由框架自绘界面消费（数据树行 / 检查器缩略图读模板字段，逐模板生效）。持久化分两层——**自定义纹理**经 `MonoImporter.SetIcon` + `SaveAndReimport` 写进生成类 `.cs.meta`（`GetIcon()` 已是目标图标则跳过，不白触发重导入；清除图标以 null 恢复默认），跨会话 / 换机 / 进 VCS 有效；**内置图标**（内置纹理无 GUID，写不进 meta）为 session 级，由 `[InitializeOnLoad]` + `delayCall` 的验证式同步兜底（打开工程时 `GetIconForObject` 读回比对，不一致才设，已生效零操作）。即时生效点：保存模板 / 选完图标（`ConfigTemplateEditor`）、工厂创建 / 批量创建（`ConfigAssetFactory`）、复制粘贴落地（`DuplicateIdGuard.Flush`）、生成代码（`WriteFile` 末尾，持久化 + 应用一并做）。手动兜底菜单 `HYC Framework/Config/Apply Template Icons`（pri 5）——MonoScript 一步独立 try/catch 容错（生成脚本未编译时取 MonoScript 抛异常只记日志、不中断），应用后 `EditorApplication.RepaintProjectWindow()` 刷新显示，命中统计（模板数 / MonoScript 数）以对话框报告，便于定位「没设置」与「设置了不显示」两类问题。

- **模板字段「关联参数」条件显示（`Runtime/ConfigTemplate.cs` + `Runtime/ConfigVisibilityAttribute.cs`，ns `HYC.Framework.Config`）**：模板字段小三角展开区新增「关联参数」块——每条条件 = 左下拉选本模板（含继承链）一个 **bool/enum 标量字段** + 右侧控件（bool→勾选「要求真/假」；enum→`MaskField` 多选枚举值，≤32 个），可加多条、× 删除。语义：**多条 AND，全部满足该字段才在数据编辑器的配置面板绘制**；目标字段丢失/类型不符**视为满足（保持显示）**并在模板编辑器给黄字警告（配置面板不能因为目标字段被改名/删除就把字段吞掉）；不级联、不影响反射赋值与导出。数据流复用既有「模板标记→生成特性→编辑器读取」范式：`ConfigTemplateField.visibility`（`List<ConfigVisibilityCondition>`，新序列化类，带 `MatchesBool`/`MatchesEnum` 纯判断）→ 生成字段上的 `[CfgVisibleWhen(...)]`（bool/enum 两个构造重载，`AllowMultiple`）→ `GUITypeField.VisibleWhen` 缓存 → `GUIDrawer.CheckVisible` 求值（反射读目标对象当前值，命中即跳过 `DrawField`）。模板校验覆盖六类失效条件（未选目标/指向自身/目标不存在/目标为列表/目标非 bool-enum/enum 条件未选值），均只警告不阻断生成；无效条件在生成时不发射特性。enum 多选掩码按 Unity 官方语义实现（bit i ↔ 选项 i；全选返回 -1 写回全部值名，`MaskFieldGUI` 源码实证）。`AddEmptyField` 同步复位 `visibility`（防 `arraySize++` 复制上一条条件）。

- **配置资产「类型文件夹」自动归置 + 右键菜单动态化（`Editor/DataEditor/ConfigAssetLayout.cs`，ns `HYC.Framework.Config.Editor`）**：新建的配置/枚举/模板一律落到 `配置根目录/<类型短名>/`（`[CfgAsset("角色/角色配置")]` 的最后一段，即数据树 `[角色]` 那个前缀；模板→`配置模板`、枚举定义→`枚举`），文件夹不存在则逐级创建。`ConfigAssetFactory.Create/CreateMany`、`ConfigCreateWindow`（新增「创建位置」标签实时显示落点）、`ConfigTemplateCodeGen.CreateTemplateAsset`、`ConfigEnumCodeGen.CreateEnumAsset`、数据树与工具栏的全部创建入口统一收口；显式传 folder 的既有调用方式仍然尊重（程序化/AI 入口不受影响）。用户自建子文件夹、手动拖入一律不干预；**已归置资产被移出自己类型文件夹时，`ConfigAssetMoveGuard`（`AssetModificationProcessor.OnWillMoveAsset`）拦截并给出「不建议」提示**（类型文件夹内部移动/重命名/建子文件夹放行；Project 窗口与数据树拖拽两条路径都覆盖，数据树内拦截时弹窗展示提示语）。数据树文件夹右键菜单重写：模板文件夹不再出现不适用的「保存并导出内部所有」，改为按文件夹内容动态列出——「导出」**真子菜单**（GenericMenu 路径按 `/` 拆子菜单）内每种可导出配置类型一项「短名（N 个）」（N = 该文件夹内资产数，与 `ExportFolder` 同一过滤规则实时统计）+ 子菜单内分隔线 + 「导出全部」；枚举 / 模板作为顶级动态项单列（模板是生成代码不是导出，不进导出子菜单），三类皆无时列禁用提示。按类型导出走 `ExportAll` 整类型导出（单资产 `ExportCore` 对 Blob 只写一行，循环调会互相覆盖）。新增 4 个 EditMode 用例钉住布局契约（模板/枚举固定文件夹名、非配置类型不归置、类型文件夹拼在根目录下一层、空路径判定不抛）。

- **生成代码统一写盘 + 「自动生成」头壳 `GeneratedCodeFile`（`Editor/GeneratedCodeFile.cs`，ns `HYC.Framework.Editor`）**：包内所有代码生成器写 `.cs` 的**最底层入口**，两个职责——① 每个产出文件顶部套四行壳：IDE 识别的 `// <auto-generated>` 标签 + 中英文「请勿手工修改」声明 + 变更指引（改生成源后重新生成）；壳内**刻意不含时间戳/路径等易变信息**，否则「内容未变不重写」优化失效、每次生成都白触发重编译。② 内容未变则不重写、不触发 `ImportAsset`。此前 Config 模板生成链（主类/侧类型/Check/Editor/BlobBuilder/BlobSystem/Export 八个产物）与枚举生成器（生成 + 导出两处）**完全没套头**——人手改后下次生成静默覆盖，本次收口；Attr 三件套与 ComponentBinder 原有的三种不同风格 ad-hoc 头移除，禁改声明统一由壳承担（ComponentBinder 的过期文件清理识别同步兼容新旧两种文件头，过渡期不清不掉自家产物）。Talent 生成器（`#region USER` 区可手改，语义不同）与 BT 自定义节点脚手架（本就给用户填逻辑）保持原样。`ConfigTemplateCodeGen.WriteIfChanged` 实现下沉到本类、保留为兼容 shim（纯比对、不套壳）。新增 4 个 EditMode 用例钉住壳契约（含「壳内无当前年份/绝对路径」守卫）。

- **菜单 `HYC Framework/Config/Regenerate All Config Code`（pri 4）**：一键重生成全部配置代码。遍历 `LoadAllTemplates()` 调 `WriteFile`（覆盖写，保留各 `.cs` 的 `.meta` GUID，配置资产不掉脚本）；框架级基类（`generateCode=false`，如 `ConfigBase`）自动跳过并单列计数。带进度条 + 结果汇总对话框（生成/跳过/失败），单个模板异常不中断整批。用于字段类型变更、`ConfigBase` 移入框架等需全量重生成的场景，省去逐个模板右键。

- **配置侧类型/导出基类三件套（框架级手写，随包预编译）**：`ConfigBaseClient`（`Runtime/ConfigBaseClient.cs`，ns `HYC.Framework.Config.Client`）、`ConfigBaseServer`（`Runtime/ConfigBaseServer.cs`，ns `HYC.Framework.Config.Server`） 各承载 ID/GUID + `From(ConfigBase)`；`ConfigBaseExport`（`Editor/DataEditor/ConfigBaseExport.cs`，ns `HYC.Framework.Config.Editor`）为导出管线抽象基类。生成的 `XxxClient`/`XxxServer`/`XxxExport` 分别继承三者——与主类链构成对称的三条继承链，ID/GUID 经侧类型继承自动进入 JSON 导出产物。

- **模板导出可行性静态校验（生成前硬拦截，不捏样例，`Editor/DataEditor/ConfigTemplateCodeGen.cs`）**：解决「资源/对象字段（如 Sprite）用默认『直接导出』又选了客户端+服务器，服务器 JSON 无法序列化、客户端 Blob 落到 `default: int` 兜底编译报错」的坏代码问题。判定直接复用代码生成器自身的类型解析，永不漂移——客户端侧复用 `BlobElemInfoOf` 识别「落到 `default: int` 兜底」的不可 blittable 组合；服务器侧判定「直接导出」+ Unity 对象/不可 JSON 序列化类型（`IsJsonUnsupportedElementType`：资源/对象引用族 + Gradient/AnimationCurve，须随 `UnityTypeName` 同步维护）。两条都进 `Validate` 作为**硬错误直接阻断「生成代码」**，并在模板编辑器顶部红字 `tplErrors` + 导出页不可导侧 Popup 红底高亮 + 表下汇总红字提前暴露（带「改资源名/路径/AA地址/转字符串」的建议）；「保存模板」不受影响（草稿可存）。`GetExportFeasibility` / `ExportFeasibilityMessage` / `CollectExportFeasibilityErrors` 为唯一判定入口，返回用元组不新增类型。覆盖资产/对象/Gradient/曲线/Rect 系/层遮罩/配置引用整对象/Decimal/Char 等 Direct 组合；合法 int/enum、`Vector*`/`Color*`/`Quaternion` 等 blittable 结构、以及一切转 string/取成员/资源名路径地址模式  均判为可导，无误伤。

### Fixed

- **样例 ① 两半屏只有清屏色、一点几何都不渲染（`Samples~/HYCSimple/Cinemachine/SeparateWorldsDemo.cs`，已随样例改写消失）**：`BuildRig(..., k_LayerA, ...)` 把**层号 28** 当成 cullingMask 传给了 `Camera.cullingMask` —— 而那是**掩码**，`28` = `0b11100` 指的是层 2/3/4，于是两台相机把所有内容都剔掉：画面上只有各自的清屏色（左黑右紫），**不渲染任何几何，也不报任何错误**，极易被判成「渲染坏了」。正确写法是 `1 << 28`。新版样例改用 `~(1 << 5)`（除内置 UI 层外都看），并把这条写进 58 号坑 33 / 59 号坑 3 / 样例 AI-NOTES 雷区 2。

- **接缝合成画面整幅上下颠倒（`Runtime/Cinemachine/CinemachineSeamCompositor.cs` + `Resources/HYC/SeamComposite.shader`，根治）**：合成画在 `ScreenSpaceOverlay` Canvas 的 `RawImage` 上，UI 四边形的 UV 与 RT 内容**同向**（`RawImage` 直接显示 RT 本来就是正立的），所以**不需要**再翻一次。原实现按 `SystemInfo.graphicsUVStartsAtTop` 在 D3D/Metal 上补了一次 `1 - v`，Windows 上结果就是整幅画面上下倒过来，而接缝位置因为用的是**未翻转的视口空间**反而仍然正确 —— 「画面倒了但切线位置对」这个组合就是它。现在改为 `Compositor.FlipY` 属性，**默认 0**；只有自己 `Graphics.Blit` 的自定义后端才按需设 1。

- **HYCSimple 输入示例 CS8156（`Samples~/HYCSimple/Input/SampleInputReaderSystem.cs`）**：`ref readonly var ui = ref uiArr[i]` 编译报 `CS8156: An expression cannot be used in this context because it may not be passed or returned by reference`。根因是 **`NativeArray<T>` 的索引器在 Unity 里是按值返回的**（`public T this[int index]`，见 2022.3 `UnityCsReference/Runtime/Export/NativeArray/NativeArray.cs`），拿不到 `ref`；这一点和 `BlobArray<T>` / `DynamicBuffer<T>` / `NativeList<T>`（那几个确实是 `ref T this[int]`）不一样，容易顺手写错。改为按值拷贝（示例每秒最多打两行日志，结构体拷一份无所谓）。

- **导入 HYCSimple 后打开示例场景全是 "Missing (Mono Script)"（`Editor/Samples/HYCSimpleSampleImporter.cs`，根治）**：`CopyDirectory` 原来**故意跳过 `.meta`**（"交给 Unity 现生成"），对纯代码样例没问题，但样例里的 `.unity` 场景、prefab 是按 **GUID** 绑定脚本的——场景 YAML 里 `m_Script: {fileID: 11500000, guid: 77d594ec…}` 的那个 GUID 就写在 `SeparateWorldsDemo.cs.meta` 里。跳过 `.meta` ⇒ Unity 给拷过去的脚本重新发 GUID ⇒ 场景里每个 MonoBehaviour 变成 Missing、Inspector 空白、运行时什么都不发生，**而且不报任何编译错**，只能靠肉眼发现。现改为**连 `.meta` 一起拷**，附带好处：每次重导后 GUID 保持稳定，宿主对样例资产的引用不会因为重导而失效。（`Assets/Samples/…` 官方 PM 落点同理受益。）

- **`HYC Framework/Input` 菜单掉到 `Samples` 之后（`Editor/Input/InputComponentGeneratorMenu.cs` + `Editor/MenuLayout.md` + `scripts/verify-gate.sh`）**：`[MenuItem("HYC Framework/Input/Generate Input Components")]` 漏写 priority，而 **Unity 的默认 priority 是 1000（不是 0）**，于是 `Input` 分组被排到 `Settings(200)` / `Samples(210)` 之后，且与前一项差远 ≥ 11 自动多出一条分组线，看上去像"掉队的孤儿分组"。补 `priority = 25`（夹在 `UI` 20-22 与 `Localization` 30 之间，档内相邻差 3 / 5 ⇒ 不画线），归回内容制作档①。同时修正 `MenuLayout.md` 里"没写 priority 的项默认为 0"这个错误结论（真值 1000），并在 `verify-gate.sh` 新增第 8 项「HYC 菜单项必须显式给 priority」静态检查（解析 `[MenuItem]` 实参列表，validate 函数豁免、注释掉的示例豁免），防止同类漏写再次静默腐化；顺带让该脚本在缺 python 时**显式报错退出**，而不是让依赖 python 的三项检查静默 PASS（假绿）。

- **检查错误窗口「单击定位」是死代码（`Editor/DataEditor/ConfigTemplateCodeGen.cs`）**：生成的 `XxxConfigCheck` 里 5 处 `new CheckError(null, ...)` 的 Asset 恒为 null（连 `data` 都不传），而 `BuildErrorWindow.LocateError` 首行 `if (error.Asset == null) return;` → 单击错误项永远无反应，doc12 写的「单击→自动定位」描述的是意图不是现状。现生成码改传 `data`（「数据为空」分支 `data` 本身为 null，无资产可定位，语义不变）——单击导航真实复活：树里选中资产 + 字段高亮 1.5s。**宿主需重生成配置代码**（`Regenerate All Config Code`）后生效。

- **服务器 JSON 导出 Unity 对象字段自引用崩溃 + 这些类型服务器侧强制「不导出」（`Editor/DataEditor/ConfigTemplateEditor.cs` + `Editor/DataEditor/ConfigTemplateCodeGen.cs` + `Editor/DataEditor/ConfigBaseExport.cs`，根治）**：服务器 JSON 导出时，字段类型若是 Unity 对象（Sprite/Texture2D/GameObject=Prefab/AudioClip/Material/Mesh/PhysicMaterial/Font/Shader/TextAsset/Object/AnimationClip/AnimatorController）或不可 JSON 序列化的 Color/Color32/Gradient/AnimationCurve，Newtonsoft 遇到 `gameObject` 自引用循环直接抛 `JsonSerializationException: Self referencing loop detected`（堆栈落在 `ConfigBaseExport.WriteJson → ExportAllCore → CleanAndExportAll`），整批服务器数据导出失败。修复三层：① **服务器侧下拉禁选**——`BuildExportOptions(f, client=false)` 对这些类型**只返回「不导出」一项**，且 `DefaultExportMode(type, client=false)` 默认即 `None`，从源头杜绝用户把 Unity 对象字段配成服务器「直接导出」（新增 `IsServerUnsupportedType`，与生成期的 `IsJsonUnsupportedElementType` 保持同一集合）；② **生成期可行性同步**——`IsJsonUnsupportedElementType` 扩到 Color/Color32，历史存档若残留「直接导出」仍被 `CollectExportFeasibilityErrors` 红字拦截并给「改回不导出」的引导（不再建议无效的资源名等选项）；③ **运行期导出容错兜底**——`WriteJson` 改用 `JsonSerializerSettings { ReferenceLoopHandling = Ignore, Error = 跳过并告警 }`，即使遗留生成产物里仍含 Unity 对象字段，也只跳过并 `LogWarning`、不再拖垮整文件导出。客户端行为不变（资源类型仍走资源名/路径/AA地址、Color 等仍按原 Blob/转字符串）。文档 11/12 同步。

- **命名空间 root 切换后「一生成就报 CS0246、且重新生成也好不了」死循环（`Editor/DataEditor/ConfigTemplateCodeGen.cs` + `Editor/DataEditor/ConfigDataWindow.cs` + `Editor/DataEditor/ConfigTemplateEditor.cs`，2026-10-15 线上事故根治）**：改「生成代码命名空间 root」后重新生成，产物里混入失效命名空间（`using HYClub.config;` 之类）→ CS0246 → 编译不过 → Unity 里加载的仍是上一次成功编译的旧程序集 → 再生成依旧反射到旧命名空间类型 → 永远出不来。根因是四处「漏生成/乱反射」：① Reference 字段按模板资产里**存储的 pick 时 Assembly-qualified 全名**反射（`Type.GetType` → `usings.Add(type.Namespace)`），root 切换后反射命中的是旧程序集的旧命名空间，失效 using 直接写进新文件；② 「Regenerate All Config Code」只遍历模板、**不含枚举**，枚举文件永远停在旧命名空间（`ActorKind` 等批量 CS0246 的来源）；③ Blob 三件套被 `ClientFormat == 1` 门挡住，非 Blob 格式下旧 Blob 文件不重生成了也不删；④ `XxxConfigEditor.cs` 「已存在则不覆盖」，命名空间切换后永久钉在旧值、`[CfgEditor]` 指向失效类型。修复：① Reference 字段改**确定性解析**——短名命中某 `generateCode` 模板（= 生成类）时按「短名 + 当前命名空间」零反射构造（侧类型所需 using 一并派生），编译失败期间也能正确生成，直接破死循环；手写 `[CfgAsset]` 类（无对应模板）仍按真实命名空间（当前 ns 重建优先、存储全名兜底），不误伤；`CsTypeName`/`MemberTypeOf` 同步不信旧命名空间；`Validate` 补引用存在性校验（生成期清晰报错，替代「编译期 50 个错」）；② Regenerate All 增加枚举批量重生成（`ConfigEnumCodeGen.WriteFile`），汇总计数；③ 非 Blob 格式（或无客户端导出字段）时删除残留 Blob 三件套（含旧位置文件），Blob 格式正常重生成；④ `XxxConfigEditor.cs` 改**始终覆盖**（文件头壳本就禁手工改，「不覆盖」与头壳自相矛盾），自定义引导改为另建编辑器文件；⑤ Regenerate All 末尾**清理旧命名空间残留生成文件**（`CleanStaleNamespaceFiles`：扫输出目录下带「自动生成」头、命名空间不在当前 root 派生范围的 `.cs`，连 `.meta` 删除；手写文件一律不碰）；⑥ 模板编辑器 UI 的引用解析统一走同一 helper，root 切换后不再误显「引用:未选择」。新增 6 个 EditMode 用例钉住契约（旧命名空间不泄漏 / 短名剥离 / 全名重建 / 手写类不误伤 / 引用缺失报错）。**破坏性**：`XxxConfigEditor.cs` 曾被手工扩展过的工程，重生成会以标准内容覆盖（头壳早已声明禁改）；切换过 root 的工程请跑一次 Regenerate All 自愈。

- **HYC Settings 未显示全部生成产物命名空间 + 旧版枚举残留清不掉（本轮线上事故收尾，`Editor/HYCEditorSettingsWindow.cs` + `Editor/DataEditor/ConfigTemplateCodeGen.cs` + `Editor/DataEditor/ConfigDataWindow.cs`）**：用户重生成后仍见旧命名空间相关编译错，且 HYC Settings 的 CodeGen 分组只显示了「配置代码 / BT 节点」两行，看不到全部生成产物的真实命名空间，无法核对宿主引用是否对齐。修复：① Settings 的 `DrawGeneratedNamespaceRootSection` 补全全部 6 个真实落点——`{root}.config`（主类/枚举）、`{root}.config.Client`、`{root}.config.Server`、`{root}.config.Editor`、`{root}.config.Blob`、`{root}.BT.Nodes`，并加提示「宿主手写代码引用须与此一致」；控件集合全无条件绘制（IMGUI 一致性铁律）。② `CleanStaleNamespaceFiles` 新增 `relaxHeaderForEnums` 参数：`Regenerate All` 调用传 `true`，对框架独占的枚举输出目录（`ConfigEnumCodeGen.EnumsOutputDir`）放宽为「不依赖 `<auto-generated>` 头壳」——旧版生成器产出的枚举（无头壳、命名空间停在旧 root，如 `使用方工程.Generated`）此前会被头壳判定漏清，现一律清理；其余子目录仍保守只看头壳、不碰手写文件。**分工**：用户截图里命名空间为 `使用方工程.Generated`、且无头壳的枚举位于宿主 `Assets/Scripts/...` 内，属宿主手写枚举而非框架 OutputDir 产物，按用户「宿主被污染代码自己改回」的分工，不归框架清理——框架只负责自身 OutputDir 下的生成物。

- **「选择图标」窗口图标网格无滚动条 / 列宽不随窗口自适应（`Editor/DataEditor/ConfigIconPicker.cs`，ns `HYC.Framework.Config.Editor`）**：内置图标网格原来全部用绝对坐标 `new Rect(...)` 手动绘制，`BeginScrollView` 内没有任何 GUILayout 元素向滚动视图贡献内容高度——滚动条永远不出现，一屏放不下的图标被直接裁剪；且列数写死 6，窗口拉宽右侧大片空白、拉窄格子被压扁。修法分两层：① 网格改为「`GUILayout.Box(GUIContent.none, GUIStyle.none, Width, Height)` 占位 → `GetLastRect()` 取精确格区 → 手动绘制」——占位框向滚动视图贡献真实高度（滚动条恢复），格区尺寸不随布局拉伸；列数按窗口宽度实时分档（可用宽预留垂直滚动条位，列数 = `floor(可用宽/100)` 下限 2，**格子等分填满可用宽度**——整行无剩余空间，`GUIStyle.none` 的 `stretchWidth` 无处可拉伸，拉宽拉窄格子都保持精确）；② 布局改三段式——顶部搜索框 / 中部图标网格（`BeginScrollView` 占满剩余高度）/ **底部独立按钮栏**（`EditorStyles.helpBox` 分栏：「或选择项目内图标:」+「浏览项目图标…」+「清除」右对齐），替代原先挤在顶部的按钮行。顺手补悬停高亮（`EditorGUI.DrawRect` 半透明白，60+ 图标的网格无悬停反馈难定位）与图标名称格内居中（缓存 `MiddleCenter` 样式）。Unity 没有内置的编辑器图标选择器（`ShowObjectPicker` 只选项目资产、不列内置图标），故修自家窗口而非换通用窗口。

- **「选择图标」窗口重复 Close 触发 `Destroying object multiple times`（`Editor/DataEditor/ConfigIconPicker.cs`，ns `HYC.Framework.Config.Editor`）**：在 ObjectPicker 里选中项目图标 / 点窗口 ✕ 关闭后，Unity 报 `Destroying object multiple times. Don't use DestroyImmediate on the same object in OnDisable or OnDestroy`（调用栈：`EditorWindow.Close` ← `SafeClose` ← `HandleObjectPickerClosed` ← `OnGUI` ← `ContainerWindow.InternalCloseWindow`）。根因两层：① `ObjectSelectorClosed` 事件在同一关闭周期内会被重复送达——OnGUI 处理选中并 `Close()`，Unity 随后的 `InternalCloseWindow` 关闭流程中又 pump 一次 OnGUI，事件二次送达导致二次 `Close()`（二次 `DestroyImmediate`）；② **Unity 自身发起的关闭**（点窗口 ✕）不经我们的代码，`mClosing` 标志无从置位——关闭流程内的 OnGUI pump 里积压的 picker 事件首次送达即调 `Close()`，打在正在销毁的对象上。修法三处：① picker 关闭事件只处理第一次（`mPickerHandled` 一次性标志，取消选择同样置位；每次 `PickCustom` 重开前重置，不影响再次浏览）；② 所有关闭入口（选中内置图标 / 选中项目图标 / 清除 / Escape）统一走 `SafeClose()`；③ `SafeClose` 不再同步 `Close()`，改为挂 `EditorApplication.delayCall` 推迟到关闭流程外执行，且执行时先过 Unity 伪 null 判空（窗口已销毁则跳过）——同步 Close 打在 Unity 关闭流程内必炸，推迟 + 判空两条一起才同时覆盖「事件重复送达」与「Unity 发起关闭」两种路径。

- **配置模板图标「三处显示对不上」（数据树 / `.cs.meta` 类型图标 / Unity Project 窗口 session 图标，`Editor/DataEditor/ConfigTemplateEditor.cs` + `Editor/DataEditor/ConfigIconApplier.cs`，ns `HYC.Framework.Config.Editor`）**：同一模板的图标在数据编辑器数据树、Unity Project 窗口、配置资产（Boss/Flyer/Player/Walker…）三处互不一致——数据树里全是 bomb、Project 窗口模板多为默认蓝图标、角色配置资产却是宇航员图标。根因是三处读的是三个**不同步的数据源**且更新时机错位：① 数据树行图标读模板字段（`ConfigTemplateIcon.Resolve(tpl)`）；② 配置资产类型图标读 `.cs.meta` 的 `MonoImporter.icon`（与数据树类型图标同源）；③ Unity Project 窗口显示 `EditorGUIUtility.SetIconForObject` 的 **session** 图标（Unity 官方明确 won't persist，域重载 / 重启即丢）。旧实现里：picker 回调只写内存字段、不调 `ApplyForTemplate`（数据树与 Project 窗口都不刷新，且自定义纹理永不落地 meta）；`PersistForTemplate`（写 `.cs.meta`）只在「生成代码」时跑（meta 过期，数据树类型图标 vs Project 窗口 session 图标分裂）；`SaveInternal` 不刷 meta、不刷数据树。修复统一提交入口：① 新增 `CommitIconChange()`——picker 选中 / 清除共用，先把序列化属性落盘（`ApplyModifiedProperties` + `SetDirty` + `SaveAssetIfDirty`），再 `ApplyForTemplate` 即时应用三类对象 session 图标、`PersistIconDeferred` 经 `EditorApplication.delayCall` 推迟 `SaveAndReimport` 写 `.cs.meta`（推迟避开 picker 关闭 / 域重载打断当前交互）、`mWindow?.RefreshTree()` 立即刷新数据树行图标；② `SaveInternal` 在原本 `ApplyForTemplate` 之后补 `PersistIconDeferred(tpl)` + `RefreshTree()`；③ 自定义纹理分支额外清 `iconBuiltInName`、内置名分支清 `iconCustom`，避免双值歧义。现选图标 / 保存模板一次性把三处全部更新。注：怪物模板曾中途从 bomb 切到 Caveman 头像 + `AnimationClip Icon`，旧 `.cs.meta` 仍留过期 bomb 即「三处各显各的」的典型表现；刷新后 meta 与 session / 字段收敛一致。（用户原疑「sd 工程设置 icon 的代码」，已全工程 grep `SetIconForObject`/`MonoImporter`/`IconContent` 在宿主 `Assets` 下零命中——所有图标行为均来自本框架 `ConfigIconApplier`，问题在框架自身三数据源不同步，而非与 sd 实现对不上。）

- **`SetIconForObject` 传 SO 实例 → 图标泄漏到整个类（「设置一个模板图标，所有模板 + ConfigBase 全变了」，`Editor/DataEditor/ConfigIconApplier.cs`，ns `HYC.Framework.Config.Editor`）**：给「角色」模板设置图标后，数据树里全部模板行与检查器「基类模板」字段（ConfigBase）一起变成该图标，只有该模板自己的配置资产显示正确；此前一轮「ConfigBase 变 bomb」实为同一泄漏（当时角色模板上选的是 bomb），并非数据被写坏——全部模板资产的 icon 字段磁盘取证为空，泄漏发生在显示层。根因（Unity 2022.3 官方文档实证）：`EditorGUIUtility.SetIconForObject(obj, icon)` 的 `obj` **只接受 GameObject 或 MonoScript**；传 ScriptableObject 实例时 Unity 把图标记到该实例的类 MonoScript 上，**同类全部资产共享**（论坛同款案例：「The icon is set on the MonoScript, so it's shared between all instances of the same class」）。旧实现「① 模板资产自身 `SetIfDifferent(tpl, tex)`」即触发此语义——模板资产全是 `ConfigTemplate` 一个类，任一模板设图标 = 整类设图标；「② 逐配置资产循环」与「③ MonoScript」实际是同一通道（实例调用也落到类上），纯冗余。修复：`ApplyCore` 只保留 MonoScript 一步（类级恰好就是「模板图标 → 该模板全部配置资产」的期望语义），删除 ①② 两步与 `syncAssets` 参数；`ApplyForAsset`（工厂创建 / 复制落地）改走同一 MonoScript 通道；模板资产自身的图标回归框架自绘界面（数据树行 / 缩略图读模板字段）。session 泄漏不跨域存活，本修复重编译（域重载）后 ConfigTemplate 类图标自动恢复默认，无需手动清理。

- **框架/基类模板（`generateCode=false`）不参与图标传播（`Editor/DataEditor/ConfigIconApplier.cs`，ns `HYC.Framework.Config.Editor`）**：`ApplyCore` 入口按 `generateCode` 数据驱动跳过框架/基类模板（与 `WriteFile`、`Regenerate All` 的跳过规则同源），`Apply Template Icons` 菜单的命中计数同步排除，统计口径不失真。基类模板没有生成类型与配置资产，传播无意义；其 icon 字段在模板编辑器内仍可查看与修改（只影响数据树行 / 检查器缩略图自家显示）。

- **配置资产「移出类型文件夹」守护静默失效（`Editor/DataEditor/ConfigAssetLayout.cs`，ns `HYC.Framework.Config.Editor`）**：`ConfigAssetMoveGuard.OnWillMoveAsset` 旧实现返回 `string` 的签名在 Unity 2022.3 已不被 `AssetModificationProcessor` 回调分发器识别，导致守护**既不拦截也不弹窗**（实测在自定义数据树拖拽移动到别的文件夹无任何提示）。改为官方 `AssetMoveResult` 枚举签名——返回 `FailedMove` 取消移动、`DidMove` 放行；判定逻辑收敛到新增 `ConfigAssetLayout.ShouldBlockMove`（Project 窗口 / 数据树两条路径共用，语义一致、无漂移）。  现在两条路径都会弹「不建议移动」对话框（含「仍然移动」覆盖选项）；数据树内改为由 `MoveAsset` 触发守护、用 `GuardPrompted` 标记避免重复弹窗，并移除原来会二次触发守护的 `AssetDatabase.ValidateMoveAsset` 预检。

- **数据配置树「新建文件夹重命名后刷新还原 / 出现重复目录」（`Editor/DataEditor/ConfigDataTree.cs`，ns `HYC.Framework.Config.Editor`）**：在左侧列表对刚建的空文件夹（或任意文件/文件夹节点）重命名后，原目录残留、刷新后还原成旧名，甚至磁盘上出现新旧两个目录并存。根因分两层：① `AssetDatabase.RenameAsset` 文档明确只支持 **asset file**，对文件夹调用虽返回空（成功）但实际不做任何操作（实测）；② 之前用 `System.IO.Directory.Move` 虽能搬目录，但**不会移动文件夹的 `.meta` 文件**（GUID 真正来源），资产数据库因此损坏。修法：`ApplyRenameCore` 区分文件与文件夹——**文件**仍用官方 `AssetDatabase.RenameAsset(path, newName)`（自动处理 `.meta`）；**文件夹**改用 `UnityEditor.FileUtil.MoveFileOrDirectory(path, newPath)` 搬目录，并**再搬一次 `path + ".meta" -> newPath + ".meta"`**，GUID 保持不变。这是「搬家/改名」不是「新建+删除」，旧目录内容会完整搬到新目录。仍由 `EditorApplication.delayCall` 调度到 `RenameEnded` 回调外执行，成功后 `AssetDatabase.Refresh(ForceSynchronousImport)` + `Reload()` 重建树；保留 `SkipNextProjectChangedReload` 标记（`ConfigDataWindow.OnProjectChanged` 据此跳过一次自动 `Reload`，防刷新竞争读到中间态）。新增重命名前后诊断日志（GUID 映射 + 目录与 `.meta` 磁盘存在性），让行为可在 Unity 日志中一次性坐实。`RenameEnded` 用 `args.newName == item.displayName` 判定取消 / 无变化（此 Unity 2022.3 的 `RenameEndedArgs` 无 `accepted` 字段，Esc 取消时 newName 回退为原名，空名由 `ApplyRenameCore` 的 null/empty 守卫兜底）。`ConfigAssetMoveGuard` 不拦截此类改名：它只拦「已归置 `.asset` 被移出自身类型文件夹」，文件夹重命名与同目录文件改名（`ShouldBlockMove` 判定目标仍在类型文件夹内）均放行。

- **数据配置树拖拽资产到文件夹无响应（`Editor/DataEditor/ConfigDataTree.cs`，ns `HYC.Framework.Config.Editor`）**：用户把 `[掉落]` 类型配置从 `道具` 文件夹拖到新建的 `掉落` 文件夹时，放下后资产没有移动。根因分三层：① `HandleDragAndDrop` 计算目标路径时用了 `Path.Combine(dropPath, Path.GetFileName(dragPath))` —— 在 Windows 上 `Path.Combine` 会插入反斜杠，产出 `Assets/ConfigData/掉落\Drop_Xxx.asset`；② 即便路径修成正斜杠，`AssetDatabase.MoveAsset` 在 TreeView 拖拽回调的事务内调用仍会**返回成功但不落盘**——这与 `RenameEnded` 回调内直接调用 `RenameAsset`/`MoveAsset` 的现象同根；③ 把 `MoveAsset` 推到 `EditorApplication.delayCall` 后仍然不落盘，说明此上下文/Unity 版本下 `AssetDatabase.MoveAsset` 对这批资产就是假成功。修法：① 目标路径改为 `dropPath + "/" + Path.GetFileName(dragPath).Replace("\\", "/")`；② 抽 `ApplyMoveCore`，把 `AssetDatabase.MoveAsset` 换成 **`FileUtil.MoveFileOrDirectory(dragPath, newPath)` + `FileUtil.MoveFileOrDirectory(dragPath + ".meta", newPath + ".meta")`** 做真文件系统搬家；③ 手动复现 `ConfigAssetLayout.ShouldBlockMove` 弹窗（FileUtil 不触发 `AssetModificationProcessor`，不会自动走 `ConfigAssetMoveGuard`），保持与 Project 窗口一致的「不建议移动」守护语义；④ 套 `SkipNextProjectChangedReload` 并调 `AssetDatabase.Refresh(ForceSynchronousImport)` + `Reload()`；⑤ 祖先循环里的 `Path.GetDirectoryName` 归一化为正斜杠。`ConfigAssetMoveGuard` 对此场景本就不拦截（资产原在 `道具`，不在其类型文件夹 `掉落` 内，移入 `掉落` 是归置而非移出）。

**框架级 ECS 引导基类 `FrameworkBootstrapBase`（`Runtime/FrameworkBootstrapBase.cs`）**

- 游戏写一个 `sealed class XxxBootstrap : FrameworkBootstrapBase` 即可获得「开箱即用」的框架世界，
  无需自己拼组 / 挂 UIManager / 挂 player loop / 设步长。基类负责：跨端预取协程
  （`StreamingAssets.PreloadAsync`）、建 World、**标准自动装配**（三大根组 + Begin/EndECB +
  `UpdateWorldTimeSystem` + HYC 阶梯组 + 配置 Blob 系统自动 `OnCreate→Load` + `BTInterpreterSystem` +
  所有未标 `[DisableAutoCreation]` 的系统）、创建并挂接 `UIManager`/`UIGroup`、固定步长
  （`RateUtils.FixedRateCatchUpManager`）、UI 前置（EventSystem + 透视 UI 相机 + 默认 UI 导航热键资产）、
  挂进 player loop。
- 子类只实现 `RegisterSystems`（`[DisableAutoCreation]` 玩法系统 / 需配置的系统 / 桥接）、
  `Configure`（一次性接线）、`OnWorldCreated`（物理层等世界定制）；策略可用
  `WorldName` / `FixedStep` / `EnableUI` / `EnableBT` / `AutoAssembleDefaultSystems` 调整。
- 自动装配即「配置系统自动化」来源：`XxxConfigBlobSystem` 无 `[DisableAutoCreation]`，
  随标准 ECS 默认世界初始化一并创建并入组，宿主无需逐个 `GetOrCreateSystemManaged`。
- `abstract` 基类不会被 Entities 的 `ICustomBootstrap` 自动发现（跳过 abstract），
  不会与游戏自有 bootstrap 冲突；`UIManager` 的 `[DisableAutoCreation]` 手动创建问题由此收口
  （`FrameworkModeBootstrap` 走 `GetAllSystems(Default)` 不含 `[DisableAutoCreation]` 系统）。

**跨端数据加载契约（PC / iOS / Android / WebGL 一套代码）**

- **`StreamingAssets` 平台抽象补全 Android**（`Runtime/Streaming/StreamingAssets.cs`）：
  新增 `IsAndroid` 与 `NeedsPreload`（= `IsWebGL || IsAndroid`）。
  Android 的 StreamingAssets 在 APK 压缩包内（`jar:file://`），`System.IO.File` 同样读不到——
  与 WebGL 同属"必须走 UnityWebRequest + 内存缓存"这一类，此前只判 `IsWebGL` 是漏的。
  `Config` / `BT` / `Loc` / `Audio` 的读取判据全部从 `IsWebGL` 切到 `NeedsPreload`。
  新增 `IsPreloaded` 供引导时序判断。
- **`BlobReader`（unsafe 收口）**（`Runtime/Streaming/BlobReader.cs`）：
  `BlobReader.TryRead<T>(byte[], version, out BlobAssetReference<T>)` 把「`MemoryBinaryReader` + `fixed`」
  这段 unsafe 解析关在框架 Runtime 程序集内（`allowUnsafeCode: true`）。生成的 `XxxBlobSystem` 与
  `BTBlobLoader` 改为调用它——**宿主工程无需开启 Player Settings 的 "Allow unsafe code"**。
- **异步引导入口**：`FrameworkBootstrap.InitializeAsync` 与
  `FrameworkModeBootstrap.InitializeAsync`——先 `await StreamingAssets.PreloadAsync()`
  再建 World，最后 `FrameworkLifecycle.EnsureBootDataLoaded()` 补加载入。
  PC / iOS 上预取是 no-op，**游戏层全平台调同一个入口即可，无需写平台分支**。
- **清单构建覆盖 Android**：`StreamingAssetsManifestBuilder` 由"仅 WebGL"扩为 WebGL / Android，
  打包时把 StreamingAssets（除 `aa/` 与 `.meta`）列成 `hyc_streaming_manifest.txt`。
- **本地化引导时序守卫**：`LocalizationBlobSystem` 的 `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`
  在 NeedsPreload 平台上若发现缓存未就绪会主动跳过并提示改用异步引导入口，
  避免读出一堆空数据后业务侧难定位。
- **`CfgAssetAttribute.Hide` + `CfgAssetAttribute.IsHidden(Type)`**：配置资产特性新增 hide 开关与静态判定。
  框架基础设施类型（模板 / 生成配置的基类 / 音频总览）自标 `Hide = true`，「配置创建器」与
  「配置引用」选择器据此过滤；用户创建的配置不填即默认显示。
- **行为树资产创建工厂 `BTAssetFactory`（`Editor/BT/BTAssetFactory.cs`）**：行为树资产（`BTTreeAsset`）的统一程序化创建入口，与 `ConfigAssetFactory` 平行。强制 `TreeId` 由工厂扫描工程内现有 `BTTreeAsset.TreeId` 派发唯一值，取代 `DateTime.Now.Ticks % 100000` 与 `[CreateAssetMenu]` 默认 `TreeId=0` 的撞车隐患（子树引用靠 `TreeId` 选树）。`Create(name)` / `CreateMany(prefix, count)`，可选 `withRoot` 预置 Root 节点；图编辑器「新建行为树」与菜单 `HYC Framework/BT/New Tree`（pri 12）均已改走工厂。TreeId 改以**本机 MAC 派生**（高 48 位机器 + 低 15 位本机段序号），跨机不撞、无需局域网发号服；旧的小号 TreeId 由扫描兜底。节点 ID（`BTNodeData.NodeId`）同样收口到工厂 `NextNodeId(tree)`（树内最小未占用正整数，必然唯一），外部 / AI 不得手填，原 `Guid.NewGuid().GetHashCode()` 不校验的写法已删除。

**复制资产自动重发号 `DuplicateIdGuard`（`Editor/DataEditor/DuplicateIdGuard.cs`）**：配置资产（`ConfigBase` 派生，走 `ConfigIdService`）与天赋树（`TalentTreeAsset.treeId`）在 Project 窗口 Duplicate / Ctrl+C-V / 跨文件夹拖复制后**自动重派发唯一 ID**，应用层无需记忆"别复制"。原理：借 `AssetModificationProcessor.OnWillCreateAsset` 捕获"新资产"路径（Unity 无 OnDuplicate 回调），导入完成后建一次「既有 ID 集」（排除本次新建的自己），新资产 ID 命中即**判定为复制→直接重派发**（O(1) 判定，不走全量查重），只动新资产、不误伤原件；工厂新建资产 ID 唯一不命中→跳过。另提供手动兜底菜单 `HYC Framework/Config/Reissue Duplicate IDs`（pri 3）与 `HYC Framework/Talent/Reissue Duplicate Tree IDs`（pri 51），复用 `FindIssues`/`Reissue` 同款查重逻辑修历史脏数据。

### Changed

- **`ConfigBase` 基类移入框架（`Runtime/ConfigBase.cs`，`abstract`）**：所有生成配置的默认基类（仅 `ID` / `GUID` 两个 `[ReadOnly]` 字段）随包预编译，不再由代码生成器往宿主工程吐出。`ConfigTemplate` 新增 `generateCode` 开关（默认 `true`）；框架模板 `FrameworkTemplates/ConfigBase.asset` 置 `false`，生成器 `WriteFile` 据此跳过该模板的主类代码产出（跳过逻辑数据驱动，不写死类名）。框架侧手写提供同名支撑类型：`ConfigBaseClient` / `ConfigBaseServer`（侧类型基类，承载 ID/GUID）与 `ConfigBaseExport`（导出管线基类）；派生配置的主类 / 侧类型 / 导出类分别继承三者，形成与配置链一致的三条继承链。宿主 `Assets/GeneratedConfigs/` 下旧 `ConfigBase*` 文件（含 `.meta`）应删除并在 Unity 重生成配置。
- **配置侧类型恢复继承链（撤回扁平化）**：`GenerateSideType` 的 `baseSideName` 不再因 `generateCode=false` 置空——链上直接基类存在即继承（宿主生成基类 → 同命名空间短名；框架级基类 → `HYC.Framework.Config.{side}.{Base}{side}` 全限定名）。派生侧类型只声明自身字段，ID/GUID 等基类字段经继承获得；`From` 平铺赋值全部导出字段不变（继承字段经派生引用可直接访问）。修复扁平化期间 `From` 给未声明字段 `r.ID`/`r.GUID` 赋值导致宿主 CS1061 编译不过的问题。struct 模式（`SideTypeIsStruct=true`）保持平铺（结构体不能继承）。
- **导出类改为薄子类，导出管线上收框架基类 `ConfigBaseExport`**：生成的 `XxxExport` 从 `static class`（约 126 行重复管线/类）改为 `ConfigBaseExport` 的非静态子类（约 55 行/类），只填类型相关钩子（`CheckData` / `CreateClientDto` / `CreateServerDto` / `ClientIsBlob` / `WriteClientBlob`）。基类负责：导出管线（检查→客户端→服务器→`AssetDatabase.Refresh`）、单实例/批量入口、JSON 落盘与目录规则、按 `ConfigType` 精确匹配的资产收集（派生类型的资产归它自己的导出类）。导出链与配置主类链一致（`XxxExport : [基类配置的导出类 :] ConfigBaseExport`）。`HYC.Framework.Editor.asmdef` 新增 `Newtonsoft.Json` 引用（基类用 `JsonConvert`）。
- **`ConfigExportService` 改实例化调用**：生成的 `XxxExport` 不再提供静态 `Export`/`ExportAll` 入口，Service 用 `Activator.CreateInstance(exportType, configType)` 实例化后调 `ExportCore`/`ExportAllCore`。原因：继承链上同名静态方法会让 `GetMethod` 产生歧义（`AmbiguousMatchException`）。旧版静态类（IL 层面 abstract+sealed）由 `IsAbstract` 识别并提示重新生成。行为保持不变：单实例客户端/服务器各写 `{ClassName}.json`（单对象），批量客户端逐资产写 `{asset.name}.json`、批量服务器写一个列表 JSON。
- **`XxxCheck` 改为只查自身字段**：基类字段由基类导出类的 `CheckData`（`base.CheckData` 向上链）负责，每层只查自己那层，避免分层继承后重复报错。`XxxCheck` 无其他调用方（仅 `XxxExport` 经 `CheckData` 使用）。
- **配置 Blob 落点收口为单一真值**：`ConfigDataSettings.BlobLoadPath` 改为由
  `BlobOutputDir` 派生（剥掉 `Assets/StreamingAssets/` 前缀），设置窗口的「运行时加载路径」
  变为只读展示。导出的落点从 `ClientExportDir` 改为 `BlobOutputDir`，并加校验：
  Blob 输出目录必须位于 `Assets/StreamingAssets` 内，否则导出直接报错返回。
  一次性迁移：旧版改过 `BlobLoadPath` 的工程，首次读取时按旧值反推 `BlobOutputDir` 并落盘。
- 生成的 `XxxBlobSystem` 不再输出 `using System.IO;` 与 `using Unity.Entities.Serialization;`
  （加载走 `StreamingAssets.ReadBytes` + `BlobReader.TryRead` 两次安全调用，文件内无
  `Path`/`File`/`MemoryBinaryReader` 用法，避免刷 CS8019）。
- `BTBlobLoader` 的 WebGL / Android 分支由内联 unsafe 解析改为调用 `BlobReader.TryRead`，
  框架内只保留一份 unsafe 实现。

### Removed

- **`StartupSetting` ScriptableObject（`Runtime/StartupSetting.cs`）**：原设计为
  「AA 加载 → entity object singleton → `UIManager.OnCreate` 读取」的启动配置载体，
  但生产端从未在框架/宿主接线，读取恒走 `catch` 兜底（配置静默失效）；且 10 个字段中
  6 个（`HotkeyIcons` / `HotkeyHoldThreshold` / `HotkeyStyle1~5`）在 HYC 无消费方
  （HotkeyManager 已重写，长按判定改注册时逐键 `holdTime`）。UI 适配 / 导航参数改由
  `UIManager.Setting`（static，唯一真源，**默认值不变**）承载，宿主持家在
  `FrameworkBootstrapBase.Configure` 钩子里改字段（static + 实时读，即时生效）；
  输入资产绑定走既有的 `BindHotkeyAsset` 覆盖钩子。将来若需数据驱动，把这些字段搬进
  `FrameworkSettings`（Resources 模式）即可，`UIManager.Setting` 作为真源不变。

### Fixed

- **「添加字段」复制上一行数据（配置模板编辑器，事故级 UX bug）**：`ConfigTemplateEditor` 的「+ 添加字段」用裸 `mFieldsProp.arraySize++`——Unity 对 `List<类>` 的 SerializedProperty 增容会**复制上一个元素**，新字段把上一行的类型 / 列表标志 / 读写标志 / 范围 / 三条检查规则 / 客户端与服务端导出设置（`mode`/`memberName`/`fixedStringSize`）全部带过来。事故形态：在 string 行后加字段，新字段直接就是 string；上一行若是 ToString / 资源导出模式，新加的 long 也被导出成 string，直接打包即错。现改为 `AddEmptyField()`：增容后把 16 个属性逐项写回 `ConfigTemplateField` 默认值（含两个嵌套导出设置子对象复位），名称默认 `newField`、与既有字段（含继承链）重名时递增后缀，避免生成即报「字段名重复」。Attr 属性目录 / 枚举值编辑器本就「插入后显式复位」，此为前提补齐。
- **「添加条目」复制上一行（ComponentBinder 表编辑器）**：同类根因——`ComponentBinderTable.Item` 是类，`_items.arraySize++` 把上一行 Name/Target/Component/Desc 全复制过来，新行直接重名（生成 binder 报 CS0102）且串绑。现增容后显式复位四项为空（Name 留空由用户填，行绘制红色提示；填了 Node 后自动取 Node 名兜底）。

- **`ConfigBase` 移入框架后的编译/编辑器收尾**：
  - `ConfigTemplateCodeGen.WriteFile(template, out error)` 的 `generateCode=false` 提前返回分支漏赋 `error` 即 `return true`，报 **CS0177**（out 参数未赋值）。已补 `error = null;`。
  - `IsGenerated` 仅查宿主 `.cs` 是否存在，会把框架级基类 `ConfigBase`（`generateCode=false`、宿主 `.cs` 已删）误判为「未生成代码」，在 `ConfigTemplateEditor`（基类链校验/红框）与 `ConfigDataTree`（" (未生成)" 后缀）误导用户去生成本就不该生成的基类。新增 `ConfigTemplateCodeGen.IsBaseReady(template)`：① 框架级模板（`generateCode=false`，随包预编译）恒就绪；② 宿主 `.cs` 已生成为就绪；③ 兜底反射——框架 Runtime 已编译出 `HYC.Framework.Config.{className}` 同名基类类型即就绪（即便 `baseTemplate` 误指向旧宿主副本也认定可用，让编辑器能「抓到」框架里的基类）。按类名在单域会话内缓存，避免重复扫程序集。上述基类检查点全部切换。
- **「配置创建器」/「配置引用」选择器列出框架基础设施类型**：`ConfigCreateWindow` 的 `[CfgAsset]` 类型扫描原本只按类型黑名单排除 `ConfigEnumDefinition`，漏掉 `ConfigTemplate`（模板）、生成配置的基类 `ConfigBase`（代码生成器给框架级模板也吐了 `[CfgAsset]`）与 `AudioCatalog`（音频总览）——三者都有专用创建入口（数据树右键「创建配置模板」/ 代码生成 / Audio Manager「创建总览」），不该由用户在这些界面创建。现改为声明式：新增 `CfgAssetAttribute.Hide`，基础设施类型自标 `Hide = true`；两个界面统一按 `CfgAssetAttribute.IsHidden(type)` 过滤（只认类型自身直接标注，继承链不算——避免基类藏掉派生配置）。代码生成器对 `FrameworkTemplates` 下的框架级模板吐 `Hide = true`。
- **生成的下发配置加载器要求宿主开 `/unsafe`（CS0227）**：跨端改造后生成的
  `XxxBlobSystem.Load()` 内联了 `unsafe { fixed { new MemoryBinaryReader(...) } }`，
  导致宿主工程（未开 "Allow unsafe code"）编译报 8 个 CS0227。现将 unsafe 收口至框架
  `BlobReader`，生成体与 `BTBlobLoader` 均改为安全调用；已同步修正宿主既有生成产物。
- `StreamingAssetsManifestBuilder` 缺 `using UnityEngine;` 导致 `Application` 报 CS0103。
- **git URL 安装时缺依赖报 CS0234**：`package.json` 此前只声明了
  `com.unity.addressables` 与 `com.unity.nuget.newtonsoft-json`，
  以 git URL 方式安装到宿主工程时 UPM 不会拉取 DOTS 全家桶，
  所有 Runtime 脚本报 `error CS0234: "Entities" does not exist in the namespace "Unity"`。
  现补齐 `dependencies`（版本与宿主工程实测组合一致）：
  `com.unity.entities 1.0.16` / `com.unity.burst 1.8.16` /
  `com.unity.collections 2.1.4` / `com.unity.mathematics 1.2.6` /
  `com.unity.inputsystem 1.7.0` / `com.unity.timeline 1.7.7` /
  `com.unity.textmeshpro 3.0.7` / `com.unity.ugui 1.0.0`。

### Added

**音频系统**（框架此前零音频代码，本次从零建链路）

- **统一门面 `Audio`**（`Runtime/Audio/Audio.cs`）：三后端共用一套 API
  （`Play` / `Stop` / `StopChannel` / `Pause` / `SetVolume` / `SetMuted` / `Dispose`）。
  切后端只换门面背后的实现，**业务代码与配置表零改动**。
- **后端契约 `IAudio`** + `AudioHandle` 句柄（`Runtime/Audio/IAudio.cs`）。
  新增后端（FMOD / 自研）实现此接口即可接入。
- **框架默认后端 `DefaultAudio`**（`Runtime/Audio/DefaultAudio.cs`）：
  Addressables 载 `AudioClip` + 池化 `AudioSource`。
  **Unity 原生与框架模式合并到这一份实现**（都走 AA），区别只在配置字段存什么。
  句柄**不拥有** AudioClip 引用计数 —— 加载后常驻缓存直到 `Dispose`，
  避免"第二次播同一音效要重新加载"的卡顿（与 UI 的 `Addressables.Release` 语义一致）。
- **Wwise 后端 `WwiseAudio`**（`Runtime/Audio/WwiseAudio.cs`）：**类体全部用 `#if HYC_WWISE` 包裹**，
  没装 Wwise 时编译出空壳、不引用任何 Wwise 类型，框架包本身无需 Wwise 依赖即可编译。
  未定义宏时所有方法明确 `LogError` 而非静默失败。
- **分组音量（数据驱动）**：原写死 `enum AudioChannel` 改为可配置 `FrameworkSettings.audioGroups`；
  类型层用 `readonly struct AudioChannelId`（包一层 int，隐式转换兼容旧 catalog/Blob 的 0~4）
  与 `class AudioGroupDef{int id; string displayName; float defaultVolume}`。`Master` / `Music` / `Sfx` / `Voice` / `Ui` 为默认 5 组（id 0~4）。
  实际增益 = `Master × 组音量`。设置界面可分音乐/音效等任意组调。
- **音频总览数据结构**（`Runtime/Audio/AudioCatalog.cs`）：
  `AudioCatalogAsset` 带 `[CfgAsset("音频/音频总览", 60, Unique=true)]`——
  与其他配置类型**完全同构**，出现在配置树里、可直接编辑。
  每条 `AudioEntry` 同时挂 `addressableKey`（clip 路径）与 `wwiseEvent`（Wwise 路径）。
  Blob 侧 `AudioCatalogRow` / `AudioCatalog` / `AudioCatalogBlobSystem`，
  产物落 `StreamingAssets/AudioBlob`，与 Loc / BT 的 Blob 管线同构。
- **音频管理窗口** `HYC Framework/Audio/Audio Manager`（priority 60，独立一档）：
  - **后端切换**：Wwise 选项按"装了没"+"宏有没有"点亮，两者缺一即置灰并显示对应指引
    （装了但缺宏 → 给"打开 Player Settings 添加宏"按钮；没装 → 给 Launcher 安装指引）。
  - **音频清单大列表**：启用 / 音频名字 / Addressables 地址 / Wwise 事件名 / 分组 / 已导出 / 描述。
  - **「是否已导出成框架配置」列**：比对导出时刻写入的内容 hash（FNV-1a，跨会话稳定）
    与当前总览内容，改动后整列自动转「否」并提示重新导出。
  - **扫描工程音频**：`AssetDatabase.FindAssets("t:AudioClip")`，
    自动填 Addressables 地址 + 按路径猜分组（BGM/Music→音乐、UI→界面…），已存在的跳过不覆盖。
  - **扫描 Wwise 事件**：解析官方 `SoundBanksInfo.json`
    （`SoundBanksInfo.SoundBanks[].IncludedEvents[].Name`）。
    找不到时提示在 Wwise Authoring 勾选 *Generate JSON Metadata* 后重新 Generate，
    并提供手动指定文件路径的口子。
- **`HYC Framework/Audio/Export Catalog Blob`**（priority 61）：导出 Blob 到 StreamingAssets。
- **清单改为按「物理文件夹」一级分组**：可把 **AudioClip 文件或文件夹**直接拖进窗口虚线落区；
  列表按每条目的 `sourceFolder`（物理文件夹）分组，每个文件夹是一行**可展开/折叠的实体节点**
  （拖文件夹会递归扫描其内 clip、并**自动登记进 Addressables** 同名分组——folder entry，子资源自动纳入；
  整棵子树登记为一个分组，避免根 + 子目录各建条目互相嵌套冲突）。
  ★ 递归扫来的每个 clip **按自身的物理子目录归组**（如 `Assets/Audio/music`、`bgm`、`sfx` 各成一行），
  而不是全挤在拖入的根目录下；零散拖入的 clip 同样归到其物理所在文件夹；扫描工程音频亦然。
  音量组初值按资源路径推断（BGM/Music→音乐、UI→界面…），与「扫描工程音频」一致。
  文件夹行带整组批量操作：**全启用 / 批量改音量组 / 登记 AA / 移除组**；展开态存 EditorPrefs。
  另有**自愈**：导入时把 `sourceFolder` 重新对齐到 clip 当前的物理目录（修复早期误归到根目录的数据）。
  原「分组」列改名「音量组」（= `AudioChannel` 音量路由），与物理文件夹分组是两个独立维度。

**配置系统接入「框架/音频」字段类型**（`ConfigFieldType.AudioEvent`）

- 存**带前缀的字符串**：`clip:<Addressables地址>` / `wwise:<Wwise事件名>`。
  前缀决定路由到哪个后端 → **同一张配置表在两种后端下都能播，切后端不改配置**。
  与现有 `Addressable` 字段一样进 Blob 走字符串（`IsStringLike()`），
  与 `Unity 对象/音频`（AudioClip 强引用）**并存不冲突**。
- 6 个接入点全部同步：枚举定义 `Runtime/ConfigTemplate.cs`、
  菜单路径 `ConfigTemplateEditor.cs`、代码生成加 `[AudioField]` `ConfigTemplateCodeGen.cs`、
  类型映射 `string` + `using HYC.Framework.Audio`、`IsStringLike()`、
  属性绘制 `DrawAudioField`（`GUIDrawer.cs`，下拉列出总览条目 + 未登记值标 ⚠ 不静默改写）。
- 两个 asmdef 加 `versionDefines`：装 `com.audiokinetic.wwise.addressables` 时自动定义 `HYC_WWISE`。
  **新版 Wwise Unity Integration 是 `.unitypackage`（无 package.json），versionDefines 侦测不到**，
  故窗口同时用 `AssetDatabase` 探测 `Assets/Wwise/Deployment` 并提示手动加宏。

**设置窗口：两栏布局 + 配置式分组**（`HYC Framework/Settings/Project Settings`）

- **窗口改为 Unity Preferences 式「左栏分组 / 右栏内容」**：左栏 200px 分组树（`/` 嵌套缩进一层）、
  右栏显示选中分组的条目；选中态为**整行纯色高亮**（不加竖条），选中页存 `[SerializeField] _selectedPath`，域重载不丢。
- **分组改为特性声明，窗口不再写死清单**：新增 `Editor/HYCSettingsGroupAttribute.cs` 与
  `Editor/HYCSettingsRegistry.cs`。字段加 `[HYCSettingsGroup("General")]` → 自动出控件
  （`bool`/`int`/`float`/`string`/枚举）并即时写 EditorPrefs；**无参 `void` 方法**加
  `[HYCSettingsGroup("Audio/Backend")]` → 自己画复杂区块（按钮 / 下拉 / 提示框）。
  路径 `/` 表示嵌套；可选 `Label` / `Order` / `Key`（显式指定可避免改名丢值）/ `Persist`。
- **扫描范围**：只扫引用了 `HYC.Framework.Editor` 的程序集；静态成员任何工程可直接挂，
  实例成员须 `HYCSettingsRegistry.RegisterHost()`（窗口已在 `OnEnable` 登记自身、`OnDisable` 注销）。
- 现有分组：`General`（两个 bool 字段）/ `ID Server` / `Audio` / `Validation`（三者为绘制方法）。
- 文档：新增 `Documentation~/91-设置窗口-配置式分组.md`（写法 / 嵌套 / 持久化键 / 10 条雷区），
  `90-编辑器工具链` 与 `02-操作手册` 挂入口。

**音频音量分组 / 通道推断可在 HYC Settings 配置（项目级，出包生效）**

- **`Audio/Volumes`**：主音量 + 5 通道（Master / Music / Sfx / Voice / Ui）滑块 + 全局静音。
  改动实时应用到音频门面（编辑器预览），并写入 `FrameworkSettings` 资产
  （`Assets/Resources/FrameworkSettings.asset`）；运行时由 `Bootstrap` 在 `SetBackend` 之后应用，
  **出包保留设定**（此前音量恒为代码默认 1.0、完全不可配）。
- **`Audio/Inference`**：可编辑「关键词 → 通道」推断规则表。扫描音频时按资源路径/名称
  包含关键词匹配自动归类（靠上规则先匹配，首命中优先，空关键词忽略，无命中回退 Sfx）。
  `AudioScanner.InferChannel` 由硬编码（BGM/Music→Music、UI→Ui、Voice/Dialog→Voice）
  改为读取 `FrameworkSettings.audioChannelRules`，使用方可在设置里自定归类。
- **`Audio/Groups`（数据驱动分组）**：音量分组集合本身从写死 `enum AudioChannel` 改为可配置表
  `FrameworkSettings.audioGroups`（id 0 = Master 固定全局总音量、锁定不可删；其余分组可在本页增/删/改名）。
  `AudioChannel` 枚举替换为类型安全的 `readonly struct AudioChannelId`（包一层 int，隐式转换兼容旧 catalog/Blob 的 0~4）
  与 `class AudioGroupDef{int id; string displayName; float defaultVolume}`。扫描 / 推断 / 总览里的分组下拉全部改读该表，
  增删改名后即时同步（路由看 id 不看显示名）。
- **后端选择补持久化**：顺带把 `DrawAudioBackendSection` 也写 `FrameworkSettings.audioBackend` 资产，
  使「项目级后端」真正出包生效（此前仅写 EditorPrefs，Bootstrap 读的资产始终为默认值）。

### Notes

- 主菜单路径**全英文**约定：`HYC Framework/Audio/Export Catalog Blob`（原写成中文被 `verify-gate.sh` 拦下）。
- 索引更新至 **226 文件 / 392 类型 / 18 分组**（新增 `Editor/HYCSettingsGroupAttribute.cs`、
  `Editor/HYCSettingsRegistry.cs`、`Editor/DataEditor/ConfigAssetFactory.cs`；数字由 `Tests/Editor/FileIndexAuditTests.cs` 守护）。

### 勘误：音频模块首轮编译的 16 处错误（2026-10-08 实测发现，已修）

沙箱禁 `csc`，首轮写完没编译过，用户在 Unity 里一开就是 16 个错误。根因四类：

1. **CS0103 `Debug` 不在上下文**（6 处，`WwiseAudio.cs`）：
   `using UnityEngine;` 被我放进 `#if HYC_WWISE` 块里，但 `#else` 分支（未装 Wwise 时，
   也就是**默认编译路径**）里的 `Debug.LogError` 同样需要它。
   → **条件编译分支两侧都要用的 using 必须提到 `#if` 外面。**
2. **CS1001 `BlobString` 无 `value`**：用了不存在的属性。正确做法是
   `ref BlobString` 转托管字符串（框架 Loc 有 `ToUtf8String()`；音频自写一份避免跨模块耦合）。
3. **CS1017 `BlobAssetReference<T>` 无 `CreateFromMemory`**：Entities 1.0 里不存在。
   框架的正确 API 是 **`TryRead(path, version, out blob)`**（`BTBlobLoader` 用的就是这个）。
4. **EA0001/EA0009 Blob 数组只能按 ref 访问**（8 处）：
   托管代码直接遍历 `_ref.Value.Rows` 触发分析器约束。
   框架 `ConfigBlobTable.TryGetRowAt` 的注释**早就记录了这个坑**，正解是
   `ref var rows = ref _ref.Value.Rows;` 或值拷贝到托管数组后遍历。
   另给 Blob 根补上 `where TRow : unmanaged` 约束，与 `BlobRoot<TRow>` / `ConfigBlobTable<TRow>` 同构。

另外 `AllocateString` 是 **`ref` 参数**（`builder.AllocateString(ref arr[i].Ref, value)`），
不是返回值形式 —— 与配置管线生成代码一致。

### 勘误：给非泛型声明加 where 约束（CS0080）

第一轮修复里我仿照 `BlobRoot<TRow> where TRow : unmanaged` 给 `AudioCatalogBlob` 加了
`where AudioCatalogRow : unmanaged` —— 但 `AudioCatalogBlob` **不是泛型**，C# 直接
**CS0080: Constraints are not allowed on non-generic declarations**。

**教训**：照抄代码要抄到"为什么成立"这一层，不能只抄表面形状。
`BlobRoot<TRow>` 能加约束是因为它**是泛型**；非泛型类型加了就是错。

而那个约束本身**根本不需要** —— `BlobArray<AudioCatalogRow>` 自身就要求
T 满足 unmanaged，一旦 `AudioCatalogRow` 含托管引用（`AudioClip` / `string`）
会在编译期直接报错。约束是多余的。

**已加固**：`scripts/verify-gate.sh` 新增第 5 项检查（全仓扫「非泛型声明带 where」），
这类纯语法错不该再漏到 Unity 才被发现。同项做了双向验证。

### 勘误：blob 行类型不能按值传出（EA0009）

第二轮修 EA0001 时我用了「值拷贝到托管数组」，但 `AudioCatalogRow` 住在 blob 存储里
且含 `BlobString`，分析器禁止把这种类型**按值作为 out 参数 / 返回值**传出：

```
error EA0009: You may only access AudioCatalogRow by (non-)readonly ref
    in AudioCatalog.TryGet(long, out AudioCatalogRow)
```

框架的 `ConfigBlobTable.TryGet(long, out TRow)` 之所以能 `out TRow`，是因为它带
`where TRow : unmanaged` 约束 —— **含 `BlobString` 的行不在那个覆盖范围内**。

**正解**：新增托管 DTO `AudioCatalogEntry`（`Ref` 为 `string`），Blob→托管的转换
**在 `Snapshot()` 里一次做完**，Blob 类型不越过 API 边界。
`TryGet` / `TryGetByRef` / `All()` 全部改返回 DTO。

顺带修两处设计问题：
- 门面的 `Play` 此前**从不查总览**（直接用引用里的地址播），导致整个查询层是死代码。
  现在接上了：命中总览则用规范地址 + 总览登记的分组；未登记则原样播（手填地址也能响）。
- 分组冲突（调用方传了 vs 总览登记了）用 **`Play` / `PlayIn` 两个重载**表达，
  不用隐式标志位 —— 后者易错且不可读。

另给 `AudioCatalogBlobSystem` 加 `[RuntimeInitializeOnLoadMethod]` 自动加载
（照 `LocalizationBlobSystem` 的写法），否则总览在运行时永远是空的。

### 勘误：Editor 侧 7 处编译错（命名空间遮蔽 / 变量残留 / 二义）

1. **CS0234 `Audio.CurrentBackend` 不存在于命名空间**（3 处）：
   静态类 `Audio` 与命名空间 `HYC.Framework.Audio` **同名**。本文件在
   `HYC.Framework.AudioEditor` 里，裸写 `Audio.Xxx` 会被解析成**命名空间**。
   → 加 `using AudioFacade = HYC.Framework.Audio.Audio;` 别名。
2. **CS0103 `exported` 不存在**：把 `bool exported = ExportStatus()` 改成字段
   `_exportFresh` 时漏了一处引用（重构改名留漏网）。
3. **CS1929 `string[]` 无 `Contains`**：用了 LINQ 的 `Enumerable.Contains`，
   数组本身没有 → 补 `using System.Linq;`。
4. **CS0104 `GUIDrawer` 二义**：`UnityEditor.GUIDrawer` 与
   `HYC.Framework.Config.Editor.GUIDrawer` 同名，同时 using 两个命名空间即二义
   → **去掉** `using HYC.Framework.Config.Editor`，调用处写全名。

**注**：第 4 类（跨命名空间同名二义）在框架里已有先例
（`UnityEditor.GUIDrawer`），将来跨模块引用要预判。

### 闸门新增检查项的教训：误报率高的检查不如不加

本轮尝试给 `verify-gate.sh` 加第 6 项「未定义标识符残留」（想静态抓 CS0103 类问题），
结果**全仓 20+ 文件假红**（`_x` 这类字段声明、`foreach (var x in ...)` 都判不出来）。
判据太粗 ⇒ 噪声淹没信号 ⇒ 这项检查没有价值，已撤掉。

**结论**：静态检查项必须**在全仓跑一遍看误报**，不能只看"能不能抓到我这次的错"。
抓得到目标错误但误报一片的检查项，宁可不加 —— 留着只会让人忽略真信号。

### 勘误：IMGUI 运行时错误（Invalid GUILayout state）

编译通过后开窗口即报 `Invalid GUILayout state in AudioManagerWindow view`，
连带 `ArgumentNullException: Value cannot be null. Parameter name: target`。

**根因（主要）**：修 CS0103 时误把两行并成一行 ——
`EditorGUILayout.BeginHorizontal();  var newEnabled = ...`。
IMGUI 在 Layout 阶段解析到畸形行直接错位，后续所有控件位置失效。
**是我自己的编辑造成的**，静态检查第一轮没抓到（正则只数了 Begin/End 个数，没看单行是否含多条语句）。

**同时修掉三处同类的条件性布局**（都会在状态切换那一帧触发同样的报错）：
IMGUI 要求**每帧控件数量与类型完全一致**（Layout 与 Repaint 两阶段必须匹配），
条件性地增减控件就会错位：
1. `if (!_exportFresh) LabelField(...)` → 提示行始终画，按状态换文案。
2. `if (installed && !compiled) {...} else if (!installed) {...}`
   → 整块始终画，按状态换内容与按钮可用性。
3. `foreach (var m in _lastScan.Messages) HelpBox(m)`
   → 改成固定「摘要行 + 最近一条」，条数不画。
另外 `OnGUI` 里的 `if (_catalog == null) { ...; return; }` 改成 if/else
（提前 return 会让两种状态走不同长度的布局）。

**教训**：改 IMGUI 代码时，一条语句一行；批量编辑后必须扫
「同一行 `;` 后是否还有代码」—— 这条比 Begin/End 计数更能抓到真实问题。

### 勘误：InitializeOnLoad 挂到了静态构造器上（CS0592）

`ConfigTemplateCodeGen.WriteExportFile` 生成的 `XxxConfigExport.cs` 里，
`[UnityEditor.InitializeOnLoad]` 被吐在了**静态构造器**上：

```csharp
public static class ActorConfigExport
{
    [UnityEditor.InitializeOnLoad]                                    // ← 错
    static ActorConfigExport() => ConfigExportService.Register(...);
}
```

Unity 报 `CS0592: Attribute 'UnityEditor.InitializeOnLoad' is not valid on this
declaration type. It is only valid on 'class' declarations.`

**为什么**：该特性的语义是「修饰**类**，由 Unity 在程序集重载后调用该类的静态构造器」，
不是「修饰任意静态构造器」。框架里 `BTAutoRegisterOnPlay` 的正确写法是把它挂在
`class` 上、由那个类的静态构造器干活——生成器把两者拆错了位。

**修复**：特性上移到 `class` 声明上，静态构造器只留注册语句。注册语义不变
（`ConfigExportService.Register` 是幂等字典赋值，且 `FindExportType` 还有
全程序集扫描兜底，所以这一步纯粹是"零反射快捷路径"）。

**已加固**：`scripts/verify-gate.sh` 新增第 6 项检查（全仓扫
「`InitializeOnLoad` 是否修饰在 class 上」，并用 `\b` 天然排除合法的
`InitializeOnLoadMethod`）。生成产物落在宿主工程里、包内编译不到，
这类由生成器吐出的语法错只能静态抓。已做双向验证 + 包全量零误报。

### 变更：ID 服务器状态从「窗口角落绿点」改为「HYC Settings 文字状态行」

原先状态点画在 `ConfigDataWindow` 与 `ConfigDataSettingsWindow` 的**窗口内右下角**
（`position.width - 18`），视觉上紧贴属性面板的「保存模板」按钮，容易被误认成按钮状态指示。

**现状**：绿点已移除；`HYC Framework/Settings/Project Settings`（HYC Settings 窗口）里新增
「ID 服务器（配置发号）」区段 ——

- **状态行**：12x12 圆点（绿/黄/红）+ 文字（`已连接（127.0.0.1:8920）` / `不可用（…）`）
  + 悬停 tips。不可用时提示本地模式始终可用、局域网模式需先启动服务器。
- **设置项**：类型（本地/局域网）、服务器 IP、端口、「检测」按钮、
  「在 Unity 内启动 ID 服务器」（无启动插件时给降级提示）。
  改动**即时写入** `ConfigDataSettings`（EditorPrefs），不需点保存；
  类型/IP/端口任一变化都调 `ResetProvider()` 重建 Provider（旧连接已失效）。
- 后台心跳：仅在**非 Connected** 时探（本地模式 `Ping` 恒真不必探），5 秒间隔。

与「数据编辑器设置」窗口操作**同一份** `ConfigDataSettings`（EditorPrefs），两处等价、互不冲突。

**API 变化**：`ConfigIdService.DrawStatusDot(Rect)` **已删除**（无调用点，不留死 API）。
新增 `GetStatusTexture()` / `StateText` / `StatusTooltip` 三个只读成员供 UI 复用。

### 修复：「生成代码」后模板长期带未保存标记（标题的 `*`）

点「生成代码」后资产一直带 `*`，必须再点一次「保存模板」才消。**有两个独立源头**：

1. `ConfigTemplateEditor.Generate()` 只有 `mTarget.ApplyModifiedProperties()` ——
   它只把 `SerializedProperty` 提交到**内存对象**，从不写盘。
2. `ConfigTemplateCodeGen.WriteFile` 内部为记录 `lastGeneratedClassName`
   会 `EditorUtility.SetDirty(template)` —— **是生成动作自己把资产弄脏的**。

只修 ① 不够：生成器内部那行 `SetDirty` 会在保存之后**重新**标脏。两处都要处理。

**修复**：

- 抽出 `SaveInternal(bool showNotification)`（「净化显示名 → 同步资产名 → SetDirty +
  SaveAssetIfDirty」），`Save()` 与 `Generate()` 共用。
  ⚠️ 抽取时**保留原行为**：`Save()` 原本不关闭窗口，`SaveInternal` 因此不带 `close` 参数。
- `Generate()` 改为**生成前落盘一次、生成后再落盘一次**（后者消掉生成器内部的 `SetDirty`），
  提示改为「已保存并生成 Xxx.cs」；落盘失败时降级提示请手动保存。
- 右键菜单入口 `ConfigDataTree.GenerateTemplateCode` 同样补上前后两次落盘
  （原先只有 `WriteFile` + `Reload`，同样会留 `*`）。
- `lastGeneratedClassName` 的 `SetDirty` **保留不动** —— 它是改名追踪的依据，去掉会破坏改名功能。

**副作用（正向）**：生成前落盘使「改了显示名没保存就生成」的场景下，
生成用的资产名与保存后的保持一致（`SyncTemplateAssetName` 一并纳入流程）。

### 变更：框架音频字段从「下拉选总览条目」改为「拖入 AudioClip」

原先 `DrawAudioField` 列出音频总览（`AudioCatalogAsset`）的条目做下拉。实际使用中不便：
必须先在 Audio Manager 里把条目建好，配置侧才能选；没建总览时整列只能显示「(无)」
（截图实测：模板里字段填好了，数据配置里仍是无 + 一行「未找到音频总览资产」提示）。

**改为拖拽式**（与 Addressable 字段的交互一致）：

- `ObjectField(AudioClip)` —— 直接把 `.clip` 拖进去，自动取它的 Addressables 地址，
  写成 `clip:<AA地址>`；清空即删除。
- 资源未打 Addressables 标签时：填入资源名兜底，并**弹窗告知**（不静默塞一个加载不了的地址）。
- 字段下方以 miniLabel 显示当前 key（原值），便于核对与手填。
- `wwise:` 前缀的值没有对应资源可拖，改用**文本框**回退编辑。

**为什么仍存字符串而不是 `AudioClip` 对象引用**：前缀决定路由（`clip:` 走框架默认后端、
`wwise:` 走 Wwise），换后端不改配置表，且字符串能直接进 Blob；存对象引用则两者都做不到。

**两个 AudioEvent 概念要分清**（此前被我混为一谈）：

| 模板字段类型 | 生成 | 面板画法 |
|---|---|---|
| `AudioClip`（Unity 原生，既有） | `public AudioClip X` | Unity 默认对象选择器 |
| `AudioEvent`（框架/音频） | `public string X` + `[AudioField]` | 本次改为拖拽式 |

**IMGUI 约束**：`wwise` 分支的 TextField 用 `DisabledScope` 而非 `if` 包裹 ——
控件数量必须每帧恒定，否则 Layout/Repaint 错位触发 `Invalid GUILayout state`。

**注**：`[Header("…")]`（模板里的「显示名字」）与字段标签（`PropertyField` 的 label，
来自 C# 字段名）是**两套独立机制**，一直并存、不冲突。`[Header]` 渲染为字段上方的分组标题。

### 修复：自定义绘制字段在数据配置面板上丢失 [Header]（模板"显示名字"不显示）

**现象**：模板里给字段填了显示名字（生成 `[Header("角色音效")]`），数据配置面板里看不到。
**不是模板写错，也不是生成器写错** —— 生成产物确实是 `[Header("角色音效")]` + `[AudioField] public string AudioEvent;`。

**根因**：Unity 只在**默认 `PropertyField` 流程**里绘制 `HeaderAttribute`。
`GUIDrawer.DrawFieldGUI` 里走自定义绘制分支的字段（Addressable / 行为树 / 多行 /
多语言Key / **音频**）绕过了那条流程 ⇒ Header 永远不画。
所以这不是音频独有的问题 —— 行为树 `TreeId` 等自定义字段同样丢描述，一直没人注意。

**修复**：

- `GUITypeField` 新增 `Header` 字段；`GUIType` 反射时读出 `HeaderAttribute.header`。
- `DrawFieldGUI` 在进入自定义分支前补画 `LabelField(field.Header, EditorStyles.boldLabel)`。
- ⚠️ 补画的**条件必须与紧随其后的 if/else-if 链逐条一致**（代码里已写明）：
  少一条 ⇒ 该字段 Header 丢失；多一条 ⇒ Header 画两遍。新增自定义分支时两处一起改。
- 默认分支不动 —— 那里 Unity 自己会画 Header，画两次会重复。

### 变更：框架音频字段布局（拖拽框与 key 分行）

上一版把 `ObjectField` 和 key 文本框**并排**画在一行，视觉上像"这里在存 AudioClip 对象"，
容易误读（用户实测截图确认）。改为：

- 第一行：`ObjectField(AudioClip)` —— 拖入 clip 自动写 `clip:<AA地址>`（与 PrefabAddress 同款）。
- 第二行：文本框显示当前 key。`wwise:` 值无资源可拖，用 `DisabledScope` 放行编辑；
  `clip:` 值该框只读（改值请重新拖 clip）。

**存储类型仍是字符串**（`public string AudioEvent` → Blob 里 `BlobString`），
拖拽框只是**选取音频资源的交互手段**，不改变存储形态 —— 这样才能用前缀路由到
框架默认后端或 Wwise，且能直接进 Blob。

## [2.0.6] - 2026-10-07
> 版本说明：`2.0.5`（存档存储等）与本节合并为一次发布，`package.json` 由 `2.0.4` 直接 bump 到 `2.0.6`。
> 此前两个 `- Unreleased` 段落从未发布过，故合并不会影响任何已发布版本。

### 勘误：历史 tag 与包版本脱节（2026-10-07 实测发现）

`v2.0.0` ~ `v2.0.4` 这**五个 tag 内的 `package.json` 全部写着 `"version": "1.0.0"`**，
与 tag 名完全脱节（另外 `v2.0.5` 无对应 tag，tag 跳号）。2026-10-07 打的 `v2.0.6` 是首个一致的。

**影响**：tag 本应充当"可寻址的发布点"，版本脱节后它失去这个作用——
按 tag 引用会拿到一个自称 1.0.0 的包。

**处理**：历史 tag **无法改写**（改写会让已引用它的下游失效），故：
1. 在 `scripts/verify-tag-version.sh` 的 `KNOWN_LEGACY_MISMATCH` 中登记为既成事实；
2. 该脚本对已登记的历史遗留**只报告不失败**，但**任何新 tag 若与包版本不一致即失败**（退出码 1），
   并提示"不要为了让 CI 变绿而随便加进基线"。

### Changed
- **编辑器菜单三档分级**（用户反馈：「Setting 和 Samples 明显和其他功能不是一回事」、
  「不能只是去掉横线」）。菜单不按字母序，改为按**使用频率与语义归属**分三档：

  | 档 | 成员 | 使用频率 |
  | --- | --- | --- |
  | ① 内容制作 | Config / BT / UI / Localization / Attributes / Talent | 每天都在用 |
  | ② 通用工具 | Tools / Assets | 偶尔用，出问题时才找 |
  | ③ 项目级 | Settings / Samples | 装一次 / 改配置 |

  核心变化：**Settings 与 Samples 从字母序中段沉到最底部**，并用分隔线与上面的能力区隔开。
  原先它们夹在 Attributes/BT/Config/Localization/Samples/Settings/Talent/Tools/UI 中间，
  看上去与 `Config` 这类能力是同级的。

  技术要点：分隔线**不是画出来的**，是 Unity 按 priority 差 ≥ 11 自动生成的
  （官方文档实证）。因此 **20 个菜单项逐个**都显式标了 priority
  ——**不能只给父菜单首项写**，排序作用于每个叶子项，未写的默认 0 会全部挤到最前打乱分组；
  且**父菜单排序由其首个子菜单的 priority 决定**。
  档内相邻差 ≤ 10（不画线）、档间差 ≥ 11（画线）：`Talent(50)→Tools(100)`、
  `Tools(101)→Settings(200)` 各生成一条分隔线，恰好两条。

- **菜单分组与命名整理**。根因是 `BTBlobExporter` 写了 `priority = 30`，
  与前一项差值 30 ≥ 11 ⇒ BT 上方凭空多出一条分隔线。改动：
  - `BT/导出 Blob(打包用)` → **`BT/Export Blob (For Build)`**。
  - `Localization/` 原有 6 个平铺子项，按职责分二级组：
    `Import/Excel (Import & Build Blob)`、
    `Editors/{Key Browser, Scan Key Usage, Sensitive Words}`、`Settings/Localization Settings`。
  - `Tools/Validate Config` → **`Config/Validate Config`**（分组按**能力归属**，不按实现类型）；
    `Tools/{Show Dependents…, Clean Missing Asset…}` → `Tools/Assets/{Show Dependents, Clean Missing References}`
    （`Tools/` 只放与具体子系统无关的通用工具）。
  - 中文菜单名统一改英文：`BT/导出 Blob(打包用)`、`Tools/Tests/更新 Public API 快照`、
    `Tools/Tests/查看 Public API 差异` → 全部英文。
  - `Samples/` 下三个中文项**有意保留**——它们导入示例后才出现在用户工程，属"使用者的操作指引"，
    此时中文界面更合适，与主菜单取舍不同。
  - 新增 **`Editor/MenuLayout.md`** 作为菜单结构唯一真源，内含 priority 两次踩坑记录、三档设计意图、
    改动检查清单；`Documentation~/90-编辑器工具链.md` 补全带 pri 列的全量菜单表。
  - 同步订正 12 篇文档共 35 处菜单路径引用。**CHANGELOG 历史段落中的旧菜单名按历史事实保留**，
    不追溯改写。

> **Unity 菜单的硬限制**：菜单**不支持自定义分组标题**，只能画分隔线。
> 所以"分级"只能靠**位置语义**表达——这也是**排序比命名更重要**的原因。

### Added
- **静态闸门脚本（`scripts/verify-gate.sh`，新增）**：一次跑完四类"Unity 编译发现不了"的检查——
  索引文件数 / 类型数 / 分组和与磁盘一致、新增 `.cs` 都有 `.meta` 且无孤儿 `.meta`、
  tag 与 `package.json` 版本一致、主菜单路径全英文。纯 bash + python，**不需要 Unity**，
  提交前 3 秒出结果；CI 上每次 push / PR 自动跑。
  - **首版自身有两个 bug，均由反向验证抓出**：① 统计类型数时没剥离注释，
    XML 文档注释里的 `<c>class Foo</c>` 被计入（报 387 而实际 362，虚高 25）；
    ② 孤儿 `.meta` 分支从未被真正触发——第一次注入测试用的是"移走 `.meta`"（变成"缺 `.meta`"）
    而不是"造孤儿 `.meta`"（有 meta 无 cs）。
  - 因此确立一条流程要求：**每个检查项都要先注入一个错误、确认退出码非 0，再恢复**。
    只跑"正着过"证明不了检查是活的。当前四项检查均已双向验证。
- **CI 工作流（`.github/workflows/gate.yml`，新增）**：
  - `gate` job **启用**：Ubuntu + Python 3.12，跑 `verify-gate.sh`，无 Unity 依赖。
  - `unity-tests` job **停用**（`if: false`）：需Unity 许可密钥。Unity 个人版许可绑定桌面激活、
    **不提供 CI 密钥**，公开仓库的 Actions 上拿不到可用的 batchmode 许可；强行开启只会得到一个必红的 job。
    开启步骤写在 `Documentation~/95-CI与本地验证.md`。这不等于放弃——先把不依赖许可的部分全做掉。
- **CI 壳工程生成脚本（`ci/make-test-project.sh`，新增）**：本仓库是 **UPM 包**，没有
  `ProjectSettings/`，Unity batchmode 打不开——脚本生成一个最小壳工程（`ci/TestProject/`，已gitignore），
  以 `file:` 方式把包引进去。壳工程依赖版本从 `package.json` 的 `dependencies` 读取而非硬编码；
  Unity 版本以包根新增的 **`.unityVersion`** 为单一真源，并与 `package.json` 的 `unity` 字段交叉校验
  （版本猜错的后果是"编译报一堆看不懂的 API 错误"，比直接失败难查得多）。
  - 踩坑：Git Bash 下 `/e/...` 是 MSYS 虚拟路径，**`python.exe` 与 `Unity.exe` 都是原生 Win32 程序、
    收不到这个转换**。喂给 Python 的路径先 `cd` 进去用相对路径；写给 Unity 的用 `pwd -W` 转成 `E:/...`。
- **EditMode 测试 13 → 55 个用例**（4 个新文件）：
  | 文件 | 用例 | 钉住的契约 |
  | --- | --- | --- |
  | `SaveManagerTests.cs` | 16 | 存档三条本分保证：原子写（`.tmp`→`File.Replace`，旧版进 `.bak` 且内容是**上一版**）、坏档改名 `.corrupt_*` 绝不静默覆盖、格式版本不匹配按坏档处理。含"序列化抛异常时**不留正式文件**"——否则玩家下次读档拿到的是损坏存档而非"读不到存档" |
  | `LocalizationManagerAtomicCommitTests.cs` | 10 | `Reload` 失败 ⇒ 现有一字不动。**这是 2026-10-06 示例洗掉宿主 18 条key 那次雪崩的根因**（旧实现"先清空静态字段再读盘"）。三种坏输入（目录不存在 / null / 空目录）+ 失败时不广播 `onLanguageChanged` + 索引惰性重建自愈 |
  | `ConfigCodeGenWriteTests.cs` | 7 | `ConfigTemplateCodeGen.WriteIfChanged`：内容未变不重写（避免无谓重编译），换行差异视为变化 |
  | `BTManagerRuntimeStateTests.cs` | 6 | BT 运行态释放入口对"从未注册 / 默认 / 已释放"实体安全且幂等 |
  - 两个测试类通过**反射**直接摆 `LocalizationManager` / `SaveManager` 的静态字段（这两处没有注入/Reset API，
    构造合法 blob 成本远高于用例价值）。代价已写进代码注释：
    **`LocalizationManager` 新增静态字段时必须补进 `TrackedFields`**，否则用例跨用例污染。
  - ⚠️ 写涉及日志的用例时：`Log.Error` 走 `Debug.LogError`，Unity 测试框架遇到**未声明**的 Error
    会直接判失败——必须显式 `LogAssert.Expect`（本批 4 处）。
- **索引文档自检（`Tests/Editor/FileIndexAuditTests.cs`，新增文件）**：断言
  `Documentation~/100-文件与类索引.md` 声明的文件数 / 类型数 / 各分组之和等于实际扫描结果。
  只做文本解析与目录扫描、**不碰任何 `UnityEditor` API**，因此即使 CI 拿不到 Unity 许可，
  它仍能在纯 .NET 环境作为兜底闸门运行。首跑即抓出索引已过期（声明 208 / 345，实际 209 / 356），
  已据此更新文档——证明这类"文档腐化"确实在发生，不是假想。
- **tag 版本一致性校验（`scripts/verify-tag-version.sh`，新增）**：见上方勘误段。
  已双向验证：已登记的历史遗留 → 退出码 0；临时造一个不一致的新 tag → 正确报错。
- **World 生命周期钩子（`Runtime/FrameworkLifecycle.cs`，新增文件）**：进程级静态单例此前**没有任何释放时机**——
  `BTManager` / `ConfigManager` 等持有 `Allocator.Persistent` 原生容器，World 销毁时无人调用 `DisposeAll()`。
  新增 `FrameworkLifecycle.DisposeAll(reason)` 统一释放 BT / 黑板 / 事件总线 / 节点注册表 / 配置表，
  并挂两处钩子：`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`（进 Play 前，
  兼容关闭 Domain Reload 的场景——此时 Unity 已回收原生分配但托管字典还在）与
  `FrameworkCleanupSystem`（`UpdateGroup_Root` 且 `OrderLast`，World 销毁时兜底）。
- **EditMode 测试程序集（`Tests/Editor/`，新增）**：`HYC.Framework.Tests.Editor.asmdef` 带
  `UNITY_INCLUDE_TESTS` 约束 + `autoReferenced: false`，不进播放器、不被使用方工程编译。
  首批用例覆盖两处最容易静默退化的契约：`AttributeKey` 的 FNV-1a 哈希（哈希会烘进生成的 `AttrKeyMap`，
  算法一改历史数据资产就静默变默认值）与 `ConfigBlobTable` / `ConfigManager` 的查询语义。
  运行入口：Unity **Window → General → Test Runner → EditMode**。
- **公开 API 签名守护（`Tests/Editor/PublicApiSnapshot*.cs`，新增）**：把 `HYC.Framework.Runtime` 与
  `HYC.Framework.Editor` 两个程序集的 public 类型与 public 成员签名序列化成
  `Tests/Editor/PublicApiSnapshot.txt`，由 `公开API签名_与快照一致` 测试比对。
  - **为什么需要**：框架被使用方以 `file:` 方式引用、**没有内嵌副本**，改框架即时生效且使用方无版本锁。
    任何"顺手改个签名"都会立刻打断使用方编译，而使用方只能自己撞到编译错误才知道。
    典型隐性破坏：把 `Foo(int)` 改成 `Foo(int, bool = false)` 源码级看似兼容，二进制签名已变。
  - **纳入快照的细节**：参数默认值也进快照（改默认值会静默改变已编译调用方的行为）；
    `ref`/`out` 前缀显式还原；`IsSpecialName` 的编译器生成成员（属性访问器）排除以免噪音；
    只收 public（含 protected 成员可见性标注），私有怎么改都不该制造噪音。
  - 配套菜单 `Tools/Tests/更新 Public API 快照` 与 `Tools/Tests/查看 Public API 差异`
    （差异明细输出到 Console，**刻意不引入外部 diff 工具 / `RevealInFinder`**——那两条路径框架内零使用、未经验证）。
  - 首次运行会自动生成快照并提示提交；之后有意改 API 就更新快照，无意改动则测试直接失败并列出差异行。
- **`Editor/Dlls/THIRD-PARTY-NOTICES.md`（新增）**：补齐第三方许可披露——
  NPOI 2.5.6.0（Apache-2.0）、SharpZipLib 1.3.3（MIT 变体）、BouncyCastle.Crypto 2.5.29.19（MIT + Legacy 双许可），
  版本号由 dll 元数据实读而非记忆。`package.json` 加 `thirdPartyNoticesUrl` 指针。
- **配置导出类改为注册表查找**：生成的 `XxxExport` 静态构造里 `Register` 自身，
  `ConfigExportService.FindExportType` 先查字典、未注册才做一次性程序集扫描（原先每个类型都扫一遍全程序集）。
- **`Scan Key Usage` 新增 `Packages/` 开关与扫描进度条**，并把"收集全工程引号字符串"
  改为"扫到即查表命中才记"（原先几十万条字符串字面量全进 HashSet）。

### Fixed（2026-10-07 框架审计）
> 本轮全框架审计发现的修复项，按严重度排序（🔴 为数据丢失/内存泄漏级）。

- **🔴 实体销毁时 BT 原生内存泄漏（审计未捕获，由核实实体销毁路径时发现）**。
  `BTManager._nodeStates` 里每个 `(实体, 树ID)` 持一份 `Allocator.Persistent` 的 `NativeArray`，
  原本**唯一**的释放路径是「树跑完（结果 != Running）时调 `ClearNodeStates`」。
  但实体可能在树仍 Running 时被销毁——典型如「旧实体被销毁并由新实体取代」
  正是这种情形：`RunningBT` 组件随实体消失 → Query 不再返回它 → 那条释放路径**永不执行** →
  每死一个敌人漏一份 Persistent 分配；实体私有黑板（10 个 Native 容器）同理。
  修法：`BTInterpreterSystem` 用两份 `NativeHashSet<Entity>` 交替记住「上一帧 / 本帧」活跃实体，
  帧末发现「上一帧有、本帧没有」即调新增的 `BTManager.ReleaseEntityRuntimeState(entity)`
  （子树态 + per-node 态 + 守卫锁 + 黑板 + 事件，一次清干净）；`OnDestroy` 另加
  `BTManager.ClearAllRuntimeStates()` 兜 World 销毁。
- **`SaveManager` 的"原子写"名不副实**：原实现是 `File.Delete(path)` + `File.Move(tmp, path)`，
  两步之间崩溃则新旧档同时丢失。改为 `File.Replace(tmp, path, bak)` 真正原子替换并留 `.bak`；
  `PlatformNotSupportedException`（WebGL 等不支持 `File.Replace`）时退回"先备份再移动"。
- **`LocalizationManager.Reload` 读盘失败会永久丢表**：原实现先清空全部字段再读盘，
  目录不存在 / 读到 0 条就再也回不去了（10-06 本地化事故的根因）。改为"先读进局部变量，
  全部成功才原子替换字段并 `RefreshAll()`"；读不到 `mSensitiveWords` 时保留原值。
- **`BTNodeRuntimeRegistry` 的静默失败与静默覆盖**：`catch { }` 改为 `LogError` 并点名类型
  （实例化失败会让该节点在所有树里永久 Failed 却毫无线索）；`asm.GetTypes()` 区分
  `ReflectionTypeLoadException` 与其他异常；裸键 `_bySubType` 冲突时 `LogError` 而非"最后一个赢"
  （原症状：AI 树的动作被子类型相同的技能树节点执行）。
- **`BTGraphWindow` 恢复失败时每帧重试**：`_current` 为空时每帧 `LoadAllTrees()`（全量 `FindAssets`）
  且失败则每帧 `CreateInstance`。加 `MaxRecoverAttempts = 3` 上限，超过即停止并报错。
- **`BTGraphIMGUI` 连线绘制的三重 O(n²)**：连线绘制循环里的 `List.Find`（O(连线×节点)）、
  `ChildIndex` 的线性扫连线（O(连线²)）、每节点一次 `Connections.Count(linq)`，
  改为按「节点数/连线数」作指纹惰性构建的字典索引，全部降为 O(1)；顺带删掉零调用的
  `IsConnectedIn`/`IsConnectedOut` 死代码。
- **`ConfigExportService` 硬编码 `"Assembly-CSharp-Editor"`** 去反射：一旦使用方把生成代码放进自定义
  asmdef 就定位不到导出类，且旧兜底只按**短名**匹配，会命中其它工程/命名空间下的同名类并静默导出错表。
  改为注册表优先 + 一次性全程序集扫描（按 `Type.FullName` 全名匹配），扫描结果整域会话缓存。
- **代码生成每次都无条件重写文件**：一次生成要产出六七个 `.cs`，无条件 `WriteAllText` + `ImportAsset`
  会白白触发一串重新导入（`.meta` 时间戳刷新、编译抖动、版本库无意义 diff）。
  新增 `ConfigTemplateCodeGen.WriteIfChanged`（内容一致则跳过写入与导入），7 个生成点与枚举生成器共用；
  校验路径改用 `LoadAllTemplates(ensureFolder: false)`，**不再为了一次校验在磁盘上留下目录**；
  className 唯一性判断从两处重复实现收敛到 `FindClassNameConflict`。
- **`UIManager.Close` 不清理窗口态**：`ViewStates` / `FocusedWindow` / `SingleUISystem`
  对已关闭窗口的引用永不释放（每开关一次窗口泄漏一份 `WindowState`）。
  `Close` 末尾补 `ForgetWindowState(window)`，`OnDestroy` 补 `ViewStates.Clear()`。
- **`BTInterpreterSystem` 缺 `[UpdateInGroup]`**：系统落在 Root 组根级，
  相对 A0~B9 整条阶梯的执行顺序取决于 Unity 自动排序——改别的系统的 `Update` 属性就可能悄悄变顺序，
  且无任何编译期提示。已显式落到 `UpdateGroup_A3`（Gameplay，与技能/战斗同梯队）。
- **`HotkeyManager.BindAsset` 重复订阅** `InputSystem.onActionChange` → 事件重复触发。补 `-=`。
- **`DataModel` 的 `NewItemFlagSystem` 每帧 Temp 分配未释放**：`ToEntityArray(Allocator.Temp)` 后
  `if (entities.Length == 0) return;` 直接返回，跳过了 Dispose。补 `try/finally`，
  并加 `RequireForUpdate(_query)` 使无标记时整帧跳过。
- **`BTManager.DisposeAll` 漏清 `_guards` / `_breakpoints`**：守卫锁是进程级字典、
  断点集合跨 Play 会串。补齐，并改为幂等（重复调用安全）。
- **包内示例（Samples~）与一键导入**：新增 `Samples~/HYCSimple/`（带 `~`，Unity 不编译；导入后位于
  `Assets/Samples/com.hyc.framework/<版本>/HYCSimple/`）作为框架接入参考——当前含**属性 Attr** 全链路示例
  （`GameAttrKey` / `GameAttrKeyMap` / `GameAttrBag` 三件套 + 自包含 `HYCSimpleAttrDemoSystem` + `AI-NOTES.md`）。
  - `package.json` 新增 `samples` 声明（`path: Samples~/HYCSimple`）——这是 Samples 能在 Package Manager
    显示、且 `Assets/Samples/<包名>/` 能被导入的**必要条件**（缺它时 Unity 把该路径当 PM 保留区，
    `Refresh` 到 `<包名>` 一层即停，Project 窗口展开为空）。
  - 新增编辑器菜单 `HYC Framework/Samples/Import HYCSimple`（`Editor/Samples/HYCSimpleSampleImporter.cs`）作快捷方式：
    **每次全量重拷**（先删旧副本，避免「上次只导了 Attr、这次补了其余块」时漏拷/残留）`Samples~/HYCSimple` →
    **`Assets/HYCSimple/`**，再 `ImportAsset(ImportRecursive)` 强制导入并**自检是否真的进了 AssetDatabase**。
    - ⚠️ 落点刻意**不是** `Assets/Samples/<包名>/`：那是 Package Manager **保留区**，包未被解析时 Unity 扫到 `<包名>`
      一层即停、不导入其内容，Project 窗口展开为空且不报错（官方文档点名的 "samples field in the package manifest is empty"）。
      官方落点仍走 Package Manager 的 **Samples → Import**（新增 `samples` 声明后需重启 Unity 重新解析）。两路**二选一**，避免类型重复定义。
  - 本次补齐 **Config / BT / Loc / Scene** 四块接入示例（此前仅有 Attr），每块均配 `AI-NOTES.md`
    （心智模型 / 端到端步骤 / 雷区 / 验证清单），命名框架中立、自包含可编译：
    - `Config/`：`HycSimpleItemRow`（blittable 行，等价于生成器产物）+ `HYCSimpleConfigDemoSystem`
      （代码造表 → `ConfigManager.Register` → `Get/TryGet` 读取）。
    - `BT/`：`HYCSimpleBTDemoSystem`（运行期 `BTBlobLoader.LoadAll` + 挂 `RunningBT` 让
      `BTInterpreterSystem` 驱动）+ `Editor/HYCSimpleBTTreeBuilder`（菜单程序化建树并 `BTBlobExporter.ExportAll` 导出 Blob），
      重点讲清「编辑器自动注册 vs 真机导出 Blob」打包链路。
    - `Loc/`：`HYCSimpleLocSampleData`（用框架同款 API 运行时造最小多语言 blob，规避 `BlobBuilder.AllocateString` 的 CJK 截断）
      + `HYCSimpleLocDemoSystem`（`Reload`/`GetText`/`SetLanguage`/`HasKey`）。
    - `Scene/`：`HYCSimpleSceneBootstrap`（MonoBehaviour，Start 时按 A1 数据阶段顺序串联 Loc/BT/Config）。
- **天赋树：本地化 Key 字段显示翻译内容，且改用 Unity 原生下拉**：弹出字段主显示改为当前语言翻译
  （`LocAccess.GetText`），原始 key 作为暗色副行；`LocKeyPickerWindow.OpenDropdown`（基于 `AdvancedDropdown`）
  的叶子项也带翻译预览。选择控件用 `EditorGUI.DropdownButton` + `EditorStyles.popup`，与 Unity 原生
  枚举/层级下拉同皮（此前是自绘琥珀色按钮 + 自定义窗口，观感不统一）。
- **天赋树：节点改为 ScriptableObject 子资源**：`TalentNode` 由 `[Serializable]` 普通类改为 `ScriptableObject`，
  挂在 `TalentTreeAsset` 下（`AssetDatabase.AddObjectToAsset`）。现在能在 Project 窗口展开树资产、把
  **单个节点**直接拖进 UI 的 slot（口子）。画布增删/复制/粘贴改用 `ScriptableObject.CreateInstance`
  + `Undo.RegisterCreatedObjectUndo` / `Undo.DestroyObjectImmediate`；未落盘临时树的节点在保存时由
  `TalentTreeWindow` 统一补 `AddObjectToAsset` 落定。
- **天赋树运行期基类（解锁 / 点亮 / 可点逻辑）**：
  - `Runtime/Talent/TalentRuntime.cs`：`TalentRuntime` 状态机（`IsUnlocked` / `CanUnlock` /
    `TryUnlock` / `SetUnlocked` / `UnlockCost`）+ `ITalentResourceProvider` 资源接口（框架只给规则，
    点数由游戏侧接入）+ `TalentCostView` 快照结构。
  - `Runtime/Talent/TalentTreeUIBase.cs`：UGUI UI 基类，`treeAsset` + `slots`（口子，
    `TalentNodeSlot.node` 拖节点进来）+ `Initialize` / `Refresh` / `ApplySlot`(virtual) / `RequestUnlock`。
- **天赋树「生成代码」一键产出 prefab + 管理代码**：工具栏「生成代码」按钮（或 `TalentGenerateWizard`）
  → 先 `TalentTreeValidator.Validate` 拦截 → 生成三件套到可配置目录（默认 `Assets/Talent/Generated/`）：
  - `<前缀>TalentController.cs`（逻辑代码，继承 `TalentRuntime` 并 implements `ITalentResourceProvider`，
    `#region USER` 里接点数）、
  - `<前缀>TalentUI.cs`（UI 代码，`TalentTreeUIBase` 子类，`#region USER` 里写 `ApplySlot`）、
  - `<前缀>TalentTree.prefab`（基类组件 + `treeAsset` 指好 + `slots` 按节点预填）。
  文件内 `#region GENERATED` 块重生成会被覆盖、`#region USER` 保留（幂等）。
- **通用属性配置系统（Attr，ECS 版）**：框架级、配置表驱动、per-entity 的基础属性能力，
  不绑定具体属性名 / 公式 / buff（按需由使用方扩展）。
  - `Runtime/Attr/AttributeType.cs`：`enum AttributeType`（Int / Float / Long / Bool），决定
    `AttributeValue.raw` 的解释方式（`AttributeValue.cs` 的 `raw` 为统一载体，Float 存 IEEE754 bits）。
  - `Runtime/Attr/AttributeValue.cs`：`struct AttributeValue : IBufferElementData`，挂在实体上的
    属性袋元素；`keyHash` 用属性名 FNV-1a 哈希（与 BT 黑板同算法、独立实现，不跨模块引用 BT），
    用名哈希而非枚举序号，保证属性增删/重排时运行时袋数据不串。
  - `Runtime/Attr/AttributeKey.cs`：`AttributeKey.Hash(string)` —— FNV-1a 64 位哈希。
  - `Runtime/Attr/IAttributeDef.cs`：属性目录行（`AttributeDef` 配置行）与框架的接缝接口
    （`Key` / `ValueType` / `DefaultRaw` / `MinRaw` / `MaxRaw`）。使用方用配置管线生成的配置行去
    实现它，框架只读接口，零耦合不认识 "HP" / "ATK" 等具体属性名。
  - `Runtime/Attr/IAttrBag.cs`：类型安全的属性读写契约（ulong key 版），Job/Burst 外使用；
    Job/Burst 内直接操作 `DynamicBuffer<AttributeValue>` + `AttributeStore` 的 ulong 重载。
  - `Runtime/Attr/AttributeStore.cs`：基于 `EntityManager` 的主线程读写 API，按 `keyHash` 线性查找
    （几十个属性内足够）；找不到 key 时 Get 返回调用方默认值、Set 为 no-op（袋即声明过的属性集合，不自动扩容）。
  - `Runtime/Attr/AttributeInitializer.cs`：`Init<T>(em, e, List<ConfigRowRef> refs)`
    把"实体引用了哪些属性"（编辑器勾选得到的 `ConfigRowRef` 列表 = **数据**，不生成代码）初始化成
    `DynamicBuffer<AttributeValue>`；默认值按 `[MinRaw, MaxRaw]` 钳制（Float 按 double 数值钳制后回存
    bits），运行期 `Set` 不再钳制（袋即运行时真相，配置边界只约束默认值）。
  - `Runtime/Attr/AttrBag.cs`：`readonly struct AttrBag : IAttrBag`，包 `(EntityManager, Entity)`，
    转调 `AttributeStore`。使用方 codegen 的枚举版 `AttrBag` 在内部把枚举经哈希映射后转调此处。
  - **codegen 便利层（使用方基于属性目录生成，不进框架）**：`enum AttrKey`（int 序号，加属性同步增长）
    + `AttrKeyMap.Hash[]`（枚举序号 → FNV-1a 哈希）+ 枚举版 `AttrBag`（实现 `IAttrBag`，暴露
    `GetInt(AttrKey.ATK)` 这类友好重载）——零手写 key、IntelliSense、拼错编译期报错。
  - 交互原型：`Documentation~/prototypes/attribute-config-3.html`（编辑 + 枚举 `IAttrBag` 用法演示，jsdom 冒烟通过）。
  - **通用属性配置系统（Attr）四大优化（单一清单 / 代码生成 / 预设自动初始化 / 编辑器校验）**：在核心
    8 文件基础上补齐"更少手写、更多生成、更易用"的工具链（用户选定四个方向全做）：
    - **单一属性清单（B）**：`Runtime/Attr/AttributeCatalog.cs` —— `AttributeCatalog : ScriptableObject`
      （菜单 `HYC Framework/Attributes/Attribute Catalog`）持有 `List<AttributeCatalogEntry>`
      （key / type / defaultRaw / minRaw / maxRaw），成为所有派生产物的**单一真源**；`ToValue()` 把一条目
      烘成 `AttributeValue`（FNV-1a keyHash + 按 [min,max] 钳制）。
    - **内置代码生成器（A）**：`Editor/Attr/AttributeCodeGenerator.cs` + `AttributeGenerateWizard.cs`
      （`ScriptableWizard`，独立文件）→ 由目录生成三件套到 `Assets/HYC/Generated/Attributes/`：
      `<prefix>AttrKey.cs`（`enum`，序号 = 目录顺序）、`<prefix>AttrKeyMap.cs`（`static ulong[] Hash`
      由 `AttributeKey.Hash` 算出、`AttributeType[] Type`）、`<prefix>AttrBag.cs`（实现 `IAttrBag`，
      暴露 `GetInt(AttrKey.ATK)` 这类友好重载，零手写 key、IntelliSense、拼错编译期报错）。完全生成、
      无 `#region USER`；`AttributeCatalogEditor` 内「生成属性访问器」按钮与菜单
      `HYC Framework/Attributes/Generate Accessor` 打开向导，`OnWizardUpdate` 先过 `AttributeValidator`。
    - **预设 + 自动初始化（C）**：`Runtime/Attr/AttributeSetAsset.cs`（`AttributeSetAsset : ScriptableObject`，
      菜单 `HYC Framework/Attributes/Attribute Set`）勾选目录条目、`OnValidate` 调 `Rebuild()` 把所选
      属性烘成 `List<AttributeValue>`；`AttributeSetRef`（托管 `IComponentData`，持 `asset` 引用）挂在实体上；
      `AttributeInitSystem : SystemBase` 每帧查「有 `AttributeSetRef` 但无 `AttributeValue` buffer」的实体，
      `AddBuffer` 后把预设值灌入，免去手写初始化循环。
    - **编辑器 + 校验（D）**：`Editor/Attr/AttributeCatalogEditor.cs` / `AttributeSetAssetEditor.cs`
      （`[CustomEditor]`）提供条目管理与「勾选即加属性」UI；`AttributeValidator.Validate` 返回
      `List<AttributeIssue>`（空 key / 重名 / 非法 C# 标识符 / min>max / 默认值越界 / Float bits 为 NaN·Inf），
      向导与目录编辑器共用。
    - **独立编辑窗口（B 的可视化入口）**：`Editor/Attr/AttributeCatalogWindow.cs`（`EditorWindow`），
      菜单 `HYC Framework/Attributes/Attribute Catalog Editor` 打开，自动绑定选中 / 首个 `AttributeCatalog`，
      可就地编辑 `entries` 并触发「生成访问器」「校验目录」；与资产 `Inspector` 编辑器并存。
      窗口顶部两个分页：**`属性目录`**（类型感知表格：Float 显示小数 / Bool 勾选框 / 整数，行首 ≡ 拖拽重排、
      行尾 ✕ 删除、底部「＋ 添加属性」）与 **`属性组`**（组装 `AttributeSetAsset`：左列工程内全部组资产、
      右列从目录勾选 key 并即时 `Rebuild()` 烘焙 `values`，「＋ 新建属性组」自动绑定当前目录）；
      复用 `AttributeSetAssetEditor` 的勾选逻辑，与资产 `Inspector` 行为一致。
    - **解耦（D）**：`ConfigRowRef` 由 `HYC.Framework.Talent`（`TalentTreeAsset.cs` 内联类）**迁至
      `Runtime/ConfigRowRef.cs`（`HYC.Framework.Config`）**，消除 `Attr → Talent` 的反向依赖；
      `TalentTreeAsset.cs` / `TalentGraphIMGUI.cs` 加 `using HYC.Framework.Config;` 并移除内联定义。

### Fixed（示例加固，2026-10-06 血泪案）

- **🔴 示例会把宿主工程的本地化表整张洗掉（`HYCSimple` 示例侧安全加固）**。
  `LocalizationManager` 是**进程级静态单例**，而 `Reload(folder)` 的第一步是把旧状态全部清空
  （`mIDs/mLangs/mTexts/mLang2Index/mKey2Index = null`）再按目标目录重填。宿主工程
  通常在 `[RuntimeInitializeOnLoadMethod]` 阶段已从 `StreamingAssets/Localization` 加载了自己的 key 表，
  而 `HYCSimpleLocDemoSystem` 作为普通 `SystemBase` 会被自动拉进 World，第一次 `OnUpdate` 就
  `Reload` 到示例自己的 3 条数据 —— 宿主整张表当场丢失，现象是**主菜单全线 `未找到Key : xxx`**，
  唯独 `LocalizedBase.Key` 传空（走 `if (!string.IsNullOrEmpty(Key))` 守卫跳过刷新）的按钮保留硬编码文本；
  又因为示例每帧兜底，宿主**重导多少次本地化都会被下一帧洗掉**，极难定位。
  加固三处：
  - 4 个示例 System（`Loc` / `BT` / `Config` / `Attr` 的 `*DemoSystem`）全部加 `[DisableAutoCreation]`，
    不再自动进 World；改由 `HYCSimpleSceneBootstrap`（MonoBehaviour，用户显式挂场景才生效）
    用 `world.GetOrCreateSystemManaged<T>().Update()` 手动驱动，并支持逐项开关。
  - 新增 `HYCSimpleLocSampleData.CanTakeOver()`：全局表非空且不含示例 key → 判定为宿主数据，
    **跳过 `Reload`** 并打黄色警告；`EnsureLoaded()` 改为返回 `bool`（是否接管），
    调用方据此决定能否调用 `SetLanguage`（不接管时不改宿主语言）。
  - `README.md` / `Loc/AI-NOTES.md` 补「示例默认不自动运行」与雷区 #8（含上述现象的最小复现特征），
    并新增「宿主回归」验证项。
- **示例树 TreeId 撞车宿主常用 Id**：`HYCSimpleBTDemoSystem` / `HYCSimpleBTTreeBuilder` 的示例树 Id
  由 `1001` 改为 **`900001`**（`1001` 是 Player/第一关/第一棵树的高频业务 Id，示例导出会覆盖宿主自己的
  `1001.blob`）；`BT/AI-NOTES.md` 新增雷区条目并同步验证清单为 `900001.blob`。
- **菜单路径统一：BT「导出 Blob(打包用)」由顶层 `Tools/HYC/BT/…` 迁到 `HYC Framework/BT/…`**。
  全框架 23 个菜单项里 22 个都在 `HYC Framework/<分类>/…` 下，唯独这一项残留在早期的 `Tools/HYC/…`
  命名空间，造成「同一个 BT 模块，编辑器在 `HYC Framework/BT/`、导出却在 `Tools/HYC/BT/`」的割裂。
  2.0.6 进一步统一为**全英文命名** **`HYC Framework/BT/Export Blob (For Build)`**
  （`Editor/BT/BTBlobExporter.cs` 的 `[MenuItem]`）；
  同步订正 `Runtime/BT/BTBlobLoader.cs` 两处提示文案、`manifest.txt` 注释、包 `README.md`、
  `Samples~/HYCSimple/BT/AI-NOTES.md`，以及 `Documentation~/01`、`Documentation~/02`、`Documentation~/80`~`84`、`Documentation~/90` 的菜单表；
  顺带订正 `Documentation~/80` / `Documentation~/81` / `Documentation~/84` 里把 BT 编辑器误写成 `Tools/HYC/BT Editor` 的旧错
  （正确路径一直是 `HYC Framework/BT/BT Editor`）。
- **天赋树：节点子资源无法持久化（`TalentNode` 类名与文件不匹配）**。Unity 只给「与文件同名的类」
  生成 `MonoScript`，而 `AssetDatabase.AddObjectToAsset` 写子资源时必须解析到它——`TalentNode` 原先
  定义在 `TalentTreeAsset.cs` 里，导致写出的节点子资源以 "missing script" 落盘、重新导入后变成 `null`
  （现象：树里节点全没了、连线全悬空、左栏计数还在）。已把 `TalentNode` 移到独立文件
  `Runtime/Talent/TalentNode.cs`。
- **天赋树：旧格式树资产不再是"一屏悬空连线"**。2.0.6 之前保存的树，`nodes` 是内联数据，改子资源后
  读不出来。现在校验器明确提示「节点数据已失效」，画布上给出说明 +「清理失效节点」按钮，
  左栏节点计数改为「有效/总数 ⚠」。
- **天赋树：修掉"新建节点后画布依旧空白、minimap 却看得到节点"**。根因：`ZoomToFit()` 在一棵
  **节点全为 null**（旧格式失效）的树上运行时，min/max 停在 `±float.MaxValue`，算出
  `Pan ≈ ±3.4e38`、`Zoom = 0.25`；此后 `ScreenToCanvas` 与视口裁剪
  （`NodeRect(n).Overlaps(_visibleCanvasRect)`）双双崩坏，任何新节点都被判为不可见。
  修复：① `ZoomToFit` 只统计有效节点、无有效节点时复位视图而非算出垃圾 Pan；② 新增
  `SanitizeViewAndPositions()`，每帧自愈——把离谱的 `Pan/Zoom` 复位、把离谱的节点坐标重排到网格
  （已损坏的旧资产打开即自动修复）；③ `AddNode` 落点增加兜底，视图被污染时先修复再重算；
  ④ 「清理失效节点」后顺手自愈并重新取景。
- **天赋树：「生成代码」对话框报「没有可生成的天赋树资产」**。根因同 `TalentNode` 那条——文件名规则：
  `TalentGenerateWizard : ScriptableWizard` 原先挤在 `TalentCodeGenerator.cs` 里，Unity 无法为其生成
  `MonoScript`（窗口顶部 `Script` 槽显示 `None (Mono Script)`），导致窗口字段无法序列化、`asset` 丢失。
  已拆到独立 `Editor/Talent/TalentGenerateWizard.cs`，并在 `OnWizardUpdate` 加静态兜底
  （`asset == null` 时从 `_pendingAsset` 恢复）。

## [2.0.5] - Unreleased

### Added
- **存档存储（`Runtime/Save/`）**：按**类型**存取可序列化对象，是配置（只读 Blob）的可写 counterpart。
  - `SaveManager`（namespace `HYC.Framework.Save`，静态）：`Save<T>(data)` / `Get<T>()` /
    `GetOrCreate<T>()` / `Has<T>()` / `Delete<T>()` / `DeleteAll()` / `Init(SaveOptions)`。
    类型即键，文件落在 `Application.persistentDataPath/Save/<类型全名>.dat`。
  - `ISaveSerializer` + 两个实现：`NewtonsoftSaveSerializer`（默认，支持 Dictionary / 多态 /
    顶层 `List<T>`，构造可传 `prettyPrint`）与 `JsonUtilitySaveSerializer`（零依赖备选，
    但不支持 Dictionary / 多态 / 顶层 `List<T>`）。
  - 存储层本分的三条保证：**原子写**（先落 `.tmp` 再换名，写一半崩不留半截文件）、
    **坏档改名 `.corrupt_<时间戳>` 备份绝不覆盖**、**格式版本写在文件里**（`SaveEnvelope.formatVersion`，
    不匹配时按坏档处理）。读写即时落盘、无内存缓存。
  - 明确**不做**的事（属表现层 / 玩法层，归使用方）：存档槽、列表界面、摘要、自动保存时机。
    想要多档就自己存 `List<T>` 或自己定义类型。
  - 依赖新增 `com.unity.nuget.newtonsoft-json@3.2.1`（写进 `package.json` 与 Runtime asmdef references）。
  - 文档：`Documentation~/52-存档存储.md`（架构 / 关键类 / 用法 / 9 条坑）。
- **天赋树模块（Talent）**：可视化编辑天赋树 + 运行期只读查询，**黑板属性引用配置表**。
  - `Runtime/Talent/TalentTreeAsset.cs`：`TalentTreeAsset`（ScriptableObject）+ `TalentNode` /
    `TalentLink` / `TalentCost` / `TalentAttribute` / `ConfigRowRef`。
    **节点没有分类**——天赋节点不像行为树需要 Selector / Sequence / Action 那类功能性区分，
    图上每个节点的区别只在「叫什么名字」和「消耗什么」，所以 `TalentNode` 只有
    名称 / 消耗 / 最高等级 / 编辑器坐标，没有玩法语义的枚举。
    `Runtime/Talent/TalentTree.cs`：`TalentTree` 只读视图（`Build` 建索引、`GetNode` /
    `PredecessorsOf` / `SuccessorsOf` / `Validate` 运行期自检）。
  - **资产刻意放在 Runtime 程序集**：行为树的 `BTTreeAsset` 在 Editor 程序集，打包后一棵树都拿不到，
    不得不补一条「导出 Blob → 运行期读回」的链路，还落了个「编辑器能跑 ≠ 真机能跑」的坑。
    天赋树数据量小、查询不频繁，直接序列化即可，打包即用，不需要那条链路。
  - **属性来自配置表**：`TalentAttribute.key` 是树内唯一符号，`sourceRow`（`typeName` +
    `ConfigId.id`）指向配置表某一行。天赋树不认识"力量"是什么，只认识 key。
  - **图必须是有向无环图**：编辑器拉线时做环检测直接拦截，校验器与运行期 `Validate` 都会查。
  - `Editor/Talent/TalentGraphIMGUI.cs`：**画整个编辑器**，不止画布——工具栏(21px) / 左栏资源面板(210px) /
    画布 / 右栏分段面板(262px) / 底栏校验(88px) / 右下 minimap，逐块与 BT 编辑器对齐
    （同一个 `DrawGUI` 顺序、同一套常量、同一套手绘滚动条）。节点几何沿用垂直流
    （上方入 / 下方出、贝塞尔切线沿 Y 轴），含视口裁剪、平移缩放、框选、右键菜单、错误节点描红、
    BFS 分层自动布局。
  - `Editor/Talent/TalentTreeWindow.cs`：菜单 `HYC Framework/Talent/Talent Tree Editor`。
    **薄壳宿主**——只建一个 `VisualElement` + `IMGUIContainer(() => _graphIMGUI.DrawGUI())`，
    一个像素都不画。含资产被删后的 `Update()` 守卫（行为树编辑器当年漏过，删完树整屏空白无人恢复）。
  - **外观与 BT 编辑器共用一份样式**：不另建 `TalentStyles`，直接 `using HYC.Framework.BT.Editor;`
    复用 `BTEditorStyles`（调色板 / 圆角盒 / 圆点 / 贝塞尔 / 画布底色）。改一次两边同时生效，
    "两个编辑器看起来一样"是结构上的一样，不是抄一遍数值。
  - `Editor/Talent/TalentTreeValidator.cs`：节点 id 重复 / 悬空连线 / 环 / 孤立节点 /
    消耗引用了黑板上没有的属性 / 属性没绑配置行 / 属性无人使用 / treeId 跨资产冲突。
    节点没有分类概念，因此不做"起点数量"之类的检查——多入口是合法的。
  - `Editor/Talent/TalentConfigPicker.cs`：**独立居中的**配置行拾取窗口（560×600），扫描带
    `[CfgAsset]` 的类型实例，复用框架已有的 `ConfigIdService.TryReadId`，不自己反射 ID 字段。
    含搜索框、配置表分类筛选、↑↓/Enter/Esc 键盘导航、行尾资产路径。
  - 文档：`Documentation~/53-天赋树.md`；视觉原型 `Documentation~/prototypes/talent-tree-editor.html`。
- **行为树打包支持（补齐缺口）**：`BTTreeAsset` / `BTBlobBuilder` 位于 Editor 程序集，且 `BTAutoRegisterOnPlay`（进 Play 自动注册）是编辑器钩子——打包后两者都不存在，真机拿不到任何树。现补上与配置管线（`StreamingAssets/ConfigBlob` + `TryRead`）同构的打包路径：
  - `Editor/BT/BTBlobExporter.cs`：菜单 `Tools/HYC/BT/导出 Blob(打包用)`，把全工程树资产导出为 `Assets/StreamingAssets/BTBlob/<treeId>.blob` + `manifest.txt`（导出前清空旧产物，避免删树/改名后残留）；`ExportAll(dir)` 可供构建流程直接调用。
  - `Runtime/BT/BTBlobLoader.cs`：`LoadAll()` / `Load(treeId)`，`BlobAssetReference<BTRootBlob>.TryRead` → `BTManager.Register`；清单缺失时回退扫描目录；检测到 `jar:`（Android APK 内）路径时给出明确报错而不是静默失败。
  - `BTBlobBuilder.BuildToFile(asset, path, version)`：把树资产直接写成 Blob 文件，与 `Build` 共用同一段构建逻辑（`Fill`），两条路产物字节一致。
- 文档：`82-BT-运行时与Blob` 新增「七、打包：导出文件 → 运行时读回」（含格式版本、Android StreamingAssets 限制与绕法）；`80-行为树-总览` 补打包链路图、菜单入口与「编辑器能跑 ≠ 真机能跑」注意事项。
- **配置 / BT 面板：保存并导出 + 全量清理后全量导出**：
  - `Editor/DataEditor/ConfigExportService.cs`：新增 `SaveFolder(folder)`（递归 `SetDirty` + `SaveAssets`，跳过 `ConfigTemplate` 与非本命名空间 SO）与 `CleanAndExportAll(client, server)`（先清空 `ClientExportDir` / `ServerExportDir` 下的 `*.blob`，再存盘后逐类型 `ExportAll`，返回成功导出的类型数）。
  - `Editor/DataEditor/ConfigDataTree.cs` + `ConfigDataWindow.cs`：数据编辑器新增根目录右键「全量清理后全量导出」与工具栏「全量导出」按钮，配置文件 / 文件夹右键新增「保存并导出」。
  - `Editor/BT/BTBlobExporter.cs`：新增 `ExportFolder(folder)`（递归该目录下全部 `BTTreeAsset`，先存盘再导出）与 `ExportTrees(trees)`（只覆盖这批 blob，不清空目录，导出后 `SyncManifest` 重建清单）；`TreeTypeFilter` 由 private 改 public。
  - `Editor/BT/BTGraphIMGUI.cs`：BT 编辑器 File 菜单新增「全量清理后全量导出」，单棵树 / 文件夹右键新增「保存并导出」。
- **文档：补齐枚举配置（此前该能力无文档）**：新增 `Documentation~/13-枚举配置.md`——枚举定义资产 → 生成 C# 枚举类 → 配置字段引用的完整机制、`ValueOf` 的 **1 基**（`index+1`）与 Flags（`1<<index`）数值约定、**配置类字段是枚举类型而 Blob 字段是 `int`** 这一最易误判点、校验规则与 9 条踩坑（含从 0 基手写枚举迁移要 `+1`、脚本化 `EnsureEnumDefs()` 必须排在 OutputDir 清理之后）。`11-字段类型与导出设置` 的 `Enum` 行、`Documentation~/README.md` 索引、`90-编辑器工具链` 同步更新。
- **文档：新增 `Documentation~/02-操作手册-按任务.md`（处方型，补齐「读完知道怎么做」的缺口）**：现有各篇都是「机制说明」（有什么、是什么），缺「要完成 X 按顺序做这些」。02 篇按任务组织——新增配置表（**脚本驱动 / 编辑器驱动两条路**，此前只讲了编辑器一条，而多数使用方工程都是脚本驱动）、字段类型与导出模式决策表、枚举字段步骤、运行期读配置、行为树从零到跑通（含 `BTInterpreterSystem` 是 struct、须用 `GetOrCreateSystem<T>()`）、新增 UI 窗口、**基类 / 接口一览表**、「改完必须重跑什么」清单、菜单路径速查。另含两条易漏铁律：UI 类必须写 `partial`、引用 `UpdateGroup_*` 必须 `using HYC.Framework.Dots;`。
- **文档订正（菜单路径此前写错，会直接误导 AI）**：行为树编辑器实际是 `HYC Framework/BT/BT Editor`，`01` / `90` 两篇误写为 `Tools/HYC/BT Editor`（已订正）；`01` 篇列出的 `HYC Framework/Config/Generate Config` **并不存在**（已移除）；`90` 篇补上遗漏的 `HYC Framework/Localization/Editors/Scan Key Usage` 与两个 UI Binder 生成变体。全部菜单路径已逐条比对源码 `[MenuItem]`。

### Changed
- `BTBlobBuilder` 内部把「结构校验」与「构建填充」抽成 `Validate` / `Fill` 两个私有方法，供 `Build` 与 `BuildToFile` 共用。**对外 API、校验规则与产物行为完全不变**（纯内部重构，非破坏性变更）。

### Fixed
- **天赋树：节点「本地化 Key」改成只能选、不能手填**：原先是个自由输入框，key 拼错了编译期和
  校验器都发现不了，要到运行期界面空白才暴露。现在这一行**没有输入框**，只有一个按钮 +
  复用配置数据编辑器同一套 `LocKeyPickerWindow`（折叠多级菜单 + 顶部「搜索 key…」）。
  按钮三态配色：未选 = 琥珀、已选 = 正常（tooltip 显示当前语言翻译）、
  已选但表里查不到 = 红；右侧 `×` 或右键清空。
  ⚠️ 只有在 `LocAccess.GetKeys()` 确实非空时才判定"key 不存在"——本地化数据没导入时不乱标红。
  顺带修掉一个编译错误：`DrawBlackboardSection` / `DrawNodeSection` 用了 `Event` 却没接 `Event e`
  参数（CS0103），调用链 `DrawGUI → DrawRightPanel(Event e) → DrawXxxSection(x,y,w)` 中间把事件断了。
- **天赋树编辑器：点左栏的树，右边画布什么都不显示（整窗重写）**：三处叠加——
  ①**换树不换实例**：`Pan` / `Zoom` / 选中集都是 `TalentGraphIMGUI` 的实例字段，
  换树只调 `SetAsset()` 会带着上一棵树的缩放平移去画新树，新树布局在原点附近时画布看起来就是空的；
  ②**没有自动适配**：切过去后没有 `ZoomToFit`，节点在视口外；
  ③**界面分家**：原先窗口画 chrome（GUILayout 三栏）、画布类只画画布，两边各存一份布局常量。
  修复：按 BT 编辑器的最终形态重写——`OpenTree` 每次 `new TalentGraphIMGUI(asset)`，
  构造 / `SetAsset` 时置 `_pendingFit`，等 `DrawGUI` 拿到真实 `_canvasRect` 后做一次 `ZoomToFit`；
  窗口退化为薄壳，界面 100% 由画布类绘制；视觉直接复用 `BTEditorStyles`（不再自带样式类）。
  顺带修掉：左栏列表未落盘的"临时树"不可见（现单独顶一行"(未保存)"）、
  `OnGUI` 回调里重建 `IMGUIContainer`（新建/切树统一走 `EditorApplication.delayCall` 推迟一拍）、
  端口命中晚于节点命中导致连不上线。
- **天赋树：配置行拾取下拉太窄、不好点**：`TalentConfigPicker` 从 `ShowAsDropDown` 薄条
  改为独立居中窗口，带搜索框 / 分类筛选 / 键盘导航 / 行尾资产路径；
  打开时先关掉已存在的重复实例，`Pick()` 先把回调置 null 再调用以防重入。
- **行为树编辑器在零资产时打不开**：`BTGraphWindow` 原先用 `ShowEmptyState()` 只显示一行「没有行为树资产，用工具栏 File → 新建行为树 创建」，但工具栏（File 菜单）本身由 `BTGraphIMGUI.DrawGUI()` 绘制，而 `DrawGUI` 第一行就是 `if (_asset == null) return;`——空状态下工具栏根本不渲染，提示指向一个不存在的入口，是死胡同。修复：`BuildUI` 在零资产时改为建立一棵**仅存于内存的临时树**并直接打开完整编辑器（工具栏 / 画布 / 左资源面板都正常），左面板此时为空列表；新增 File → **保存** 菜单项（`OnRequestSave` 回调），首次保存才把临时树落盘到 `Assets/BTTrees/`。不再自动写文件，避免「只是打开看一眼就多一个 NewTree_xxx.asset」。
- **删除当前打开的树后窗口全空白**：左面板「删除」或 Project 窗口删除当前树后，`_current` 成为已销毁引用（Unity 重载 `==` 判 null），`DrawGUI` 首行拦截整窗绘制，而 `BuildUI` 只在 OnEnable 跑一次，无人恢复。修复：窗口新增 `Update()` 守卫，检测到 `_current` 被销毁即自动重开——还有其它树就开第一棵，一棵都没有就回内存临时树（与零资产启动行为一致）。
- **新建的空树开局就是 2 条校验错误**（缺少 Root 入口节点 / 树为空）：校验器与导出器都正确地要求 Root，但新建树没有入口、也没人告诉用户从哪开始。修复分两层：①校验与引导解耦——**零节点树（临时树/新建树/清空画布后重开）视为"尚未开始编辑"的初始态**：画布中央出引导文案（`DrawEmptyCanvasHint`），校验静默、底栏零报错；画布上有任何节点后恢复完整校验。②`BTTreeAsset` 新增 `EnsureRootNode()` 供**程序化建树**调用——编辑器 UI 特意不预置 Root：孤立的入口节点会立刻触发「Root 未连线」报错，与引导态哲学冲突。
- **节点端口点不到、拖不了线**：输出端口圆心画在节点矩形**外**（`xMax + 6`），而按下判定先要求命中节点矩形（`NodeAt >= 0`）才进入端口检查——点在可见圆点上时 `NodeAt == -1`，端口永远点不到。修复：按下时先对全部可视节点做端口距离命中（`PORT_HIT=12`），端口命中优先于节点选中/拖动；松手落点（`EndPendingConnect`）本就是纯距离判定，无需改。
- **节点圆角显示成直角**：`BTEditorStyles` 的 9-slice 圆角纹理（圆角外透明）下面垫了两层方形 `EditorGUI.DrawRect`（身体打底 + 头部色条），透明圆角处透出方底。修复：撤掉方形垫底——身体纹理自带 `NodeBody` 填充 + 描边，头部白底纹理由 `GUI.color` 染成分类色，圆角 6px 正常呈现。
- **行为树连线方向与 NodeCanvas 不符（端口在左/右、横线）**：原端口几何照搬 FlowCanvas 的**水平流**（输入在左缘、输出在右缘、贝塞尔切线沿 X 轴），但 NodeCanvas 行为树是**垂直流**（输入在顶边居中、输出在底边居中、连线自上而下）。修复：端口位置改为 `InputPortPos=(center.x, yMin - 6)` / `OutputPortPos=(center.x, yMax + 6)`，贝塞尔切线改沿 Y 轴（`ty = |Δy|·rigidity`）；端口命中、连线预览、落点判定全部跟随新几何；`DecorateNode` 的装饰节点由「放在左侧」改为「放在被装饰节点正上方」（垂直流里装饰节点是父）。节点边框描边加厚到 2px，深色画布上更立挺。
- **从端口拖出连线特别卡、不跟手**：节点拖动每帧走 `MarkDirty`（内部 `OnRepaint`）所以平滑；**连线拖动在 `MouseDrag` 事件里既不 `Use()` 也不请求重绘**，预览线只靠偶发的窗口重绘刷新。修复：`_pendingSrcId` 存在时 `MouseDrag` → `e.Use() + OnRepaint`。拖拽端帽同时改为实心小圆（原 16px 半透明大圆发虚）。
- **节点底色/边框和 NodeCanvas 原版不一致**：三个来源——①画布底 `BG=(0.24,0.24,0.27)` 比节点体 `NodeBody=(0.21,0.21,0.25)` 还亮，节点整个「隐」进背景只剩个框，看起来像半透明（原版是**暗底 + 明显更亮的节点面板**）→ BG 压暗到 0.15、节点体提到 0.23、边框提到 0.40；②`DrawNodeShadow` 用**方形 `DrawRect`** 垫在圆角节点后，四角露出方角 → 改用 9-slice 圆角阴影纹理（`NodeShadowStyle`，此前定义了从未用上）；③头部纹理四个角全圆（注释写「仅顶部」但实现不是）且渐变把分类色压暗 22%（0.78 起步）→ 底部直角、顶部圆角、纯白均匀纹理（去掉渐变）。
- **节点「一个色块一个色块」的块状瑕疵**：手搓纹理 `MakeRounded` 节点体内部带「顶部 40% 5% 白高光」、头部带渐变，被 9-slice 拉伸后变成横跨整节点的大色带；描边当时被加粗到 2px 让四角出现小方块。修复：**节点体/头部内部改为纯色均匀**（任何内部渐变经 9-slice 拉伸都会成色块），描边回到 1px。纹理为懒生成单例，域重载/重开窗口后生效。
- **节点/连线样式与 NodeCanvas 不完全一致（终版方案：直接用原版纹理）**：程序化手搓纹理无论怎么调都无法与原版逐像素一致（本轮仍出现块状瑕疵）。`BTEditorStyles` 彻底废弃全部程序化纹理（`MakeRounded`/`MakeHeader`/`MakeShadow`/`SignedRound` 等全删），改用 NodeCanvas 原版纹理（用户自有资产，拷贝至 `Editor/BT/Styles/Textures/`：Window/WindowShadow/WindowHighlight/WindowHeader/simpleBox/NodePort/NodePortHover/NodePortConnectedHover/Bezier/Circle 共 10 张），GUIStyle 的 border/overflow/padding 逐项取自 `StyleSheetDark.asset`。绘制逻辑严格对齐 `Editor.Node.cs` / `Editor.Connection.cs`：
  - 节点绘制顺序 = 原版：选中整体染色 `(0.9,0.9,1)` → 身体(Window.psd) → 阴影(windowShadow，直接用 node.rect，外扩由 overflow(9,7,10,10) 负责，不再手工偏移) → 头部(windowHeader 染分类色) → 标题(windowTitle 白字)；
  - 端口 = 原版：**只有底部一个输出端口**——simpleBox 容器条画在 `Rect(x, yMax-2, width, 12)` + 12×12 端口圆（`nodePortConnected`=NodePortHover / `nodePortEmpty`=NodePort，hover 态由 GUIStyle 自动切换）；**顶部不再画输入端口**（原版如此）；输入端点改为 `(center.x, yMin)`（原版连线落点即顶边，无 6px 外凸）；连线落点判定改为原版的「松手落在目标节点矩形内即连接」；
  - 连线 = 原版 `DrawConnection`：阴影贝塞尔控制点写法逐字对齐（`from + shadow + fromT + shadow`）、末端 16×16 Circle.png 圆头（`color.WithAlpha(1)`）；拖拽预览 = 原版 997-998：单条贝塞尔（Resting a0.8, size 3），去掉自创的阴影与端帽；
  - minimap = 原版 `DrawMinimap`：`Grey(0.5)·a0.85` 染 windowShadow 直接画容器矩形（去掉 -4 外扩）。
  - 旧的选中「四边描边矩形」删除，选中表现 = 原版整体染色。
- **画布节点图与 NodeCanvas 一模一样（Option B 收尾）**：在「终版原版纹理」基础上补齐原版 play 态的两处视觉：①节点**状态高亮**（`windowHighlight`，WindowHighlight.psd）——选中（编辑态）染 Resting 浅蓝 `(0.7,0.7,1,0.8)`、play 态且节点有运行结果时染对应状态色（严格对齐 `Editor.Node.cs` 287-297 的原版 `if/else` 分支）；②节点左上角 **16×16 状态图标**（StatusSuccess/Failure/Running.png，原版 `ShowStatusIcons` 443-459）。为此在 `BTManager` 新增编辑器调试快照（`UNITY_EDITOR` 守卫的 `EditorDebugEnabled` + `TryGetEditorLiveStates`，按 blob 节点索引 = 资产 `Nodes` 列表序 暴露每节点最新 `BTNodeState`），并在 `BTGraphWindow.Update` 于 play 模式置 `EditorDebugEnabled=true` 并持续 `Repaint`，使 play 模式下画布实时反映节点成功/失败/运行中状态（与 NodeCanvas 行为一致）。新增的 3 张状态图标纹理同样拷贝自用户自有 NodeCanvas 资产。

## [2.0.4]

### Added
- 行为树（BT）编辑器与运行时解释器：可视化 `BTTreeAsset` 编辑、`BTRootBlob` 序列化、`BTManager` 注册、`BTInterpreterSystem` 逐帧解释执行、运行时黑板（`BTBlackboardRuntime`）、自定义节点（`BTCustomNode` + `BTNodeRuntimeRegistry` 反射扫描）、断点调试。
- 配置管线扩展：新增配置字段类型（行为树引用、Addressable、多语言 Key、引用、枚举等）。

### Changed
- 热键系统改用 action-name 字符串（`HotkeyActionNames`）分发，取代原 `HotkeyID` 枚举。
- 升级为可发布的 Unity 包：完善 `package.json` 发布字段（documentationUrl / changelogUrl / licensesUrl），补充 README / LICENSE / CHANGELOG。

## [2.0.3] 及更早

- DOTS / ECS 运行时基建（`Bootstrap` / `Simulation` / 分层 `UpdateGroup`）、消息系统。
- 配置管线（Excel / 模板 → Blob）、多语言本地化（含敏感词）。
- ECS UI 系统（`UIManager` / `AbsUISystem` / `ComponentBinderTable`）。
- 输入 / 热键、Timeline 过场。
- 编辑器工具链（配置生成、组件绑定代码生成、本地化 Key 管理）。
