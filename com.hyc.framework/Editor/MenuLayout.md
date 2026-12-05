# HYC Framework 编辑器菜单布局

> 本文件是**菜单结构的唯一真源**。改动任何 `[MenuItem("HYC Framework/...")]` 时，
> 必须同步更新本文件与引用了该路径的文档，否则会留下失效路径。
>
> 最后核对：2026-11-22

---

## 一、Unity 菜单 priority 的坑（为什么会莫名出现分隔线）

Unity `MenuItem(itemName, isValidateFunction, priority)` 的 `priority` **不只是排序**，
它还隐式控制**分隔线**：

> **相邻两项的 priority 差值 ≥ 11 时，Unity 会在它们之间画一条分隔线。**

官方文档原文（2022.3 / 2023.2）：
> "If a menu item has a priority value that is 10 or greater than the item that precedes it,
> a separator line divides the two menu items from each other in the menu."
> 注意示例里用 100 与 111（差 11）才有线，**改成 110（差 10）就没有线**。

### 本框架的踩坑记录（两次）

**第一次（错）**：`HYC Framework/BT/导出 Blob(打包用)` 写了 `priority = 30`，而它前一项 priority 为 0，
差值 30 ≥ 11⇒ **BT 子菜单上方凭空多出一条分隔线**，视觉上像是"HYC Framework 标题"与"BT"分属两个分组。

**第二次（对）**：为做三档分级，给**每个**菜单项都显式给了 priority。
注意——**不能只给父菜单的首项**：Unity 的排序作用于**每一个叶子菜单项**，
**没写 priority 的项默认是 `1000`**（不是 0！），会直接沉到整个菜单的最底部、
越过 `Settings(200)` 与 `Samples(210)`，看上去像"掉队的孤儿项"。
所以 20 多个菜单项**逐个**都标了值（见第二节结构图右侧的数字）。

> ⚠️ **这个默认值 1000 踩过一次**（2026-10-20）：`HYC Framework/Input/Generate Input Components`
> 忘了写 priority，结果 `Input` 分组出现在 `Samples` 之后再无分组线，
> 与「Input 是每天用的内容制作能力」的定位完全相反。`verify-gate.sh` 第 8 项现在会静态抓"缺 priority"。

**最终约定**：

1. **每个 `[MenuItem]` 都必须显式写 priority**，且值必须落在第二节结构图标注的区间里。
2. **档内相邻差 ≤ 10** ⇒ 不画线；**档间差 ≥ 11** ⇒ 自动生成分隔线。
3. **父菜单的排序由它首个子菜单的 priority 决定**，所以父菜单顺序也是靠首项的 priority 控制的。
4. 想新增/删除菜单，必须重新核算整套 priority，否则会意外产生或消除分隔线。

---

## 二、菜单结构（2026-10-07 整理后）

