// =============================================================================
//  HYCSimple · 天赋树示例 · 一键生成（编辑器专用）
//
//  一条菜单把"看得见的天赋面板"造出来：
//     ① 树资产   Assets/HYCSampleTalent/HYCSimpleTalentTree.asset（5 节点 / 5 连线，SO 子资源）
//     ② 样式资产 Assets/HYCSampleTalent/HYCSimpleTalentStyle.asset（四态色调，无美术图也能看出差别）
//     ③ 场景物体 Canvas(含相机/EventSystem 按需) + TalentPanel(TalentTreeView + Demo)
//     ④ 调 TalentUIHierarchyBuilder.Build → 卡片 + 连线全部生成
//
//  为什么示例里节点**不带消耗**：黑板上每个属性都必须绑定一条配置行，否则校验报 Error、
//  生成被拦。示例不想逼你先建配置表，所以用"零消耗"的树 —— 点一下就能推状态，照样演示四态。
//
//  ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名，不引入 using 命名空间。
// =============================================================================
#if UNITY_EDITOR

namespace HYC.Simple.Editor
{
    /// <summary>天赋面板示例生成器。</summary>
    public static class HYCSimpleTalentSampleBuilder
    {
        private const string AssetDir = "Assets/HYCSampleTalent";
        private const string TreePath = AssetDir + "/HYCSimpleTalentTree.asset";
        private const string StylePath = AssetDir + "/HYCSimpleTalentStyle.asset";

        /// <summary>示例树 id。刻意避开业务常用的小号(900101 段与 BT 示例的 900001 同风格的隔离区)。</summary>
        private const long SampleTreeId = 900101;

        [UnityEditor.MenuItem("HYC Framework/Samples/Talent/创建示例天赋面板", false, 30)]
        public static void BuildSampleFromMenu()
        {
            CreateSamplePanel();
        }

        /// <summary>建资产 + 建面板 + 生成卡片与连线。可被「创建全部示例资产」复用。</summary>
        public static void CreateSamplePanel()
        {
            EnsureFolder();

            HYC.Framework.Talent.TalentTreeAsset tree = CreateTree();
            HYC.Framework.Talent.TalentStyleProfile profile = CreateStyleProfile();

            UnityEngine.GameObject panelGo = CreatePanel(tree, profile);
            HYC.Framework.Talent.TalentTreeView view = panelGo.GetComponent<HYC.Framework.Talent.TalentTreeView>();

            string err = HYC.Framework.Talent.Editor.TalentUIHierarchyBuilder.Build(view);
            if (err != null)
            {
                UnityEngine.Debug.LogError("[HYCSimple] 天赋示例生成失败：" + err);
                return;
            }

            // Overlay 画布下 LineRenderer 会被 UI 盖住 —— 自动切到 UGUI 网格实现，保证开箱可见。
            UnityEngine.Canvas canvas = panelGo.GetComponentInParent<UnityEngine.Canvas>();
            if (canvas != null && canvas.renderMode == UnityEngine.RenderMode.ScreenSpaceOverlay && view.linkLayer != null)
            {
                view.linkLayer.SetMode(HYC.Framework.Talent.TalentLinkRenderMode.UiGraphic);
                UnityEngine.Debug.Log("[HYCSimple] 当前 Canvas 是 Screen Space - Overlay，" +
                                      "连线已自动切到 UiGraphic 模式（每段一个 Image，与卡片同一条渲染路径；" +
                                      "LineRenderer 在该模式下会被 UI 盖住）。");
            }

            UnityEditor.Selection.activeGameObject = panelGo;
            UnityEditor.SceneView.RepaintAll();

            UnityEngine.Debug.Log("[HYCSimple] 天赋面板已生成：卡片 " + view.Nodes.Count +
                                  " 张、连线 " + (view.linkLayer != null ? view.linkLayer.Count : 0) +
                                  " 根。进 Play 点卡片即可看四态流转；点数为 " +
                                  panelGo.GetComponent<HYCSimpleTalentDemo>().skillPoints + "。");
        }

        // ------------------------------------------------------------
        //  ① 树资产
        // ------------------------------------------------------------

        private static HYC.Framework.Talent.TalentTreeAsset CreateTree()
        {
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Talent.TalentTreeAsset>(TreePath) != null)
                UnityEditor.AssetDatabase.DeleteAsset(TreePath);

