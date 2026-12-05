# 63 · NPC 对话与交互系统（Dialogue + NPC）

> 状态：**P0 + P1 代码已落地，Unity 2022.3.35f1c1 batchmode 编译通过；Dialogue EditMode 9/9 通过**（Runtime / Editor / HYCSimple 示例）。
> 本页是模块事实文档 + 实现清单；设计讨论与视觉原型见
> `Documentation~/prototypes/npc-interaction-system.html`。

---

## 一、它是什么

把「NPC 能开口、能分支、能按世界状态变化、能被关卡摆放、能存档」做成框架级能力：

| 层 | 模块 | 位置 |
| --- | --- | --- |
| 数据 | `DialogueTreeAsset` / 节点 / 边 / 选项 / 条件 / 效果 | `Runtime/Dialogue/` |
| 运行时 | `DialogueSession`（等待型状态机）、`DialogueManager`、`DialogueContext`、`DialogueSaveData` | `Runtime/Dialogue/` |
| 条件/效果 | `DialogueCommandRegistry` + 内置 `flag/seen/attr/item/quest` 与 `setFlag/addFlag/giveItem/startQuest/openShop/playSfx` | `Runtime/Dialogue/DialogueCommands.cs` |
| NPC | `NpcProfileAsset` / `NpcAgent` / `NpcInteractionService` / `NpcProfileRegistry` / `NpcSpawnMarker` | `Runtime/NPC/` |
| 编辑器 | 对话图窗口、工厂、校验器、NPC 档案工厂 | `Editor/Dialogue/` |
| 示例 | 15 节点示例图 + HYC `BaseDialogSystem<Binder>` 对话 UI + 预置场景（Player/Mara/Camera/Light/Ground） | `Samples~/HYCSimple/Dialogue/DemoAssets/` |

**设计取舍**：

1. 对话资产是 **Runtime ScriptableObject**，不走 BT 的 Blob 双管线（理由同天赋树：低频、事件驱动、作者迭代优先）。
2. 节点用**强类型字段**，不用 BT 的 Float/Long/String 参数池。
3. 边存**语义端口**（`next / true / false / choice:<id> / random:<id>`），不存下标；选项重排不会断线。
4. `DialogueSession` 是**托管对象**，不继承 `SystemBase`；UI 仍然是 ECS/UGUI 壳，订阅事件即可。
5. 条件/效果走**注册表 + 特性**；游戏侧可用 `[DialogueCommand]` 扩展，编辑器下拉自动出现。
6. NPC 只回答「我是谁 / 在哪 / 交互半径」；输入、提示、UI 由宿主决定。

---

## 二、快速开始

### 2.1 零资产跑示例

1. 导入示例：`HYC Framework/Samples/Import HYCSimple`。
2. 打开 `Samples~/HYCSimple/Dialogue/DemoAssets/DialogueDemo.unity` → Play（场景已含 Player/Mara/UI prefab/资产）。
3. WASD 移动，靠近玛拉按 `E`；`R` 切换声望 12/4 验证条件分支。

### 2.2 用真实资产

1. 需要重新生成时：`HYC Framework/Samples/Dialogue/Create Sample Assets` →
   `Assets/HYCSimpleSampleAssets/Dialogue/` 下生成 `MaraDialogue.asset`、`Mara.asset`、`DialogueCatalog.asset`。
2. 把 `Mara.asset` / `MaraDialogue.asset` 拖到 `HYCSimpleDialogueDemo` 的字段；Play。
3. `HYC Framework/Dialogue/Dialogue Editor`（pri 13）打开图，编辑/校验/试运行。

### 2.3 在游戏代码里开始一段对话

```csharp
var ctx = new HYC.Framework.Dialogue.DialogueContext(
    HYC.Framework.Dialogue.DialogueSaveService.LoadOrCreate());
ctx.EnsureFlag("mara_rep", 12);

var session = HYC.Framework.Dialogue.DialogueManager.Start(
    profile.dialogueId, profile.defaultEntry, ctx);
session.OnLine += line => { /* 显示 line.text / line.voice */ };
session.OnChoices += choices => { /* 生成选项按钮 */ };
session.OnEnd += result => { /* 关闭窗口；result.resultTag */ };
```