```
HYC Framework/
│   ══════════════ ① 内容制作（高频，每天用）══════════════
├── Config/            配置管线
│   ├── Config Window            配置模板定义（className/字段）      pri 0
│   ├── Validate Config          结构校验                          pri 1
│   ├── Data Editor              填表                                pri 2
│   ├── Reissue Duplicate IDs   复制重复 ID 手动重派发（兜底）         pri 3
│   ├── Regenerate All Config Code  一键重生成全部配置代码            pri 4
│   ├── Apply Template Icons    手动应用模板图标到 Project 窗口（兜底）  pri 5
│   ├── Check All Config Data   全量数据检查（纯检查不落盘，CI 可用）    pri 6
│   ├── Import Excel...          Excel → 模板/配置导入窗口            pri 7
│   ├── Migrate Generated Code  旧生成目录 → Assets/HYC/Generated/ 一键搬迁（有残留才可用） pri 8
│   └── Constants Editor        常量配置（左类名 / 右字段 / 生成静态类）  pri 9
├── BT/                行为树
│   ├── BT Editor                可视化编辑器（画布）               pri 10
│   ├── Export Blob (For Build)  导出 Blob 供真机加载（打包必做）    pri 11
│   └── New Tree                新建行为树（统一走 BTAssetFactory）   pri 12
├── Dialogue/          对话与 NPC
│   ├── Dialogue Editor          对话图编辑器（画布 + 试运行）       pri 13
│   ├── New Dialogue             新建对话（派发 dialogueId）          pri 14
│   ├── Validate All Dialogues   全量对话校验                        pri 15
│   ├── New NPC Profile          新建 NPC 档案（派发 npcId）          pri 16
│   └── New Catalog              新建对话目录（引导期注册）            pri 17
├── UI/                ECS UI
│   ├── Generate UI Binders                                        pri 20
│   ├── Regenerate UI Binders (Clean)                             pri 21
│   └── Generate UI Binders (Selected)                            pri 22
├── Input/             输入组件化（按 InputActionAsset 的 map 生成 IComponentData）
│   └── Generate Input Components                                  pri 25
├── Localization/      多语言
│   ├── Import/
│   │   └── Excel (Import & Build Blob)                            pri 30
│   ├── Editors/
│   │   ├── Localization Editor                                    pri 31
│   │   ├── Scan Key Usage                                         pri 32
│   │   └── Sensitive Words                                        pri 33
│   └── Settings/
│       └── Localization Settings                                  pri 34
├── Attributes/        通用属性配置
│   ├── Attribute Catalog Editor 两页：属性目录 / 属性组           pri 40
│   └── Generate Accessor        生成 AttrKey/AttrKeyMap/AttrBag   pri 41
├── Talent/            天赋树
│   ├── Talent Tree Editor                                         pri 50
│   └── Reissue Duplicate Tree IDs 复制重复 treeId 手动重派发        pri 51
├── Audio/             音频（Addressables / Wwise）
│   ├── Audio Manager                                              pri 60
│   └── Export Catalog Blob                                       pri 61
├── Scene Content/     场景内容物（关卡描述器 / 标记组件 / Blob 加载）
│   ├── Scene Content Window                                      pri 70
│   ├── Export All Blobs                                          pri 71
│   ├── Export Blob (Selected)                                    pri 72
│   └── New Scene Content Type   新建场景内容类型定义（生成标记组件）  pri 73
├── Map/               瓦片地图（47-blob 自动拼接 / Blob / 装载器 prefab）
│   ├── Map Editor            地图编辑器（画布 + 调色板 + 47 瓦片槽）  pri 74
│   ├── Export Blob (Selected)  导出选中地图 → StreamingAssets/Map/  pri 75
│   ├── Export All Blobs      全量导出地图 Blob                     pri 76
│   ├── Export Prefab (Selected) 导出装载器 prefab（运行期读 Blob）   pri 77
│   └── Validate Maps         体检（尺寸/格子数/mapId 重复/越界）     pri 78
├── Cinemachine/       相机装配（虚拟相机 rig：大脑 + 多机位）
│   ├── Rig Editor      机位编辑器（窗口直改 rig prefab）          pri 80
│   └── New Rig        新建 rig prefab（默认四机位）               pri 81
│   ══════════════ ② 通用工具（偶尔用）══════════════
├── Tools/             与具体子系统无关的通用工具
│   ├── Assets/
│   │   ├── Show Dependents                                        pri 100
│   │   └── Clean Missing References                               pri 101
│   ├── Red Dot Viewer   红点树只读状态查看（运行时调试用）           pri 102
│   └── ECS Content Export  ECS 内容导出 / catalog 合并 / 热更新发布    pri 103
│   ══════════════ ③ 项目级（低频，装一次/改配置）══════════════
├── Settings/          框架设置
│   └── Project Settings                                           pri 200
└── Samples/           示例（导入是破坏性操作，故置于末位）
    └── Import HYCSimple                                           pri 210

> **三档之间的分隔线不是画出来的，是priority 差 ≥ 11 自动生成的**：
> `Cinemachine(81) → Tools(100)` 差 19、`Tools(103) → Settings(200)` 差 97 ⇒ 恰好两处分隔线。
> 档内相邻差均 ≤ 10 ⇒ 档内不画线。**不要随意改动这些数值**，改前先读本文档第一、二节。
> （`Map/` 占用 74–78：与 `Scene Content(73)` 差 1、与 `Cinemachine(80)` 差 2，都不画线；
> 新增子项只能往 79 塞，塞不下就得整体重排 70–81。）
```