            HYC.Framework.Talent.TalentTreeAsset tree =
                UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Talent.TalentTreeAsset>();
            tree.treeId = SampleTreeId;
            tree.displayName = "示例天赋树";

            // 节点：id / 名字 / 最高等级 / 编辑器坐标(y 向下，生成器会翻成 UGUI 的 y 向上)
            HYC.Framework.Talent.TalentNode n1 = NewNode(1, "火球术", 1, new UnityEngine.Vector2(360f, 20f));
            HYC.Framework.Talent.TalentNode n2 = NewNode(2, "灼烧", 3, new UnityEngine.Vector2(170f, 170f));
            HYC.Framework.Talent.TalentNode n3 = NewNode(3, "烈焰", 1, new UnityEngine.Vector2(550f, 170f));
            HYC.Framework.Talent.TalentNode n4 = NewNode(4, "点燃", 2, new UnityEngine.Vector2(360f, 320f));
            HYC.Framework.Talent.TalentNode n5 = NewNode(5, "火海", 1, new UnityEngine.Vector2(360f, 470f));

            tree.nodes.Add(n1);
            tree.nodes.Add(n2);
            tree.nodes.Add(n3);
            tree.nodes.Add(n4);
            tree.nodes.Add(n5);

            // 前置关系(DAG，可多前置)：1 → 2/3，2/3 → 4，4 → 5
            tree.links.Add(new HYC.Framework.Talent.TalentLink(1, 2));
            tree.links.Add(new HYC.Framework.Talent.TalentLink(1, 3));
            tree.links.Add(new HYC.Framework.Talent.TalentLink(2, 4));
            tree.links.Add(new HYC.Framework.Talent.TalentLink(3, 4));
            tree.links.Add(new HYC.Framework.Talent.TalentLink(4, 5));

            UnityEditor.AssetDatabase.CreateAsset(tree, TreePath);
            AddSubAsset(tree, n1);
            AddSubAsset(tree, n2);
            AddSubAsset(tree, n3);
            AddSubAsset(tree, n4);
            AddSubAsset(tree, n5);
            UnityEditor.AssetDatabase.SaveAssets();
            return tree;
        }

        private static HYC.Framework.Talent.TalentNode NewNode(int id, string title, int maxLevel, UnityEngine.Vector2 pos)
        {
            HYC.Framework.Talent.TalentNode n =
                UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Talent.TalentNode>();
            n.name = "Node_" + id + "_" + title;
            n.id = id;
            n.title = title;
            n.maxLevel = UnityEngine.Mathf.Max(1, maxLevel);
            n.editorPosition = pos;
            return n;
        }

        /// <summary>
        /// 节点必须作为**子资源**写进树资产 —— 这样 Project 窗口能展开树、把单个节点拖进 slot。
        /// (TalentNode 单独一个 .cs 文件也是为了这个: 子资源要能解析到 MonoScript。)
        /// </summary>
        private static void AddSubAsset(
            HYC.Framework.Talent.TalentTreeAsset tree, HYC.Framework.Talent.TalentNode node)
        {
            UnityEditor.AssetDatabase.AddObjectToAsset(node, tree);
        }

        // ------------------------------------------------------------
        //  ② 样式资产
        // ------------------------------------------------------------

        private static HYC.Framework.Talent.TalentStyleProfile CreateStyleProfile()
        {
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Talent.TalentStyleProfile>(StylePath) != null)
                UnityEditor.AssetDatabase.DeleteAsset(StylePath);

            HYC.Framework.Talent.TalentStyleProfile profile =
                UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Talent.TalentStyleProfile>();
            profile.EnsureAllStates();

            // 示例没有美术图: 只用色调区分四态。
            // Image 没配 sprite 时会画成纯色块，所以四态一眼能分辨 —— 换成真图只需往对应态塞 Sprite。
            SetTint(profile, HYC.Framework.Talent.SlotState.Locked, new UnityEngine.Color(0.28f, 0.28f, 0.28f, 1f));
            SetTint(profile, HYC.Framework.Talent.SlotState.Available, new UnityEngine.Color(0.30f, 0.45f, 0.29f, 1f));
            SetTint(profile, HYC.Framework.Talent.SlotState.Upgradable, new UnityEngine.Color(0.45f, 0.38f, 0.22f, 1f));
            SetTint(profile, HYC.Framework.Talent.SlotState.Unlocked, new UnityEngine.Color(0.50f, 0.42f, 0.24f, 1f));

