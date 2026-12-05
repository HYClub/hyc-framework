// =============================================================================
//  HYCSimple · Examples · 天赋树窗口
//
//  一张表看懂天赋树四态：
//    节点 | 等级 | 四态（Locked/Available/Upgradable/Unlocked） | 前置 | 消耗 | 操作
//
//  四态唯一真源是 `TalentRuntime.GetSlotState(id)`（不要在 UI 里自己推状态）。
//  点数由宿主提供：本例实现一个最小 `ITalentResourceProvider`（库里固定 8 点，可重置）。
// =============================================================================

namespace HYC.Simple.Examples.Talent
{
    /// <summary>最小点数提供器：一个整数池，够演示「前置 + 消耗 + 升级」。</summary>
    public sealed class HyTalentPointProvider : HYC.Framework.Talent.ITalentResourceProvider
    {
        public const string PointKey = "skill_point";
        public int Points;

        public HyTalentPointProvider(int points) { Points = points; }

        public int GetAvailable(string attrKey)
            => attrKey == PointKey ? Points : 0;

        public bool Consume(string attrKey, int amount)
        {
            if (attrKey != PointKey) return false;
            if (Points < amount) return false;
            Points -= amount;
            return true;
        }
    }

    /// <summary>天赋窗口的绑定。</summary>
    public sealed class HyTalentBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button AddPoints;
        public UnityEngine.UI.Button ResetButton;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            Status = FindText(root, "Status");
            Rows = Find(root, "Table/Rows") == null ? null : Find(root, "Table/Rows").transform;
            Footer = FindText(root, "Footer");
            Hint = FindText(root, "Hint");
            AddPoints = FindButton(root, "Actions/AddPoints");
            ResetButton = FindButton(root, "Actions/Reset");
        }

        private static UnityEngine.GameObject Find(UnityEngine.GameObject root, string path)
        {
            var t = root.transform.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static UnityEngine.UI.Text FindText(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Text>();

        private static UnityEngine.UI.Button FindButton(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Button>();
    }

    /// <summary>天赋逻辑窗口（不画卡片，只把状态机摊开）。</summary>
    public sealed partial class HyTalentWindow : HYC.Framework.UI.BaseWindowSystem<HyTalentBinder>
    {
        private const float RowHeight = 58f;
        private const int InitialPoints = 8;

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();

        private HYC.Framework.Talent.TalentTreeAsset _asset;
        private HYC.Framework.Talent.TalentRuntime _runtime;
        private HyTalentPointProvider _provider;
        private string _lastEvent = "";

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            BuildTree();
            Refresh();
        }

        public override void OnViewClose()
        {
            if (_runtime != null)
            {
                _runtime.OnUnlocked -= OnUnlocked;
                _runtime.OnChanged -= OnChanged;
            }
            base.OnViewClose();
            _rowViews.Clear();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        /// <summary>内存里造一棵三节点小树：火球术 → 灼烧(3 级) → 点燃。</summary>
        private void BuildTree()
        {
            _asset = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Talent.TalentTreeAsset>();
            _asset.name = "HyTalentDemoTree";
            _asset.displayName = "示例天赋树";

            var fireball = NewNode(1, "火球术", 1, 1);
            var burn = NewNode(2, "灼烧", 3, 1);
            var ignite = NewNode(3, "点燃", 1, 2);

            _asset.nodes.Add(fireball);
            _asset.nodes.Add(burn);
            _asset.nodes.Add(ignite);
            _asset.links.Add(new HYC.Framework.Talent.TalentLink(1, 2));   // 火球术 → 灼烧
            _asset.links.Add(new HYC.Framework.Talent.TalentLink(2, 3));   // 灼烧 → 点燃

            _provider = new HyTalentPointProvider(InitialPoints);

            var tree = HYC.Framework.Talent.TalentTree.Build(_asset);
            _runtime = new HYC.Framework.Talent.TalentRuntime();
            _runtime.Bind(tree);
            _runtime.Resources = _provider;
            _runtime.OnUnlocked += OnUnlocked;
            _runtime.OnChanged += OnChanged;

            var errors = new System.Collections.Generic.List<string>();
            var bad = tree.Validate(errors);
            UnityEngine.Debug.Log("[HYC-Hub][Talent] 树校验：错误 " + bad + " 条"
                + (bad > 0 ? "：" + string.Join(" / ", errors) : ""));
        }

        private static HYC.Framework.Talent.TalentNode NewNode(int id, string title, int maxLevel, int cost)
        {
            var node = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Talent.TalentNode>();
            node.name = "Talent_" + id + "_" + title;
            node.id = id;
            node.title = title;
            node.maxLevel = maxLevel;
            node.costs.Add(new HYC.Framework.Talent.TalentCost(HyTalentPointProvider.PointKey, cost));
            return node;
        }

        private void OnUnlocked(int nodeId) { _lastEvent = "解锁节点 #" + nodeId; }
        private void OnChanged(int nodeId) { _lastEvent = "状态已变化（节点 #" + nodeId + "）"; }

        private void Refresh()
        {
            if (View == null || _asset == null || _runtime == null) return;

            if (Binder.Title != null) Binder.Title.text = "天赋树 · 四态 / 前置 / 消耗";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "TalentTreeAsset（内存构造）→ TalentTree.Build → TalentRuntime.Bind + ITalentResourceProvider → GetSlotState / TryUnlock / TryLevelUp";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "剩余点数（" + HyTalentPointProvider.PointKey + "）=" + _provider.Points
                    + "　　树校验：TalentTree.Validate 已跑　　最近事件：" + (string.IsNullOrEmpty(_lastEvent) ? "—" : _lastEvent);
            }

            RebuildRows();

            if (Binder.Footer != null)
            {
                Binder.Footer.text = "四态流转：Locked —(前置全解锁且资源够)→ Available —(点)→ Upgradable —(每级+1)→ Unlocked。"
                    + " maxLevel=1 的节点从 Available 直接跳 Unlocked；点数不足/前置未满足时状态仍是 Locked。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "点每行右侧按钮解锁/升级　·　「+3 点」补充资源　·　「全部重置」回到初始　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void RebuildRows()
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            if (Binder.Rows == null) return;

            AddRow(-1, "#", "节点", "等级", "四态", "前置", "消耗", null, true);

            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var node = _asset.nodes[i];
                var id = node.id;
                var state = _runtime.GetSlotState(id);
                var level = _runtime.LevelOf(id);
                var preds = _runtime.Tree.PredecessorsOf(id);
                var predText = preds.Count == 0 ? "—" : JoinTitles(preds);
                var costText = CostText(node);
                var actionLabel = state == HYC.Framework.Talent.SlotState.Available ? "解锁"
                    : state == HYC.Framework.Talent.SlotState.Upgradable ? "升级"
                    : state == HYC.Framework.Talent.SlotState.Unlocked ? "已满" : "锁定";
                var actionable = state == HYC.Framework.Talent.SlotState.Available
                                 || state == HYC.Framework.Talent.SlotState.Upgradable;

                AddRow(i, node.id.ToString(), node.title, level + "/" + node.maxLevel, state.ToString(),
                    predText, costText, () => Act(id), false, actionLabel, actionable);
            }
        }

        private string CostText(HYC.Framework.Talent.TalentNode node)
        {
            if (node.costs == null || node.costs.Count == 0) return "—";
            var parts = new System.Collections.Generic.List<string>();
            for (var i = 0; i < node.costs.Count; i++)
            {
                parts.Add(node.costs[i].attrKey + "×" + node.costs[i].amount);
            }
            return string.Join(" + ", parts);
        }

        private static string JoinTitles(System.Collections.Generic.List<HYC.Framework.Talent.TalentNode> nodes)
        {
            var parts = new System.Collections.Generic.List<string>();
            for (var i = 0; i < nodes.Count; i++) parts.Add(nodes[i].title);
            return string.Join(" / ", parts);
        }

        private void Act(int nodeId)
        {
            var state = _runtime.GetSlotState(nodeId);
            var ok = state == HYC.Framework.Talent.SlotState.Available
                ? _runtime.TryUnlock(nodeId)
                : state == HYC.Framework.Talent.SlotState.Upgradable && _runtime.TryLevelUp(nodeId);
            _lastEvent = (ok ? "操作成功：" : "操作被拒：") + "节点 #" + nodeId + "（" + state + "）";
            Refresh();
        }

        private void AddRow(int index, string id, string title, string level, string state, string preds,
            string cost, System.Action onClick, bool isHeader, string actionLabel = "", bool actionable = false)
        {
            var y = (index + 1) * RowHeight;
            var go = new UnityEngine.GameObject(isHeader ? "Header" : "Row" + index,
                typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(Binder.Rows, false);
            rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rt.pivot = new UnityEngine.Vector2(0f, 1f);
            rt.sizeDelta = new UnityEngine.Vector2(1180f, RowHeight - 6f);
            rt.anchoredPosition = new UnityEngine.Vector2(0f, -y);

            if (!isHeader)
            {
                var stripe = go.AddComponent<UnityEngine.UI.Image>();
                stripe.color = index % 2 == 0
                    ? new UnityEngine.Color(0.10f, 0.12f, 0.15f, 0.85f)
                    : new UnityEngine.Color(0.08f, 0.09f, 0.12f, 0.85f);
                stripe.raycastTarget = false;
            }

            var head = new UnityEngine.Color(0.55f, 0.72f, 0.95f);
            var body = new UnityEngine.Color(0.82f, 0.86f, 0.92f);
            var color = isHeader ? head : body;
            var size = isHeader ? 15 : 18;

            Cell(go.transform, "Id", 10f, 50f, id, size, color);
            Cell(go.transform, "Title", 70f, 200f, title, size, color);
            Cell(go.transform, "Level", 280f, 100f, level, size, color);
            var stateColor = isHeader ? head
                : state == "Unlocked" ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                : state == "Upgradable" ? new UnityEngine.Color(0.95f, 0.87f, 0.60f)
                : state == "Available" ? new UnityEngine.Color(0.55f, 0.72f, 0.95f)
                : new UnityEngine.Color(0.55f, 0.60f, 0.68f);
            Cell(go.transform, "State", 390f, 180f, state, size, stateColor);
            Cell(go.transform, "Preds", 580f, 230f, preds, size, color);
            Cell(go.transform, "Cost", 820f, 170f, cost, size, color);

            if (!isHeader && onClick != null)
            {
                var button = HYC.Simple.Hub.HyUiKit.Button(go.transform, "Act", 1000f, 8f, 150f, RowHeight - 22f,
                    actionLabel, onClick);
                button.interactable = actionable;
            }

            _rowViews.Add(go);
        }

        private static UnityEngine.UI.Text Cell(UnityEngine.Transform parent, string name, float x, float w,
            string value, int size, UnityEngine.Color color)
        {
            return HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
        }

        /// <summary>代码搭窗口（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "天赋树 · 四态 / 前置 / 消耗", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1600f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 118f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 158f, 1240f, 250f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 166f, 1220f, 234f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/AddPoints", 80f, 430f, 170f, 48f, "+3 点 (1)",
                () => { _provider.Points += 3; _lastEvent = "补充 3 点"; Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Reset", 260f, 430f, 170f, 48f, "全部重置 (R)",
                () => { BuildTree(); _lastEvent = "已重置"; Refresh(); });

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 500f, 1700f, 80f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _provider.Points += 3;
                _lastEvent = "补充 3 点";
                Refresh();
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                BuildTree();
                _lastEvent = "已重置";
                Refresh();
            }
        }
    }
}