引导期必须先注册：

```csharp
HYC.Framework.Dialogue.DialogueManager.Register(catalog); // DialogueCatalogAsset
```

---

### 2.4 在配置表里引用对话树

配置模板的字段类型下拉里选 **`框架/对话树（交互树）`**（`ConfigFieldType.DialogueTree`）：

1. 字段生成类型是 `long`，并自动附加 `[DialogueTreeField]`。
2. 数据编辑器会把它绘制成**对话树下拉**，列出工程内全部 `DialogueTreeAsset`，显示 `dialogueId: 资产名`，存入 `dialogueId`；选「(无)」写 0。
3. 运行期按行里的 `dialogueId` 启动：

```csharp
var row = MyConfigManager.TalkRow.GetByID(id);
HYC.Framework.Dialogue.DialogueManager.Start(row.Talk, "default", ctx);
```

4. Excel 导入/导出使用类型串 `DialogueTree`（兼容 `InteractionTree`），单元格是 `dialogueId` 数值。
5. 常量目录 / SceneContent 字段类型也认这个类型（Store 为 `long`）。

> 注意：`DialogueTree` 追加在 `ConfigFieldType` 枚举末尾，保证既有模板按 int 序列化的序号不变；不要插到 `BehaviourTree` 后面。

---

## 三、数据模型

### 3.1 `DialogueTreeAsset`

| 字段 | 说明 |
| --- | --- |
| `dialogueId` | 全局唯一 long，由 `DialogueAssetFactory` 派发（MAC 高 48 位 + 本机序号） |
| `displayName` | 编辑器显示名 |
| `group` | 用户自定义叙事分组（主线/支线/功能/未归档…）；左侧资源树按它分组，编辑期字段 |
| `entries` | tag → nodeId；`default` 是兜底 |
| `nodes` | `DialogueNodeData` 列表 |
| `edges` | `DialogueEdgeData` 列表（语义端口） |

### 3.2 节点

| kind | 出口 | 关键字段 | 运行时 |
| --- | --- | --- | --- |
| `Entry` | `next` | 入口由 `entries` 选 | 立即走 next |
| `Line` | `next` | `speakerId/speakerName/locKey/fallbackText/voice/portrait` | 发 `OnLine`，等 `Advance()` |
| `Choice` | `choice:<id>` × N | `choices[]`（文案/条件/效果/choiceId） | 过滤条件后发 `OnChoices`，等 `Choose(id)` |
| `Condition` | `true/false` | `conditions[]`（AND） | 求值后立即走 |
| `Action` | `next` | `effects[]`（有序） | 执行效果后走 |
| `Jump` | `next`（返回后） | `targetDialogueId/targetEntry` | 压栈进入子对话；End 后回 next |
| `Random` | `random:<id>` × N | `randomOptions[]`（optionId/weight；weight ≤ 0 = 禁用） | 按会话种子加权选 |
| `End` | 无 | `resultTag` | 发 `OnEnd`；子对话有栈则返回 |

### 3.3 条件与效果

条件子句 `DialogueClauseData { source, key, op, value }`，多条 AND：

| source | 语义 | 数据源 |
| --- | --- | --- |
| `flag` | 旗标比较 | `DialogueSaveData` |
| `seen` | 是否已读某节点（key = nodeId 字符串） | `DialogueSaveData.seenNodes` |
| `attr` | 属性阈值（key 用 `AttributeKey.Hash`） | `IDialogueAttributeContext` |
| `item` | 道具数量 | `IDialogueItemContext` |
| `quest` | 任务状态 | `IDialogueQuestContext` |

效果命令：