另有**不在 HYC 树内**的开发者自检菜单（刻意与使用方功能入口分开）：

```
Tools/Tests/
├── Update Public API Snapshot
└── Show Public API Diff
```

### Project 窗口右键菜单（CONTEXT，不进 HYC 树）

```
Project 窗口右键 ConfigTemplate 资产
└── Export Excel          模板 → .xlsx（3 行表头 + 数据行，见 doc12 §九）
```

CONTEXT 菜单挂在资产类型上、随右键出现，不属于「HYC Framework/」常驻功能树，
故不占三档 priority，只在项内显式给 110 避免与 Unity 自带项混排。
新增/删除 CONTEXT 项同样要更新本文件与对应文档。

### Project 窗口右键「文件夹」菜单（Assets/，不进 HYC 树）

```
Project 窗口右键「配置模板」等文件夹
└── HYC Framework/Config/Create Templates (Batch)...   批量建模板窗口（仅文件夹右键可用，validate 校验选区为文件夹）  pri 100
```

挂在 `Assets/` 下、随右键文件夹出现，不属于「HYC Framework/」常驻功能树，不参与三档 priority 核算；
内部打开 `ConfigTemplateBatchCreateWindow`，按行粘贴 `显示名,类名[|字段:类型,...]` 批量建模板，可选一键生成代码
（底层走 `ConfigAssetFactory.CreateTemplates` + `ConfigTemplateCodeGen.GenerateTemplates`）。

### Assets/Create 下的创建入口（不进 HYC 树）

这几个 `[CreateAssetMenu]` 挂在 **Assets/Create** 菜单，与 `HYC Framework/` 功能树是两个坐标系，
**不参与**三档 priority 核算：

```
Assets/Create/HYC Framework/
├── Map/Map             新建地图资产（MapAsset）     见 doc62
├── Map/Tile Set        新建瓦片集（MapTileSet）      见 doc62
├── Attributes/Attribute Catalog / Attribute Set
├── Talent/Talent Tree
└── Input/Input Component Mapping
```

### GameObject/ 下的场景内容挂载入口（不进 HYC 树）

Unity 把 `GameObject/` 菜单同时挂到顶部 GameObject 菜单与 Hierarchy 右键，
与 `HYC Framework/` 功能树是两个坐标系，**不参与**三档 priority 核算：

```
GameObject/Scene Content/Add Component...    pri 20   见 doc14 §3.4
```

菜单项只有一个：`[MenuItem]` 是静态特性，没法按工程里**动态生成**的类型注册子项，
所以点开时用 `GenericMenu` 现场列出全部 `SceneContentTypeDef`（见 `SceneContentHierarchyMenu`）。
显式给 priority 20 只是为了不与 Unity 自带的 Create 区（0–10 档）混排。
同一份菜单也由 `Scene Content Window` 工具栏「给 GO 加组件」按钮调出。
新增/删除该入口同样要更新本文件与 14 号文档。

### 已知例外：`Samples/` 下的 4 个中文项 + Dialogue 2 个英文项

`HYC Framework/Samples/` 下的创建入口中，4 个中文项**保留中文**，Dialogue 的 2 个入口跟随主菜单英文
（`创建全部示例资产` / `BT/创建示例树并导出` / `Attr/创建示例属性资产` / `Talent/创建示例天赋面板` / `Dialogue/Create Sample Assets` / `Dialogue/Add Demo Object to Scene` / `Dialogue/Create Demo Scene` / `Dialogue/Create UI Prefab`）。
它们定义在 `Samples~/HYCSimple/**/Editor/` 下，**导入示例后才出现在用户工程里**，
属于"示例使用者的操作指引"而非框架功能入口——此时用户看到的是中文界面，
中文反而更符合场景。与主菜单（全英文）的取舍不同，故不强制统一。

