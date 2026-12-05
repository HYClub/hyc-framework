# Hub 例子浏览器 · AI-NOTES

> 一句话心智模型：**一个例子 = 一个场景 + JSON 里一条记录**；Hub 是常驻的 HYC UI 宿主，负责把记录渲染成总览，
> 并在任何例子里提供 `◀ A / D ▶ / Esc` 导航。加例子不需要改 Hub 代码，只改 JSON + 写一个"自建场景"的 MonoBehaviour。

---

## 一、为什么是「代码搭界面」而不是预制体

- 例子必须**导入即跑**：prefab 丢引用、Addressables 没构建、UI Binder 生成器没跑过 —— 任何一种都会让"浏览器本身打不开"。
- 框架已经证明「Embedded UI」这条路可行（`HYCSimpleDialogueHyUi` + `AbsUISystem.Open`）：界面代码搭，
  窗口仍是 HYC 的 `BaseWindowSystem<T>`，绑定仍走 `IComponentBinder`。
- 所以 Hub 与例子窗口都零 prefab；想换成正式链路（Addressables prefab + `UIManager`），
  按 Dialogue 示例的 `useUiManager` 开关那条路走即可。

## 二、文件分工

| 文件 | 职责 |
| --- | --- |
| `Hub/Resources/hy-examples.json` | **唯一真源**：例子顺序、标题、分类、场景路径、生成用组件名、说明、已知限制 |
| `Hub/HyExampleCatalog.cs` | JSON 数据模型 + `Resources.Load` 缓存 + 按场景名查下标 |
| `Hub/HyExampleRouter.cs` | 场景切换（只按**场景名**加载）、当前序号、上一个/下一个/回总览、`Changed` 事件 |
| `Hub/HyExampleNavHost.cs` | 常驻 HYC UI 宿主（`AbsUISystem`，`DontDestroyOnLoad`），持有总览窗口与导航条 |
| `Hub/HyHubWindow.cs` | 总览窗口（列表 + 详情 + 翻页 + 打开），键盘 ↑↓/Enter/A/D |
| `Hub/HyNavBarWindow.cs` | 常驻导航条（`◀ A` / `D ▶` / `Esc 总览`），`Focusable=false` 不抢例子焦点 |
| `Hub/HyHubScene.cs` | Hub 场景里唯一的组件：叫起宿主、打开总览 |
| `Hub/HyUiKit.cs` | 代码搭 UGUI 的工具（左上角坐标系 + 路径式命名，`Folder` 铺满不改变坐标基准） |
| `Hub/Editor/HyExampleSceneBuilder.cs` | 按 JSON 生成/重建场景 + 写 BuildSettings（Hub 在 index 0） |

## 三、加一个新例子（4 步）

1. **写例子脚本**（`Examples/<线>/HyXxxExample.cs`，命名空间 `HYC.Simple.Examples`）：
   - `MonoBehaviour`，在 `Start()` 里自建场景（相机/地面/角色）与界面；
   - 界面用 `HyUiKit` 搭，窗口用 `HYC.Framework.UI.BaseWindowSystem<TBinder>`，经
     `HyExampleNavHost.Ensure().Open(typeof(你的窗口), host.Canvas.transform, view.transform, args)` 打开；
   - 需要读写框架数据时用**门面**：`{ns}.ConfigManager.Xxx.GetByID` / `ConfigRegistry`（只读）/ `LocalizationManager` 等；
   - ⚠️ 例子**不许**偷偷改宿主全局单例：注册了表就在 `OnDestroy` 里收拾（见 `HyConfigExample`）。
2. **加目录条目**（`Hub/Resources/hy-examples.json`）：
   ```json
   { "id": "attr-basics", "title": "属性：目录 → 预设 → 读写", "category": "数据",
     "scene": "Assets/HYCSimple/Examples/Data/HyAttrDemo.unity",
     "builder": "HYC.Simple.Examples.HyAttrExample",
     "summary": "...", "limits": "...", "tags": ["Attr", "HYC UI"] }
   ```
   `builder` 留空 = 场景是手搓/既有资产，生成器不碰它（如 DialogueDemo 与两个 Cinemachine 场景）。
3. **生成场景 + 写 BuildSettings**：菜单 `HYC Framework/Samples/Hub/Rebuild Example Scenes`
   （宿主里也可以跑 `tools/25-audit.ps1`，它走 `HyTestCli.FullAudit → EnsureExamples`）。
4. **Play**：打开 `Assets/HYCSimple/Hub/HyHub.unity` → 点条目 → 例子内按 `A`/`D`/`Esc`。

## 四、雷区

1. **场景名必须唯一**：路由只按名字加载（出包后 `Scene.path` 是空串，按路径加载在玩家端必失败）。
2. **`builder` 必须写含命名空间的全名**，且是 `MonoBehaviour`；写成静态类/System 会在生成时报错。
3. **Hub 场景必须进 BuildSettings 第 0 位**：播放器默认进总览；生成器会重排，别手改顺序。
4. **别在例子里常驻注册全局表**：`ConfigRegistry.Clear()` 会释放调用方持有的表（见框架 `Docs/20-已知问题.md` 的 HYC-BUG-001），
   例子结束要自己收干净，否则下一个例子读到的可能是别人的表。
5. **导航条不抢焦点**（`Focusable=false`）：例子自己的窗口才该拿焦点，否则热键/导航全被导航条吃掉。
6. **切场景用 `LoadSceneMode.Single`**：样例场景各自在 `Awake` 里搭相机/灯光，Additive 叠加会多相机、多 EventSystem 打架。
7. **JSON 的 Resources 名必须叫 `hy-examples`**：加载器写死了 `Resources.Load("hy-examples")`。

## 五、验证清单

- [ ] Hub 场景 Play 后左侧列出所有例子，右侧显示详情与「已知限制」。
- [ ] 点条目 → 打开；例子内导航条显示 `分类 · 标题 · i/N`。
- [ ] `A` / `D` 在例子间切换且**不切到 Hub**；`Esc` 回 Hub。
- [ ] 从任意例子回 Hub，列表仍完整（不会重复堆叠窗口）。
- [ ] `HYC Framework/Samples/Hub/Validate Catalog And Build Settings` 无 Error，BuildSettings 里 Hub 在 index 0。
- [ ] 宿主 `tools/25-audit.ps1` 通过（场景 0 丢脚本 + 目录校验通过）。
- [ ] 打包后 `HYCTest.exe -hycselftest` 自检通过（标记 `hub-ready` / `entered index=0` / `back-hub` / `pass`）。

> **为什么导航不写 PlayMode 测试**：Test Runner 会先运行编辑器当前场景，样例自建/销毁 World 会与测试夹具
> 互相踩（Entities 组里留死系统，每帧刷 `system state is not initialized`），噪声与被测逻辑无关且不受
> `LogAssert.ignoreFailingMessages` 控制。跨场景导航改由 `HySelfTestRunner` 在**真实 player** 里验证，
> 既干净又更接近用户实际点击路径。