| command | 语义 |
| --- | --- |
| `setFlag` / `addFlag` | 写/加旗标 |
| `giveItem` | 给道具（`IDialogueItemContext`） |
| `startQuest` | 接任务（`IDialogueQuestContext`） |
| `openShop` | 打开商店（`IDialogueShopContext`） |
| `playSfx` | `Audio.Play(ref, Sfx)` |

扩展：

```csharp
[DialogueCommand("reputation", "阵营声望", true, "阵营 key / 阈值")]
public sealed class ReputationCondition : HYC.Framework.Dialogue.IDialogueCondition
{
    public bool Evaluate(HYC.Framework.Dialogue.IDialogueContext ctx,
        HYC.Framework.Dialogue.DialogueClauseData c)
        => /* 查你的阵营数据 */ true;
}
```

`DialogueCommandRegistry.EnsureInitialized()` 会扫描当前 AppDomain 里的特性并注册；编辑器下拉从注册表取。

### 3.4 存档

`DialogueSaveData`：`version` / `flagKeys` / `flagValues` / `seenNodes`，用 `SaveManager` 存一个 POCO。
**只存对话自己的状态**；任务/背包/属性仍由宿主模块管。

---

## 四、运行时语义

- `DialogueSession` 单次 `Run` 最多跨 **128** 个立即节点，防止作者连出死环钉死主线程。
- `Line`：`Context.MarkSeen(nodeId)` → `OnLine`；`Advance()` 后走 `next`。
- `Choice`：进入时一次性求值，过滤掉条件不满足的选项；全部不可用时 `OnEnd("no_choice")`。
- `Action`：顺序执行；未注册命令打 Warning、继续；命令失败打 Warning、继续。
- `Jump`：子对话结束回到 Jump 的 `next`；栈空才结束。`TreeResolver` 可被编辑器覆盖。
- `End`：`OnEnd(resultTag)`；`DialogueManager` 自动清空 `Session`。
- `Stop()`：清栈并立即结束（resultTag = stopped）。

---

## 五、NPC 交互

| 类型 | 职责 |
| --- | --- |
| `NpcProfileAsset` | `npcId` / 名字/头衔 locKey / `dialogueId` / `interactRadius` / `facingAngle` / 提示 |
| `NpcAgent` | 场景登记组件；`Bind(profile)`；`InteractRadius`；`DisplayName` |
| `NpcInteractionService` | `FindNearest(playerPos, forward, halfAngle)`；无输入/无 UI |
| `NpcProfileRegistry` | `npcId → NpcProfileAsset`，SceneContent payload 只能带 id |
| `NpcSpawnMarker` | SceneContent 标记；payload `{npcId, interactRadius, facing}` |

调用方守卫（**必须**）：

```csharp
if (UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame
    && HYC.Framework.Dialogue.DialogueManager.Session == null
    && HYC.Framework.UI.UIManager.HasWindow() == false)
{
    // 开始对话
}
```

Dialog 层的「挡输入」只挡指针 HitTest 与世界输入，**不会停玩家移动/世界热键**。

SceneContent：

```csharp
public sealed class MySpawner : HYC.Framework.SceneContent.ISceneContentSpawner
{
    public void Spawn(int type, Unity.Mathematics.float3 pos, Unity.Mathematics.quaternion rot,
        Unity.Mathematics.float3 scale, Unity.Collections.NativeArray<byte> payload)
    {
        // payload 里是 NpcSpawnMarker 的 {npcId, interactRadius, facing}
        // 用 NpcProfileRegistry 换档案，再生成 NPC + NpcAgent.Bind(profile)
    }
}
```

---

## 六、编辑器

菜单：

| 菜单 | priority | 说明 |
| --- | --- | --- |
| `HYC Framework/Dialogue/Dialogue Editor` | 13 | 对话图编辑器 |
| `HYC Framework/Dialogue/New Dialogue` | 14 | 走 `DialogueAssetFactory` 新建 |
| `HYC Framework/Dialogue/Validate All Dialogues` | 15 | 全量校验（Console + Dialog） |
| `HYC Framework/Dialogue/New NPC Profile` | 16 | 走 `NpcProfileFactory` 新建 |
| `HYC Framework/Dialogue/New Catalog` | 17 | 新建 `DialogueCatalogAsset` |