---

## 三、为什么这样分级（设计意图）

排序**不是按字母序，而是按使用频率与语义归属**。分三档：

| 档 | 成员 | 使用频率 | 判据 |
| --- | --- | --- | --- |
| ① 内容制作 | Config / BT / UI / Input / Localization / Attributes / Talent / Audio / Scene Content / Cinemachine | 每天都在用 | 这些是"做游戏内容"本身的能力 |
| ② 通用工具 | Tools/Assets、Tools/ECS Content Export | 偶尔用，出问题时才找 | 与具体子系统无关的通用工具 |
| ③ 项目级 | Settings / Samples | 装一次 / 改配置 | 项目设置与示例导入，都不是日常操作 |

**`ECS Content Export` 为什么放 `Tools/`**：它导出的是整个 ECS content archive，
横跨 Config / BT / Loc / Scene Content / Map 多个子系统的构建产物，不归属其中任何一个；
放 `Tools/` 不违反第 2 条原则。占用 pri 103（紧接 `Red Dot Viewer` 102，差 1 不画线），
到 `Settings(200)` 差 97 仍有分隔线，三档结构不变。

**Settings 与 Samples 为什么不合并**：两者语义不同——`Settings` 是**配置项目**（改配置），
`Samples/Import HYCSimple` 是**往`Assets/` 写文件的破坏性动作**（每次全量重拷）。
把导入塞进设置面板里，用户找"导入示例"会去配置面板找，找不到；
而且破坏性操作藏在设置里更容易被误触。**并列沉底**既压低了存在感，又保持直达。

**这个分级曾经做错过一次**：初版只做了"去掉分隔线 + 改英文名"，
`Samples` 和 `Settings` 仍按字母序夹在中间（Attributes/BT/Config/Localization/**Samples**/**Settings**/Talent/Tools/UI），
看上去和 `Config` 这类能力是同级的——这正是本节要避免的问题。

> ⚠️ **Unity 菜单的硬限制**：菜单**不支持自定义分组标题**，
> 只能在项之间画分隔线。所以"分级"只能靠**位置语义**表达，
> 没法写"内容制作""项目设置"这种标题行。这也是为什么"排序"比"命名"更重要。

---

## 三、分组原则

1. **按能力归属，不按实现类型**。
   例：`Validate Config` 属于配置管线的一环，故放 `Config/` 而非 `Tools/`。
2. **`Tools/` 只放与具体子系统无关的通用工具**。
   能力类工具归到各自子系统，否则 `Tools/` 会变成杂物间。
3. **子项多的父菜单加二级分组**。`Localization/`原有 6 个平铺子项，已按
   `Import /`（数据进来）、`Editors/`（数据浏览编辑）、`Settings/`（配置）三分。
4. **命名统一英文**。曾出现 `导出 Blob(打包用)`、`更新 Public API 快照` 等中文项，
   夹在英文菜单中显得突兀，且与"框架对使用方统一英文"的基调不符。
5. **开发者自检工具不进 `HYC Framework/`**。
   前 23 个 `HYC Framework/` 菜单是给使用方的功能入口；API 快照这类框架自检工具放`Tools/Tests/`。

---

## 四、改菜单时的检查清单

- [ ] 是否需要 priority？**默认不给**。仅"需要沉底"时才给，且确认与相邻项不相邻。
- [ ] 改路径后 `grep -rn "HYC Framework/" --include="*.md" .` 找出所有文档引用并同步。
- [ ] 更新本文件的结构图。
- [ ] 更新 `CHANGELOG.md`（若用户可见）。


