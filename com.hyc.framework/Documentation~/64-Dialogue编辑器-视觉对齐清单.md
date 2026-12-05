# 64 · Dialogue 编辑器视觉对齐清单（HTML 原型）

> 对应 `Documentation~/prototypes/npc-interaction-system.html` 的「01 编辑器原型」页。
> 本文只记录 **DialogueGraphWindow 与 HTML 原型的差异、已完成项、剩余项与验收标准**；
> 机制/字段/运行时见 [63-NPC交互系统](./63-NPC交互系统.md)。

---

## 一、本轮已完成（P0）

| 项 | 实现 | 验收 |
| --- | --- | --- |
| 分层 | 画布先画 → 左栏 → Inspector → 底栏 → 页签 → 工具栏 | 节点/连线不再盖住工具栏与左右栏 |
| 越界裁剪 | 节点只画完整落在画布内的；连线两端不在画布内跳过 | 画布外不出现节点/连线 |
| FitView | 居中、80px 呼吸区、最大 1.0 倍 | 单节点不再被放大成黑板 |
| 节点宽度 | Entry 168 / End 166 / Line 276 / Choice 304 / Condition 252 / Action 236 / Jump 224 | 与 HTML `NODES[].w` 一致 |
| 节点高度 | 按 kind / choices / randomOptions / effects 动态 | 选项行不被裁切 |
| 节点卡 | 圆角卡、4px 色条、30px 头部、glyph、`ENTRY/LINE/...`、`#id` | 对照 HTML `.node/.stripe/.head` |
| 节点正文 | Line 说话人/台词/locKey；Choice 编号选项；Condition/Action/Jump/Random/End 摘要 | 不依赖通用 ObjectField |
| 连线 | `dx = max(46, |b.x-a.x| * 0.42)`，2/2.4px，2.6px 端点；BT `BezierTexture`/`Edge` 色 | 与 HTML `renderEdges()` 同公式 |
| 网格 | 22px 点阵 + 88px 细线 | 可见网格与 HTML 一致 |
| 工具栏 | `File/Edit/View/Test` + Run/Validate/Save/New + 面包屑 + 缩放 | 不再只有 New/Save/Validate/Test/Fit |
| 页签 | `对话图 / 文案表 / NPC 档案`，带数量 | 可切换；文案表可点行回到节点 |
| Inspector | 节点头 + 对话/台词/选项/条件/效果/随机/子对话/结束/连线/统计分区 | 不再是整棵 SerializedObject 树 |
| 底栏 | 96px，左侧校验列表，右侧试运行 + 节点/连线/缩放统计 | 与 HTML 底栏三段式接近 |
| Minimap | 右下角 180×112，节点色块 + 当前视口框 | 可关闭；点击不误触画布 |
| Minimap 视口框 | 视口坐标 clamp 到 minimap 内容区 | 不再出现画布中央的巨大蓝框 |
| 左侧资源树 | 按资产文件夹分组 + `displayName` + 节点数，可折叠 | 不再平铺 `NewDialogue/NewDialogue1` |
| 连线对比度 | 正常线 `#76859e` + 2.4px + 阴影；选中 `Accent` 2.8px | 深色画布上可见 |

---

## 二、剩余差异（按优先级）

### P1 · 编辑器手感 / 还原度

- [x] **Inspector 列表改为 HTML 行卡片**：`choices/conditions/effects/randomOptions` 已改为自定义行卡片；目标：
  - 选项：编号圆点 + 文案 + 「条件 / 效果」小 chip + 删除；
  - 条件：source/key/op/value 单行 + `+`；
  - 效果：command/key/value/text 单行 + `+`；
  - 随机：optionId/weight 行 + `+`。
- [x] **端口连线编辑**：下拉改边 + 定位目标 + 断开 + 新建目标节点。
- [x] **Minimap 交互**：点击 minimap 将对应世界点居中到画布。
- [ ] **框选 / 多选**：HTML 画布支持拖框；当前单节点。
- [~] **撤销粒度**：移动/连线/列表增删/文案/NPC 已 `Undo.RecordObject`；连续输入仍按帧合并，未做单字段合并。
- [ ] **CN/EN 切换**：原型右上角有语言切换；当前 Inspector 固定中文。
- [ ] **节点 meta/chip**：台词节点补 `voice / portrait / 已读` chip，选项补 `条件` chip；当前是纯文本摘要。
- [x] **选中节点自动滚动 Inspector 到该节点**；选中/右键时重置 `_inspectorScroll`。

### P1 · 页签内容

- [x] **文案表可编辑**：locKey / fallback 可直接改，点行定位；缺 fallback 红标/导出 CSV 未做。
- [x] **NPC 档案页可编辑**：左列表 + 右侧 profile 字段编辑（名字/头衔/提示/dialogueId/默认入口/半径/朝向/头像/语音集）。
- [x] **文案表与 NPC 档案的搜索/过滤**：复用页签搜索框，按 locKey/fallback、NPC 名/npcId 过滤。
- [x] **页签数量实时刷新**：每帧 Count，节点/文案/NPC 变更后下一帧更新。
- [x] **用户定义叙事分组**：`DialogueTreeAsset.group`（主线/支线/功能/未归档…），Inspector 可编辑，左树按 group 分组。

### P2 · 原型中的其他区块

- [ ] **Playtest overlay**：HTML 有独立试运行剧场（场景/打字机/选项）；当前只有底栏 Run + 节点高亮。
- [ ] **节点缩略图/小地图 minimap 的节点点击跳转**。
- [ ] **工具栏 `File/Edit/View/Test` 完整菜单项**：原型是完整应用菜单，当前只保留高频项。
- [ ] **底栏 trace / 运行路径**：原型显示路径 chip；当前是 `_testStatus` + 当前行。
- [ ] **文案质量校验**：缺 fallback / 缺译文 / 未登记语音的列表化视图（HTML 底栏有）。
- [ ] **编辑器与小地图的 DPI/缩放一致性**：当前字体按 `_zoom` 近似缩放，需在高 DPI 实测。

---

## 三、执行顺序（长方案）

1. **P1-A Inspector 行卡片**：先抽 `RowCard`/`Chip` 两个绘制原语，再替换四条列表；每替换一条跑一次编译。
2. **P1-B 连线编辑**：端口行加 `断开/定位/新建`，并复用 `AddEdge/DeleteSelected`。
3. **P1-C Minimap 交互 / 框选**：统一 `ScreenToWorld` 与 `_pan` 的视口换算，避免 minimap 点击误触画布。
4. **P1-D 文案表/NPC 档案编辑**：复用 Config 编辑器的字段抽屉风格；文案表先做 fallback/locKey 两列。
5. **P2 Playtest overlay**：把现有 `DialogueSession` 直接接到独立 overlay，不复制运行时逻辑。
6. 每阶段：Unity batchmode 编译 → 进窗口看截图 → 更新本清单勾选 → 再进下一阶段。

---

## 四、验收标准

- 选中节点时，工具栏/左右栏/底栏/画布四块边界不重叠，Console 无 `GUILayout`/`GUIClip` 错误。
- 单节点/小图 Fit 后完整可见，缩放不超过 100%。
- 任选一条边，端口/贝塞尔端点/目标节点输入点三点对齐。
- 选项/条件/效果/随机新增后，节点高度与端口位置同步，不裁切。
- 切 `文案表 / NPC 档案` 页签，左栏资源列表与底栏不丢，切回 `对话图` 保留选中节点与缩放。