画布操作与 BT 编辑器一致：中键/空白拖平移、滚轮缩放、拖节点、拖端口连线、右键加节点、Delete 删除、双击节点试运行。
当前窗口还按 HTML 原型补齐了：左侧资源栏 + 画布 + 右侧 Inspector 的三栏、File/Edit/View/Test 工具栏、对话图/文案表/NPC 档案 页签、右下角 minimap、22/88 网格、HTML 节点宽度（168/166/276/304/252/236/224）与贝塞尔公式（max(46, |dx|*0.42)）。
右侧 Inspector 用 `SerializedObject` 编辑节点字段；本地化 Key 复用 `LocKeyPickerWindow`。
底栏 Validate 展示 完整规则集（入口/边/端口/文案/命令/可达性）；Run Entry / Run Sel 用真实 `DialogueSession` 试运行。

---

## 七、示例（Samples~/HYCSimple/Dialogue/）

| 文件 | 作用 |
| --- | --- |
| `HYCSimpleDialogueContent.cs` | 15 节点示例图 + 玛拉档案（运行期自建，零资产） |
| `HYCSimpleDialogueDemo.cs` | 场景/玩家/NPC/输入/存档接线；`R` 切声望 |
| `HYCSimpleDialogueDialogSystem.cs` | HYC `BaseDialogSystem<HYCSimpleDialogueBinder>`，真实对话 UI |
| `HYCSimpleDialogueBinder.cs` | HYC `IComponentBinder`（Canvas/Panel/Text/Button/ChoiceRoot） |
| `HYCSimpleDialogueHyUi.cs` | 代码搭 Canvas/Panel/Text/Button（零 prefab） |
| `HYCSimpleDialogueUIHost.cs` | Embedded UI 父系统 |
| `HYCSimpleDialogueView.cs` | 旧版纯 UGUI 视图（保留对照，Demo 已不再使用） |
| `HYCSimpleNpcSpawner.cs` | SceneContent → NPC spawner |
| `Editor/HYCSimpleDialogueSampleBuilder.cs` | 生成资产 / 往场景加 Demo 对象 |

示例已预置 `DialogueDemo.unity` / `DialogueCanvas.prefab` / `Mara.asset` / `MaraDialogue.asset`，导入后打开场景即可 Play；UI 仍走 HYC `BaseDialogSystem<T>` + `IComponentBinder`，也支持 `useUiManager` + Addressables 正式链路。

---

## 八、约束 / 坑

1. **`dialogueId` / `nodeId` 禁止手填**：走 `DialogueAssetFactory`；复制资产后重派发。
2. **端口是语义 id**：删选项要连带删 `choice:<id>` 边；校验器会报「选项没有接线」。
3. **`DialogueManager` 是进程级静态**：宿主引导期注册；示例/测试结束 Stop/Clear，不要偷偷覆盖宿主表。
4. **`SaveManager.Get` 每次读盘**：对话开始读一次、结束存一次；不要每帧。
5. **本地化 key 优先、fallback 兜底**：`DialogueText.Resolve` 先查 `LocalizationManager.HasKey`，缺表时显示 fallback。
6. **子对话栈**：`Jump` 结束回 `next`；没有 `next` 则整体结束。
7. **多端**：对话资产随包；SceneContent/Loc 仍走现有 StreamingAssets 预取，不新增磁盘读取。
8. **多人未实现**：选项/效果应由主机裁决；当前 P0 单机。

---

## 九、实现清单（TODOLIST）

### 已完成

