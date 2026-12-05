# AI-NOTES · 天赋树（Talent）

> 面向 AI 与接入者：**心智模型 → 端到端步骤 → 雷区 → 验证清单**。
> 与本目录的 `HYCSimpleTalentDemo.cs`（运行期）+ `Editor/HYCSimpleTalentSampleBuilder.cs`（一键生成）配套。
> 通读顺序建议：本文 → `Documentation~/53-天赋树.md`（机制全貌）→ 源码。

## 一、心智模型

天赋树 = **一张 DAG + 一个按节点算出来的四态**。

| 层 | 是什么 | 谁负责 |
| --- | --- | --- |
| 数据 | `TalentTreeAsset`（节点/连线/黑板）+ `TalentNode`（SO **子资源**） | 画布编辑 `Talent Tree Editor` |
| 判定 | `TalentRuntime`：谁解锁了、点了几级、**某节点现在该显示哪一态** | `GetSlotState(id)` 是**唯一真源** |
| 外观 | `TalentStyleProfile`：四态各配 底图/边框/角标/色调/标题色/按钮文案 | 美术 + 策划 |
| 视图 | `TalentTreeView`（根）→ `TalentNodeView`（每张卡） | 生成器烘焙，你只拖位置 |
| 连线 | `TalentLinkLayer` + 每根线一个 `TalentLinkLineRenderer` | 生成器自动连 |

**四态流转**（`SlotState`）：

```
Locked ──(前置全解锁 且 资源够)──> Available ──点──> Upgradable ──点…──> Unlocked
   ↑                                    (level 0 → 1)      (每级 +1)      (满级)
   └── 前置不满足 或 资源不足 ─────────────────────────────────────────────┘
```

- `maxLevel = 1` 的节点：点一次直接从 `Available` 跳到 `Unlocked`。
- `maxLevel > 1`：中间会停在 `Upgradable`，按钮文案变「升级 · N 点」。

**关键取向（为什么和 BT 不一样）**：天赋树**不导出 Blob**。`TalentTreeAsset` 在 Runtime 程序集，打包即用 ——
这是吸取 BT 的教训（BT 树在 Editor 程序集，打包后拿不到，只能补一条 Blob 导出链）。

## 二、端到端（3 步看到效果）

1. 菜单 **`HYC Framework/Samples/Talent/创建示例天赋面板`**
   → 生成 `Assets/HYCSampleTalent/` 下的树资产 + 样式资产，并在当前场景建 Canvas/相机/EventSystem + 天赋面板。
2. 进 **Play**。
3. 点 `火球术` → 解锁；点 `灼烧` 三次 → 1/3 → 2/3 → 3/3 满级；`点燃` 在 `灼烧`/`烈焰` 都解锁前保持锁定。

点不够时用面板组件的右键菜单：`+3 点数` / `-3 点数` / `全部重置`。

## 三、雷区（都是踩过的）

| # | 雷 | 说明 |
| --- | --- | --- |
| 1 | **Overlay 画布 + LineRenderer = 看不见线** | LineRenderer 是 Renderer，由相机渲染；Overlay 画布在相机之后合成，线被整层 UI 压住。示例生成器会检测到 Overlay 并**自动把连线切到 `UiGraphic` 模式**。 |
| 2 | 只给组件不给样式资产 | `StyleProfile` 为空时 `TalentNodeView.Apply` 直接返回 → 卡片是白块。示例用"色调区分四态"避免这个问题。 |
| 3 | 黑板属性没绑配置行 | 校验会报 **Error**、生成被拦。示例树因此**不带消耗**（零消耗 = 无需黑板）。要演示消耗就先建配置表并在画布右栏给属性选配置行。 |
| 4 | 重生成会丢版式？ | 不会。生成器按 `Node_<id>` 名字先读回现有 `anchoredPosition`（**位置回写**），有就沿用。 |
| 5 | 节点不是普通类而是 SO 子资源 | 必须 `AssetDatabase.AddObjectToAsset(node, tree)`；`TalentNode` 也**必须独立 .cs 文件**，否则子资源解析不到 MonoScript、重导入后变 null。 |
| 6 | 卡片顺序/遮挡 | `TalentLinkLayer` 会把自己挪到父节点第 0 位（线在卡片下面）。别把它拖到卡片后面。 |
| 7 | 运行时不要手改样式资产 | `TalentStyleProfile.Get()` 在 Play 下走静态兜底、不往资产里加条目（避免标脏 + 每帧分配）。 |

## 四、验证清单

| # | 验证点 | 期望 |
| --- | --- | --- |
| 1 | 菜单生成 | `Assets/HYCSampleTalent/` 下出现 2 个 .asset；场景里出现 `Sample Canvas`/`TalentPanel` |
| 2 | 层级 | `TalentPanel/Nodes/` 5 张卡；`TalentPanel/Links/` 5 根线 |
| 3 | 编辑器内可见 | 不进 Play 就能看到卡片、按钮、连线（`ApplyStaticVisuals`） |
| 4 | 拖卡片 | 线 ≤1 帧跟随 |
| 5 | 进 Play 点卡片 | `火球术` 一次点亮；`灼烧` 三次升满 |
| 6 | 前置阻断 | `点燃` 在 2/3 号没都解锁时按钮不可点 |
| 7 | 点数不足 | 右键 `-3 点数` 后 Available 全变 Locked |
| 8 | 重生成 | 拖乱卡片 → 再点一次菜单 → **位置保留**、状态回到初始 |
| 9 | 换样式 | 改样式资产某态 `backgroundTint` → 卡片即时变色（编辑器内） |

## 五、改这里之前先读

- `Documentation~/53-天赋树.md` 的「新路线：一键生成 UI 层级」—— 生成器/位置回写/两种连线实现的完整说明。
- `Runtime/Talent/TalentRuntime.cs` 的 `GetSlotState` —— 四态判定只在这里，UI 层不许各写一份。