            UnityEditor.AssetDatabase.CreateAsset(profile, StylePath);
            UnityEditor.AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SetTint(
            HYC.Framework.Talent.TalentStyleProfile profile,
            HYC.Framework.Talent.SlotState state,
            UnityEngine.Color tint)
        {
            HYC.Framework.Talent.TalentStateVisual v = profile.Get(state);
            if (v != null) v.backgroundTint = tint;
        }

        // ------------------------------------------------------------
        //  ③ 场景物体
        // ------------------------------------------------------------

        private static UnityEngine.GameObject CreatePanel(
            HYC.Framework.Talent.TalentTreeAsset tree,
            HYC.Framework.Talent.TalentStyleProfile profile)
        {
            UnityEngine.Canvas canvas = UnityEngine.Object.FindObjectOfType<UnityEngine.Canvas>();
            if (canvas == null) canvas = CreateCanvas();

            EnsureEventSystem();

            UnityEngine.GameObject panelGo = new UnityEngine.GameObject(
                "TalentPanel",
                typeof(UnityEngine.RectTransform),
                typeof(HYC.Framework.Talent.TalentTreeView),
                typeof(HYCSimpleTalentDemo));

            UnityEngine.RectTransform rt = panelGo.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = new UnityEngine.Vector2(0.5f, 0.5f);
            rt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
            rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
            rt.sizeDelta = new UnityEngine.Vector2(1000f, 700f);
            rt.anchoredPosition = UnityEngine.Vector2.zero;

            HYC.Framework.Talent.TalentTreeView view = panelGo.GetComponent<HYC.Framework.Talent.TalentTreeView>();
            view.treeAsset = tree;
            view.styleProfile = profile;
            view.defaultState = HYC.Framework.Talent.SlotState.Locked;

            HYCSimpleTalentDemo demo = panelGo.GetComponent<HYCSimpleTalentDemo>();
            demo.view = view;
            demo.autoInitialize = true;

            UnityEditor.Undo.RegisterCreatedObjectUndo(panelGo, "创建天赋示例面板");
            UnityEditor.EditorUtility.SetDirty(panelGo);
            return panelGo;
        }

        private static UnityEngine.Canvas CreateCanvas()
        {
            UnityEngine.GameObject camGo = new UnityEngine.GameObject("Sample Camera", typeof(UnityEngine.Camera));
            camGo.tag = "MainCamera";
            camGo.transform.position = new UnityEngine.Vector3(0f, 0f, -10f);

            UnityEngine.Camera cam = camGo.GetComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
            cam.backgroundColor = new UnityEngine.Color(0.12f, 0.12f, 0.13f, 1f);

            // 必须 Screen Space - Camera：LineRenderer 是 Renderer，Overlay 画布下会被 UI 盖住。
            UnityEngine.GameObject canvasGo = new UnityEngine.GameObject(
                "Sample Canvas",
                typeof(UnityEngine.Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));

            UnityEngine.Canvas canvas = canvasGo.GetComponent<UnityEngine.Canvas>();
            canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);

            UnityEditor.Undo.RegisterCreatedObjectUndo(canvasGo, "创建示例 Canvas");
            return canvas;
        }

        /// <summary>按钮要点得动就必须有 EventSystem；场景里已有就不重复建。</summary>
        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;

            UnityEngine.GameObject es = new UnityEngine.GameObject(
                "EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem));

#if ENABLE_INPUT_SYSTEM
            // 与 FrameworkBootstrapBase.EnsureEventSystem 同策略：新输入工程不用 StandaloneInputModule
            //（它每帧读旧 UnityEngine.Input，在「仅 Input System」下每帧抛异常、EventSystem.TickModules 中断 ⇒ 点击全失效）。
            // 这里保留模块全套默认动作（含导航）：样例面板不是 HYC 窗口，没有框架焦点管理器接管键盘导航；
            // 编辑器期赋的动作引用是非资产对象、存场景后失效，进 Play 时模块 OnEnable 会自己重赋默认动作。
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#elif ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif

            UnityEditor.Undo.RegisterCreatedObjectUndo(es, "创建 EventSystem");
        }

        private static void EnsureFolder()
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder(AssetDir))
                UnityEditor.AssetDatabase.CreateFolder("Assets", "HYCSampleTalent");
        }
    }
}
#endif