- [x] Runtime 数据模型：`DialogueTreeAsset` / 节点 / 边 / 选项 / 条件 / 效果 / 入口。
- [x] `DialogueAssetFactory`：`dialogueId` / `nodeId` 派发；`New Dialogue` 菜单。
- [x] `DialogueSession`：Line/Choice 等待、Condition/Action/Jump/Random/End、子对话栈、循环保护。
- [x] `DialogueContext` + `DialogueSaveData` + `DialogueSaveService`（SaveManager）。
- [x] `DialogueCommandRegistry` + 5 内置条件 + 6 内置效果 + 特性扩展。
- [x] `DialogueText`：本地化 key + fallback。
- [x] NPC：`NpcProfileAsset` / `NpcAgent` / `NpcInteractionService` / `NpcProfileRegistry` / `NpcSpawnMarker`。
- [x] Editor：对话图窗口（平移/缩放/拖节点/端口连线/右键/Delete/Inspector/试运行）。
- [x] Editor：`DialogueValidator` 完整规则集（入口/边/端口/文案/命令/可达性） + 全量校验菜单。
- [x] Editor 视觉：画布先画/面板后画、FitView、节点动态尺寸、圆角卡/端口/连线、工具栏、页签、文案表、NPC 档案、minimap、Inspector 分区、底栏统计。
- [x] HYCSimple 示例：15 节点图、HYC BaseDialogSystem/Binder UI、真实 NPC 场景、资产创建/场景菜单。
- [x] HYC UI 冒烟：`Samples~/HYCSimple/Dialogue/Tests` 的 PlayMode 测试验证 Demo 创建 Player/Mara + `HYCSimpleDialogueDialogSystem`，Attach 后 Panel 打开、台词非空、选项按钮生成（1/1）。
- [x] EditMode 测试：Session 推进/条件过滤/效果/存档/校验器。
- [x] 文档：本页 + `Samples~/HYCSimple/Dialogue/AI-NOTES.md` + 索引/菜单/站点同步。

### 待验证 / 后续

- [x] **Unity 编译 + Dialogue EditMode 测试**：2022.3.35f1c1 batchmode 编译通过；`DialogueSystemTests` 9/9 通过。
- [ ] 编辑器视觉剩余项（Inspector 行卡片、页签编辑、minimap 交互、CN/EN、框选等）见 [64-Dialogue编辑器-视觉对齐清单](./64-Dialogue编辑器-视觉对齐清单.md)。
- [ ] PlayMode 场景回归（示例胶囊场景 + 对话窗 + 手柄）。
- [ ] 正式 UI：示例已用 `BaseDialogSystem<Binder>` + 代码 Canvas；生产换成 prefab + Addressables + 生成 Binder。
- [ ] 文案表视图（按对话聚合 locKey/缺失/未配音/导出 CSV）。
- [ ] 语音总览校验（AudioCatalog 未登记提示）。
- [ ] 任务 / 商店 / 背包的宿主适配器（框架只留接口）。
- [ ] Blob Baker + ContentExportCLI（P2 热更/批处理）。
- [ ] 多人主机裁决 / 回放（P2）。
- [ ] 运行时调试 overlay（当前节点/旗标）。

---

## 十、相关文档与源码

| 主题 | 入口 |
| --- | --- |
| 设计调研/视觉原型 | `Documentation~/prototypes/npc-interaction-system.html` |
| 行为树画布（视觉/交互参照） | `81-BT-编辑器画布.md`、`84-BT-编辑器视觉重构.md` |
| 天赋树（Runtime SO 参照） | `53-天赋树.md` |
| ECS UI / 窗口 | `30-ECS-UI-总览.md`、`31-窗口系统.md` |
| 场景内容物 | `14-场景内容物-SceneContent.md` |
| 本地化 | `20-多语言-总览.md`、`23-本地化工厂-LocalizedFactory.md` |
| 音频 | `55-音频用法.md` |
| 存档 | `52-存档存储.md` |
| 源码 | `Runtime/Dialogue/`、`Runtime/NPC/`、`Editor/Dialogue/`、`Samples~/HYCSimple/Dialogue/` |
