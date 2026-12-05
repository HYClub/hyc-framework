# 65 · Dialogue 示例生产化方案

> 对象：`Samples~/HYCSimple/Dialogue/`。目标：从「能跑」推到「像真实项目一样接入」。
> 状态：**P0/P1/P2-A 已执行；P2-B/C/D 保留**。
> 关联：[63-NPC交互系统](./63-NPC交互系统.md)、[64-Dialogue编辑器-视觉对齐清单](./64-Dialogue编辑器-视觉对齐清单.md)。

---

## 一、当前已执行

| 项 | 实现 | 验证 |
| --- | --- | --- |
| HYC UI 系统 | `BaseDialogSystem<HYCSimpleDialogueBinder>` + `IComponentBinder` | PlayMode 1/1 |
| Embedded UI | `AbsUISystem.Open(Type, parent, view)`，不依赖 Addressables | PlayMode 1/1 |
| 场景与 NPC | 预置 `DemoAssets/DialogueDemo.unity`，含 Camera/Light/Ground/Player/Mara；Mara 挂 `NpcAgent` | 场景随示例导入 |
| 台词 UI | Speaker/Body/Hint/Prompt/Toast；打字机 | PlayMode |
| 选项 UI | ChoiceRoot 动态 Button，鼠标/1-4 | PlayMode |
| 语音 hook | `line.voice` 非空 → `Audio.Play(..., AudioChannelId.Voice)` | 代码路径 |
| 存档 | 结束 `DialogueSaveService.Save` | 代码路径 |
| UI 预制体 | 预置 `DemoAssets/DialogueCanvas.prefab`；场景默认用代码 Canvas（动态中文字体），`uiPrefab` 可手动挂；`useAddressableUi` / `useUiManager` 为可选正式链路 | 场景随示例导入 |
| PlayMode 测试 | `Tests/HYCSimpleDialogueHyUiTests.cs` | 1/1 |

---

## 二、剩余方案与列表

### P2-A · Addressables + UIManager 正式链路（已执行）

**目标**：把 `HYCSimpleDialogueDemo.uiPrefab` 从「Embedded view」升级为 `UIManager.Open<T>`。

| 步骤 | 内容 |
| --- | --- |
| 1 | `Create UI Prefab` 生成 prefab 并写入 Addressables 地址 `UI/Dialogue/HYCSimpleDialogue` |
| 2 | `HYCSimpleDialoguePrefabSystem`，`PrefabKey` 指向该地址 |
| 3 | `SetupUiManager` 创建 `UIManager` + `UILayerTable` Dialog 层 |
| 4 | `useUiManager` 时走 `UIManager.Open<PrefabSystem>(Dialog, ..., session)` |
| 5 | `ClosePanel` → `Close()` 回收 prefab 实例 |

**验收**：PlayMode 已验证 Addressables prefab 能打开、Binder Panel/台词正常。

### P2-B · TMP

**目标**：`UnityEngine.UI.Text` → `TMPro.TextMeshProUGUI`。

| 步骤 | 内容 |
| --- | --- |
| 1 | 示例 asmdef 加 `Unity.TextMeshPro` |
| 2 | Binder 字段改 `TMP_Text` |
| 3 | `HYCSimpleDialogueHyUi` 创建 TMP 组件 + 默认字体资产 |
| 4 | 打字机改 `maxVisibleCharacters`（支持 rich text，不切标签） |
| 5 | 预制体重建，旧 UGUI Binder 保留一个版本兼容 |

**验收**：中英文混排/富文本 `<color>` 正常；打字机不截断标签。

### P2-C · 真实语音

**目标**：`line.voice` 从空字符串变成真实 `clip:` / `wwise:` 引用。

| 步骤 | 内容 |
| --- | --- |
| 1 | 导入 2-3 条语音到 `Samples~/HYCSimple/Dialogue/Audio/` |
| 2 | 建 `AudioCatalogAsset` 或 Addressables 音频条目 |
| 3 | `HYCSimpleDialogueContent` 给台词填 `voice` |
| 4 | 用 `AudioChannelId.Voice`；字幕与语音同步；`StopChannel(Voice)` 防串台 |

**验收**：一句一台词、选项不叠音；切语言/重开对话不残留。

### P2-D · 场景资产与 GUID

**目标**：把 `Create Demo Scene` 生成物变成可提交的场景。

| 步骤 | 内容 |
| --- | --- |
| 1 | 给示例脚本/场景/资产生成并提交 `.meta`（固定 GUID） |
| 2 | 场景引用 `DialogueCanvas.prefab`、`Mara.asset`、`MaraDialogue.asset` |
| 3 | 在干净工程导入示例，验证无 Missing Script / 空引用 |

**验收**：`git clone` 后导入示例，打开场景直接 Play。

### P2-E · 示例测试进包

| 步骤 | 内容 |
| --- | --- |
| 1 | `Tests/PlayMode` 作为示例导入后的测试程序集 |
| 2 | CI 加 `-testPlatform PlayMode -testFilter HYC.Simple.Tests` |
| 3 | 覆盖：无资产自建、有资产场景、UI prefab、选项/结束/存档 |

---

## 三、执行顺序

1. **P2-A** 先做（正式 UI 链路，影响最大）。
2. **P2-B** TMP（视觉/富文本）。
3. **P2-C** 语音。
4. **P2-D** 场景 GUID 固化。
5. **P2-E** 测试/CI。

每阶段：改代码 → Unity batchmode 编译 → PlayMode/场景验证 → 更新本页勾选。

---

## 四、当前边界

- 示例默认仍走 **Embedded Canvas**（零 Addressables 配置，导入即跑）。
- `useUiManager` 已接 `UIManager` + `Dialog` 层 + Addressables prefab；Addressables 目录由 `Create UI Prefab` 自动登记。
- 语音只是 hook，示例没有真实音频资源。
- `DemoAssets/DialogueDemo.unity` 随示例提交，导入后打开即可 Play。
