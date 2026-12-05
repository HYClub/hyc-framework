// ============================================================
// HYC Framework - 天赋树模块(Editor)
// 文件: Editor/Talent/TalentUIHierarchyBuilder.cs
// 说明: 「⚡ 生成 UI」的实现 —— 把天赋树资产烘焙成**真实 UGUI 层级**(不是空壳 prefab):
//         面板根
//         ├─ Nodes/Node_<id>_<名字>   ← 底图/边框/图标/角标/标题/等级/消耗/按钮
//         └─ Links/                   ← TalentLinkLayer + 每条前置关系一根线
//
// 生成后你只需要**拖位置**: 卡片有数据、有按钮、有四态外观, 连线自动跟着卡片走。
//
// 两个关键机制:
//   · 位置回写: 重生成前先读场景里现有 Node_<id> 的 anchoredPosition, 有就沿用
//     ⇒ 你摆过一次的版式不会被覆盖。
//   · 编辑期可见: 生成完立即调 TalentTreeView.ApplyStaticVisuals(), 不进 Play 也能看到四态外观。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent.Editor
{
    /// <summary>天赋树 → UGUI 层级的烘焙器。</summary>
    public static class TalentUIHierarchyBuilder
    {
        /// <summary>生成物容器名(卡片全在这里, 重生成只清空它, 不动你手搭的东西)。</summary>
        public const string NodesContainerName = "Nodes";

        /// <summary>连线层容器名。</summary>
        public const string LinksContainerName = "Links";

        /// <summary>
        /// 对指定 <see cref="TalentTreeView"/> 生成/刷新整棵 UI。返回 null 表示成功, 否则是错误信息。
        /// </summary>
        public static string Build(TalentTreeView view, float layoutScale = 1f)
        {
            if (view == null) return "没有 TalentTreeView。";
            if (view.treeAsset == null) return "TalentTreeView 上没有指定天赋树资产。";

            TalentTreeAsset asset = view.treeAsset;

            // 1. 有 Error 就不生成 —— 生成物只反映正确的树。
            System.Collections.Generic.List<TalentIssue> issues = TalentTreeValidator.Validate(asset);
            string errors = "";
            for (int i = 0; i < issues.Count; i++)
            {
                if (!issues[i].IsError) continue;
                if (errors.Length > 0) errors += "\n";
                errors += "· " + issues[i].Message;
            }
            if (errors.Length > 0) return "天赋树有错误，先修正：\n" + errors;

            UnityEditor.Undo.RegisterFullObjectHierarchyUndo(view.gameObject, "生成天赋 UI");

            // 2. 容器
            UnityEngine.RectTransform nodesRoot = EnsureContainer(view.transform, NodesContainerName);
            UnityEngine.RectTransform linksRoot = EnsureContainer(view.transform, LinksContainerName);

            TalentLinkLayer layer = linksRoot.GetComponent<TalentLinkLayer>();
            if (layer == null) layer = linksRoot.gameObject.AddComponent<TalentLinkLayer>();
            view.linkLayer = layer;

            // 3. 位置回写(必须在销毁旧卡片之前读)
            System.Collections.Generic.Dictionary<int, UnityEngine.Vector2> saved = CollectPositions(nodesRoot);

            // 4. 清理旧卡片
            for (int i = nodesRoot.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(nodesRoot.GetChild(i).gameObject);
            }

            // 5. 建卡片
            UnityEngine.Rect bounds = ComputeEditorBounds(asset);
            UnityEngine.Vector2 cardSize = view.styleProfile != null ? view.styleProfile.nodeSize : new UnityEngine.Vector2(150f, 96f);

            var nodes = new System.Collections.Generic.List<TalentNodeView>(asset.nodes.Count);
            var cards = new System.Collections.Generic.Dictionary<int, UnityEngine.RectTransform>();

            for (int i = 0; i < asset.nodes.Count; i++)
            {
                TalentNode node = asset.nodes[i];
                if (node == null) continue;

                UnityEngine.Vector2 pos;
                if (!saved.TryGetValue(node.id, out pos))
                    pos = MapPosition(node.editorPosition, bounds, cardSize, layoutScale);

                TalentNodeView nv = BuildCard(nodesRoot, node, view.styleProfile, view, pos, cardSize);
                nodes.Add(nv);
                cards[node.id] = (UnityEngine.RectTransform)nv.transform;
            }

            // 6. 连线的绑定表(状态先给 defaultState, 之后由 view.SyncLinkStates 覆盖)
            layer.Clear();
            var bindings = layer.Bindings;
            for (int i = 0; i < asset.links.Count; i++)
            {
                TalentLink l = asset.links[i];
                if (l == null) continue;

                UnityEngine.RectTransform from;
                UnityEngine.RectTransform to;
                if (!cards.TryGetValue(l.from, out from)) continue;
                if (!cards.TryGetValue(l.to, out to)) continue;

                bindings.Add(new TalentLinkBinding(from, to, view.defaultState));
            }
            layer.Rebuild();

            // 7. 收口
            view.SetNodes(nodes);
            view.ApplyStaticVisuals();
            view.SyncLinkStates();

            UnityEditor.EditorUtility.SetDirty(view);
            UnityEditor.EditorUtility.SetDirty(layer);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            return null;
        }

        // ------------------------------------------------------------
        //  卡片
        // ------------------------------------------------------------

        private static TalentNodeView BuildCard(
            UnityEngine.RectTransform parent,
            TalentNode node,
            TalentStyleProfile profile,
            TalentTreeView owner,
            UnityEngine.Vector2 anchoredPos,
            UnityEngine.Vector2 cardSize)
        {
            bool hasDesc = !string.IsNullOrEmpty(node.descText) || !string.IsNullOrEmpty(node.descLocKey);
            float h = cardSize.y + (hasDesc ? 16f : 0f);
            float w = cardSize.x;

            UnityEngine.RectTransform root = NewRect("Node_" + node.id + "_" + SafeName(node.title), parent);
            root.sizeDelta = new UnityEngine.Vector2(w, h);
            root.anchoredPosition = anchoredPos;
            root.pivot = new UnityEngine.Vector2(0.5f, 0.5f);

            // 底图 / 边框: 铺满
            UnityEngine.UI.Image bg = BuildImage(root, "Bg", Stretch());
            UnityEngine.UI.Image border = BuildImage(root, "Border", Stretch());

            // 图标(左上)
            float iconSize = profile != null ? profile.iconSize : 34f;
            UnityEngine.UI.Image icon = BuildImage(root, "Icon", TopLeft(8f, 8f, iconSize, iconSize));

            // 状态角标(右上)
            UnityEngine.UI.Image badge = BuildImage(root, "Badge", TopRight(7f, 7f, 20f, 20f));

            // 文本列(图标右侧)
            float textX = 8f + iconSize + 6f;
            float textW = w - textX - 8f;

            TMPro.TMP_Text title = BuildText(root, "Title", textX, 7f, textW, 18f, 12.5f, true);
            TMPro.TMP_Text level = BuildText(root, "Level", textX, 25f, textW, 15f, 10f, false);
            TMPro.TMP_Text desc = hasDesc ? BuildText(root, "Desc", 8f, h - 64f, w - 16f, 16f, 9.5f, false) : null;
            TMPro.TMP_Text cost = BuildText(root, "Cost", 8f, h - 46f, w - 16f, 14f, 9.5f, false);

            // 按钮(底部): 距底 8、高 22 ⇒ 上沿在 h-30
            UnityEngine.RectTransform btnRt = NewRect("Button", root);
            UnityEngine.UI.Image btnImg = btnRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            UnityEngine.UI.Button button = btnRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = btnImg;
            SetBottomStretch(btnRt, 8f, 8f, 8f, 22f);

            TMPro.TMP_Text btnLabel = BuildText(btnRt, "Label", 0f, 0f, 0f, 0f, 10f, true);
            SetStretch(btnLabel.rectTransform);

            TalentNodeView nv = root.gameObject.AddComponent<TalentNodeView>();
            nv.owner = owner;
            nv.node = node;
            nv.nodeId = node.id;
            nv.background = bg;
            nv.border = border;
            nv.icon = icon;
            nv.badge = badge;
            nv.title = title;
            nv.level = level;
            nv.cost = cost;
            nv.desc = desc;
            nv.button = button;
            nv.buttonLabel = btnLabel;

            return nv;
        }

        /// <summary>按局部矩形定位的子节点(生成器的"绝对坐标"布局器)。</summary>
        private struct Slot
        {
            public float Left, Top, Width, Height;
            public Slot(float left, float top, float width, float height)
            {
                Left = left; Top = top; Width = width; Height = height;
            }
        }

        private static Slot Stretch() { return new Slot(float.NaN, float.NaN, float.NaN, float.NaN); }

        private static Slot TopLeft(float left, float top, float w, float h) { return new Slot(left, top, w, h); }

        private static Slot TopRight(float right, float top, float w, float h) { return new Slot(-right, top, w, h); }

        private static UnityEngine.UI.Image BuildImage(
            UnityEngine.RectTransform parent, string name, Slot slot)
        {
            UnityEngine.RectTransform rt = NewRect(name, parent);
            UnityEngine.UI.Image img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;

            if (float.IsNaN(slot.Left))
            {
                SetStretch(rt);
            }
            else if (slot.Left < 0f)
            {
                // 右上角
                rt.anchorMin = new UnityEngine.Vector2(1f, 1f);
                rt.anchorMax = new UnityEngine.Vector2(1f, 1f);
                rt.pivot = new UnityEngine.Vector2(1f, 1f);
                rt.sizeDelta = new UnityEngine.Vector2(slot.Width, slot.Height);
                rt.anchoredPosition = new UnityEngine.Vector2(slot.Left, -slot.Top);
            }
            else
            {
                rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
                rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
                rt.pivot = new UnityEngine.Vector2(0f, 1f);
                rt.sizeDelta = new UnityEngine.Vector2(slot.Width, slot.Height);
                rt.anchoredPosition = new UnityEngine.Vector2(slot.Left, -slot.Top);
            }
            return img;
        }

        private static TMPro.TMP_Text BuildText(
            UnityEngine.RectTransform parent, string name,
            float left, float top, float width, float height,
            float fontSize, bool bold)
        {
            UnityEngine.RectTransform rt = NewRect(name, parent);
            TMPro.TextMeshProUGUI text = rt.gameObject.AddComponent<TMPro.TextMeshProUGUI>();

            text.text = "";
            text.fontSize = fontSize;
            text.fontStyle = bold ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal;
            text.raycastTarget = false;
            text.alignment = TMPro.TextAlignmentOptions.Left;
            text.color = UnityEngine.Color.white;

            bool stretch = width <= 0f && height <= 0f;
            if (stretch)
            {
                SetStretch(rt);
                rt.offsetMin = UnityEngine.Vector2.zero;
                rt.offsetMax = UnityEngine.Vector2.zero;
                text.alignment = TMPro.TextAlignmentOptions.Center;
            }
            else
            {
                rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
                rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
                rt.pivot = new UnityEngine.Vector2(0f, 1f);
                rt.sizeDelta = new UnityEngine.Vector2(width, height);
                rt.anchoredPosition = new UnityEngine.Vector2(left, -top);
            }
            return text;
        }

        // ------------------------------------------------------------
        //  布局工具
        // ------------------------------------------------------------

        private static UnityEngine.RectTransform NewRect(string name, UnityEngine.Transform parent)
        {
            UnityEngine.GameObject go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            UnityEngine.RectTransform rt = (UnityEngine.RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void SetStretch(UnityEngine.RectTransform rt)
        {
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.offsetMin = UnityEngine.Vector2.zero;
            rt.offsetMax = UnityEngine.Vector2.zero;
            rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
        }

        /// <summary>底部拉伸: 距左/右/底各一段, 固定高度。</summary>
        private static void SetBottomStretch(UnityEngine.RectTransform rt, float left, float bottom, float right, float height)
        {
            rt.anchorMin = new UnityEngine.Vector2(0f, 0f);
            rt.anchorMax = new UnityEngine.Vector2(1f, 0f);
            rt.pivot = new UnityEngine.Vector2(0.5f, 0f);
            rt.offsetMin = new UnityEngine.Vector2(left, bottom);
            rt.offsetMax = new UnityEngine.Vector2(-right, bottom + height);
        }

        private static UnityEngine.RectTransform EnsureContainer(UnityEngine.Transform parent, string name)
        {
            UnityEngine.Transform found = parent.Find(name);
            if (found != null)
            {
                UnityEngine.RectTransform existing = found as UnityEngine.RectTransform;
                if (existing != null) return existing;
            }

            UnityEngine.RectTransform rt = NewRect(name, parent);
            SetStretch(rt);
            return rt;
        }

        // ------------------------------------------------------------
        //  位置
        // ------------------------------------------------------------

        /// <summary>读现有卡片的 anchoredPosition(位置回写: 摆过一次就不再被覆盖)。</summary>
        private static System.Collections.Generic.Dictionary<int, UnityEngine.Vector2> CollectPositions(UnityEngine.RectTransform nodesRoot)
        {
            var map = new System.Collections.Generic.Dictionary<int, UnityEngine.Vector2>();
            TalentNodeView[] existing = nodesRoot.GetComponentsInChildren<TalentNodeView>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                TalentNodeView v = existing[i];
                if (v == null) continue;

                int id = v.nodeId;
                if (id == 0) id = ParseIdFromName(v.gameObject.name);
                if (id == 0) continue;

                UnityEngine.RectTransform rt = v.transform as UnityEngine.RectTransform;
                if (rt == null) continue;
                map[id] = rt.anchoredPosition;
            }
            return map;
        }

        /// <summary>从 <c>Node_&lt;id&gt;_&lt;名字&gt;</c> 里解析 id(旧卡片可能没填 nodeId)。</summary>
        private static int ParseIdFromName(string goName)
        {
            if (string.IsNullOrEmpty(goName)) return 0;
            string[] parts = goName.Split('_');
            if (parts.Length < 2) return 0;
            int id;
            return int.TryParse(parts[1], out id) ? id : 0;
        }

        /// <summary>编辑器坐标(左上角、y 向下) → UGUI anchoredPosition(中心、y 向上)。</summary>
        private static UnityEngine.Vector2 MapPosition(
            UnityEngine.Vector2 editorPos,
            UnityEngine.Rect bounds,
            UnityEngine.Vector2 cardSize,
            float scale)
        {
            float cx = editorPos.x + cardSize.x * 0.5f - bounds.center.x;
            float cy = editorPos.y + cardSize.y * 0.5f - bounds.center.y;
            return new UnityEngine.Vector2(cx * scale, -cy * scale);
        }

        /// <summary>所有节点在编辑器里的包围盒。</summary>
        private static UnityEngine.Rect ComputeEditorBounds(TalentTreeAsset asset)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            bool any = false;

            for (int i = 0; i < asset.nodes.Count; i++)
            {
                TalentNode n = asset.nodes[i];
                if (n == null) continue;
                any = true;
                if (n.editorPosition.x < minX) minX = n.editorPosition.x;
                if (n.editorPosition.y < minY) minY = n.editorPosition.y;
                if (n.editorPosition.x > maxX) maxX = n.editorPosition.x;
                if (n.editorPosition.y > maxY) maxY = n.editorPosition.y;
            }

            if (!any) return new UnityEngine.Rect(-450f, -300f, 900f, 600f);
            // 用"节点左上角"当包围盒; 加半张卡片的余量避免贴边
            return new UnityEngine.Rect(minX, minY, UnityEngine.Mathf.Max(1f, maxX - minX), UnityEngine.Mathf.Max(1f, maxY - minY));
        }

        private static string SafeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Unnamed";
            return raw.Replace("/", "_").Replace("\\", "_").Replace(":", "_");
        }

        // ------------------------------------------------------------
        //  菜单
        // ------------------------------------------------------------

        /// <summary>对选中的 TalentTreeView 生成 UI。</summary>
        [UnityEditor.MenuItem("HYC Framework/Talent/Generate UI (Selected)", false, 51)]
        private static void GenerateFromSelection()
        {
            TalentTreeView view = null;
            UnityEngine.GameObject go = UnityEditor.Selection.activeGameObject;
            if (go != null) view = go.GetComponent<TalentTreeView>();
            if (view == null && go != null) view = go.GetComponentInParent<TalentTreeView>();

            if (view == null)
            {
                UnityEditor.EditorUtility.DisplayDialog("生成天赋 UI", "请先在 Hierarchy 里选中挂了 TalentTreeView 的物体。", "好");
                return;
            }

            string err = Build(view);
            if (err != null) UnityEditor.EditorUtility.DisplayDialog("生成天赋 UI 失败", err, "好");
        }

        /// <summary>新建一份四态样式资产(菜单与 Inspector 按钮共用)。返回创建的资产, 取消返回 null。</summary>
        public static TalentStyleProfile CreateStyleProfileAsset()
        {
            TalentStyleProfile profile = UnityEngine.ScriptableObject.CreateInstance<TalentStyleProfile>();
            profile.EnsureAllStates();

            string path = UnityEditor.EditorUtility.SaveFilePanelInProject(
                "新建天赋样式资产", "NewTalentStyle", "asset", "选择保存位置");
            if (string.IsNullOrEmpty(path)) return null;

            UnityEditor.AssetDatabase.CreateAsset(profile, path);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.Selection.activeObject = profile;
            return profile;
        }

        /// <summary>新建一份四态样式资产(四态条目已预置)。</summary>
        [UnityEditor.MenuItem("HYC Framework/Talent/Create Style Profile", false, 52)]
        private static void CreateStyleProfileMenu()
        {
            CreateStyleProfileAsset();
        }
    }
}
