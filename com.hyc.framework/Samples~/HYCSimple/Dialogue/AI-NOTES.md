# Dialogue 示例 · AI-NOTES

> 一句话心智模型：**对话图是运行时 SO，Session 是等待型状态机，NPC 只是「谁 + 在哪 + 交互半径」的登记；UI 是壳，输入是驱动。**

## 端到端（先读再动手）

1. 导入示例：`HYC Framework/Samples/Import HYCSimple`（或 Package Manager Samples）。
2. 想零资产直接看：
   - 打开 `Dialogue/DemoAssets/DialogueDemo.unity` → Play。场景已含 Player/Mara/Camera/Light/Ground + `Mara.asset` + `MaraDialogue.asset` + `DialogueCanvas.prefab`。
   - 运行期会自建 15 节点对话 + 玛拉档案 + 胶囊场景；靠近玛拉按 `E`。UI 为 HYC `BaseDialogSystem<Binder>`，台词带打字机；`line.voice` 非空时走 `AudioChannelId.Voice`。
3. 想走真实资产：
   - `HYC Framework/Samples/Dialogue/Create Sample Assets` 生成
     `Assets/HYCSimpleSampleAssets/Dialogue/MaraDialogue.asset` / `Mara.asset` / `DialogueCatalog.asset`。
   - 把 `Mara.asset` / `MaraDialogue.asset` 拖到 `HYCSimpleDialogueDemo` 的两个字段；Play。
   - 打开 `HYC Framework/Dialogue/Dialogue Editor` 可继续编辑这张图。
4. 条件分支验证：`R` 切「声望 12 / 4」；12 时「打听北边的路」走“是”，4 时走“否”。

## 运行时链路（场景已预置）

```
HYCSimpleDialogueDemo
  ├─ 注册 DialogueTreeAsset（DialogueManager.Register）
  ├─ 注册 NpcProfileAsset（NpcProfileRegistry.Register）
  ├─ 建胶囊 Player / Mara + NpcAgent.Bind(profile)
  ├─ 每帧 NpcInteractionService.FindNearest(playerPos, forward)
  ├─ E → DialogueManager.Start(profile.dialogueId, "default", context)
  └─ HYCSimpleDialogueUIHost.Open(DialogSystem, Canvas) → DialogSystem.Attach(session)
     → Binder.OnLine / OnChoices / OnEnd
```

- `DialogueSession` 不继承 `SystemBase`：低频、等待玩家、托管对象更好测。
- `DialogueContext` 默认用 `DialogueSaveData` 存旗标/已读；属性/道具/任务/商店是可选接口。
- 对话内 **不要**再响应世界交互：`HYCSimpleDialogueDemo.Update` 在 `DialogueManager.Session != null` 时直接 return。

## 编辑器

- 菜单：`HYC Framework/Dialogue/Dialogue Editor`（pri 13）。
- 画布：
  - 中键 / 空白左键拖动平移；滚轮缩放；
  - 拖节点移动；从右侧输出端口拖到目标节点连线；
  - 右键画布加节点；右键节点「从该节点试运行」；双击节点试运行；
  - Delete 删除节点（同时删边/入口）。
- 右侧 Inspector 直接编辑节点字段；本地化 Key 有「选择」按钮（复用 LocKeyPickerWindow）。
- 底栏 Validate 的 完整规则集（入口/边/端口/文案/命令/可达性）见 `Documentation~/63-NPC交互系统.md`。
- 底栏 Run Entry / Run Sel 用真实 `DialogueSession`；rep/met 只影响下一次 Run。

## 雷区

1. **`DialogueTreeAsset.dialogueId` 不能手填**：走 `DialogueAssetFactory.Create`；复制资产后要重派发，否则 `DialogueManager` 按 id 会取错树。
2. **节点 id 只在树内唯一**：用 `DialogueAssetFactory.NextNodeId`；不要用 GUID/时间戳。
3. **端口是语义 id**（`next/true/false/choice:<id>/random:<id>`），不是下标；删选项要连带删边。
4. **`DialogueManager.Session` 是进程级静态**：示例结束时要 Stop；宿主不要用示例 System 偷偷注册/覆盖。
5. **按压输入会回调多次**：如果改用 `HotkeyManager`，务必过滤 `ctx.performed`；示例用 `Keyboard.current.eKey.wasPressedThisFrame` 规避。
6. **对话框打开时世界输入不会自动停**：交互服务、玩家控制器、相机各自查 `UIManager.HasWindow()` 或 `DialogueManager.Session`。
7. **示例 UI 有两种链路**：默认 `AbsUISystem.Open(Type, parent, view)` Embedded；勾 `useUiManager` 走 `UIManager.Open<HYCSimpleDialoguePrefabSystem>(Dialog, ..., session)`，Prefab 地址 `UI/Dialogue/HYCSimpleDialogue`（`Create UI Prefab` 自动登记）。两条都共用 Binder/会话逻辑。
8. **`HYCSimpleDialogueContent` 用 fallbackText 兜底**：locKey 未导入时显示中文；真实项目以 locKey 为主存储。

## 验证清单

- [ ] Play 后 Console 出现 `Dialogue demo ready`。
- [ ] 靠近玛拉显示「E 交谈 · 玛拉」。
- [ ] 按 E 打开对话框，打字机逐字出现，E/空格补全再推进。
- [ ] 选项 4 在 `met_mara=1` 时可见；`R` 切声望 12/4，选「打听北边的路」分别走北边/拒绝。
- [ ] 对话结束自动保存 `DialogueSaveData`；重进 Play 后旗标还在（`persistentDataPath/Save`）。
- [ ] `Create Sample Assets` 后，Dialogue Editor 能打开 `MaraDialogue.asset` 并 Validate 0 Error。
- [ ] 编辑器试运行与游戏内走同一张图、同一套条件。

## 文件

| 文件 | 作用 |
| --- | --- |
| `HYCSimpleDialogueContent.cs` | 15 节点示例图 + 玛拉档案（运行期自建） |
| `HYCSimpleDialogueDemo.cs` | 场景/玩家/NPC/输入/存档接线 |
| `HYCSimpleDialogueBinder.cs` | HYC `IComponentBinder`：绑定 Canvas/Panel/Text/Button/ChoiceRoot |
| `HYCSimpleDialogueDialogSystem.cs` | HYC `BaseDialogSystem<Binder>`：会话事件、选项按钮、HYC UI 开关 |
| `HYCSimpleDialogueHyUi.cs` | 代码搭 Canvas/Panel/Text/Button（零 prefab） |
| `HYCSimpleDialogueUIHost.cs` | Embedded UI 父系统，承接 `Open` |
| `HYCSimpleDialoguePrefabSystem.cs` | UIManager + Addressables 正式链路 |
| `HYCSimpleDialogueView.cs` | 旧版纯 UGUI 视图（保留作对照，Demo 已不再使用） |
| `HYCSimpleNpcSpawner.cs` | SceneContent → NPC 的 spawner 示例 |
| `Editor/HYCSimpleDialogueSampleBuilder.cs` | 资产与 Demo GameObject 菜单 |
| `Tests/HYCSimpleDialogueHyUiTests.cs` | PlayMode 冒烟：Panel/台词/选项按钮（导入后可跑） |
