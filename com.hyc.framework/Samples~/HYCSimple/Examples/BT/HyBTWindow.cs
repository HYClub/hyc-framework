// =============================================================================
//  HYCSimple · Examples · 行为树窗口
//
//  一屏把「树长什么样 + 现在跑到哪个节点」摊开：
//    缩进的节点列表（类型 / GameCustom 的 subType） + 每节点运行时状态 + 根结果统计
//
//  ⚠️ 读树结构必须 unsafe：`BTManager.TryGet` 返回 `BTRootBlob*`（Blob 是原生内存，
//     不能托管拷贝）。本文件因此放在 HYCSimple.Examples.BT 程序集（allowUnsafeCode=true）。
//
//  ⚠️ 节点运行时状态要传 nodeCount：`BTManager.GetNodeStates(entity, treeId, nodeCount)`
//     返回的是 manager 内部持久数组（**不要 Dispose**），按节点序 = Blob 节点序。
// =============================================================================

namespace HYC.Simple.Examples.BT
{
    /// <summary>行为树窗口的绑定。</summary>
    public sealed class HyBTBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button ResetButton;
        public UnityEngine.UI.Button Pause;
        public UnityEngine.UI.Button Speed;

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
            ResetButton = FindButton(root, "Actions/Reset");
            Pause = FindButton(root, "Actions/Pause");
            Speed = FindButton(root, "Actions/Speed");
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

    /// <summary>行为树可视化窗口。</summary>
    public sealed unsafe partial class HyBTWindow : HYC.Framework.UI.BaseWindowSystem<HyBTBinder>
    {
        private const long SampleTreeId = 900001;
        private const float RowHeight = 40f;
        private const float TickSlow = 0.5f;
        private const float TickFast = 0.1f;
        private const float TickPaused = 3600f;   // 「暂停」= 把 Tick 间隔拉到一小时

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();
        private readonly System.Collections.Generic.List<UnityEngine.UI.Text> _stateLabels =
            new System.Collections.Generic.List<UnityEngine.UI.Text>();

        private Unity.Entities.Entity _entity = Unity.Entities.Entity.Null;
        private int _builtNodeCount = -1;
        private float _nextRefresh;
        private bool _paused;
        private float _tickInterval = TickFast;

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            EnsureTree();
            EnsureEntity();
            Refresh();
        }

        public override void OnViewClose()
        {
            DestroyEntity();
            base.OnViewClose();
            _rowViews.Clear();
            _stateLabels.Clear();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private Unity.Entities.EntityManager EntityManager =>
            Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;

        private void EnsureTree()
        {
            // 打包链路：StreamingAssets/BTBlob/*.blob（编辑器里 BTBlobLoader 走 StreamingAssets 抽象，同样可用）
            var loaded = HYC.Framework.BT.BTBlobLoader.LoadAll();
            if (!HYC.Framework.BT.BTManager.Contains(SampleTreeId))
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub][BT] 树 " + SampleTreeId + " 未注册（LoadAll=" + loaded
                    + "）；请先跑 HYC Framework/Samples/BT/创建示例树并导出");
            }
        }

        private void EnsureEntity()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                world = new Unity.Entities.World("HYCSimpleBTWorld");
                Unity.Entities.World.DefaultGameObjectInjectionWorld = world;
            }
            var em = world.EntityManager;
            if (_entity != Unity.Entities.Entity.Null && em.Exists(_entity)) return;

            _entity = em.CreateEntity();
            em.AddComponentData(_entity, new HYC.Framework.BT.RunningBT
            {
                TreeId = SampleTreeId,
                RunState = default,
                TickInterval = _tickInterval,
            });
            em.AddComponentData(_entity, new HYC.Framework.BT.BTLastResult());
        }

        private void DestroyEntity()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (_entity != Unity.Entities.Entity.Null && em.Exists(_entity))
            {
                HYC.Framework.BT.BTManager.ClearNodeStates(_entity);
                em.DestroyEntity(_entity);
            }
            _entity = Unity.Entities.Entity.Null;
        }

        private void Refresh()
        {
            if (View == null) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (_entity == Unity.Entities.Entity.Null || !em.Exists(_entity)) EnsureEntity();

            var tree = HYC.Framework.BT.BTManager.TryGet(SampleTreeId);
            var registered = tree != null;

            if (Binder.Title != null) Binder.Title.text = "行为树 · 敌人 AI（Selector / Sequence / GameCustom）";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "BTBlobLoader.LoadAll（StreamingAssets/BTBlob）→ BTManager.Register → 实体挂 RunningBT → BTInterpreterSystem(A3) 逐帧 Tick";
            }

            var running = em.GetComponentData<HYC.Framework.BT.RunningBT>(_entity);
            var lastResult = em.GetComponentData<HYC.Framework.BT.BTLastResult>(_entity);

            if (Binder.Status != null)
            {
                Binder.Status.text = registered
                    ? "树 #" + SampleTreeId + " 已注册　节点数=" + tree->NodeCount
                      + "　tick=" + (running.TickInterval >= TickPaused ? "已暂停" : running.TickInterval.ToString("0.##") + "s")
                     
                    : "⚠ 树未注册：请先运行菜单 HYC Framework/Samples/BT/创建示例树并导出（导出 StreamingAssets/BTBlob）";
                Binder.Status.color = registered
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : new UnityEngine.Color(0.92f, 0.74f, 0.42f);
            }

            if (registered)
            {
                if (tree->NodeCount != _builtNodeCount) RebuildRows(tree);
                UpdateNodeStates(tree);
            }

            if (Binder.Footer != null)
            {
                Binder.Footer.text = "根结果=" + lastResult.State + "（RunState.Result=" + running.RunState.Result + "）"
                    + "　总执行=" + running.RunState.TotalExecutions + " 次"
                    + "　当前节点=" + running.RunState.CurrentNode
                    + "　状态含义：Running=持续行为（巡逻）、Success=一次动作完成（攻击）、Failed=条件不满足";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "Space 暂停/继续　·　1 慢速(0.5s) / 2 快速(0.1s)　·　R 重置实体　·　A / D 切例子　·　Esc 回总览";
            }
        }

        /// <summary>把树画成缩进列表：类型 +（GameCustom 的）subType + 每节点运行时状态。</summary>
        private void RebuildRows(HYC.Framework.BT.BTRootBlob* tree)
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            _stateLabels.Clear();
            if (Binder.Rows == null) return;

            var count = tree->NodeCount;
            if (count <= 0 || count > 10000)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub][BT] 节点数异常（" + count + "），跳过渲染");
                return;
            }

            // 深度：BFS 从根（Blob 约定 0）展开。必须带 visited：
            // 数据一旦有环/自引用/共享子节点，无 visited 的 BFS 会**死循环**（player 里表现为卡死无日志）。
            var depth = new int[count];
            var visited = new bool[count];
            var queue = new System.Collections.Generic.Queue<int>();
            queue.Enqueue(0);
            visited[0] = true;
            var guard = 0;
            while (queue.Count > 0 && guard++ < count * 8)
            {
                var n = queue.Dequeue();
                var node = tree->Nodes[n];
                for (var c = 0; c < node.ChildCount; c++)
                {
                    var child = tree->ChildNodes[node.ChildStart + c];
                    if (child < 0 || child >= count || visited[child]) continue;
                    visited[child] = true;
                    depth[child] = depth[n] + 1;
                    queue.Enqueue(child);
                }
            }

            AddRow(-1, "#", "节点", "状态", true);
            for (var i = 0; i < count; i++)
            {
                var node = tree->Nodes[i];
                var label = new string(' ', depth[i] * 2) + NodeLabel(tree, i);
                var row = AddRow(i, i.ToString(), label, "", false);
                _stateLabels.Add(row);
            }

            _builtNodeCount = count;
        }

        private static string NodeLabel(HYC.Framework.BT.BTRootBlob* tree, int index)
        {
            var node = tree->Nodes[index];
            var name = node.Type.ToString();
            if (node.Type == HYC.Framework.BT.BTNodeType.GameCustom && node.LongCount > 0)
            {
                var subType = tree->Longs[node.LongStart];
                switch (subType)
                {
                    case 1: name += "(1 IsTargetInRange 条件)"; break;
                    case 2: name += "(2 Attack 动作)"; break;
                    case 3: name += "(3 Patrol 动作·持续 Running)"; break;
                    default: name += "(" + subType + ")"; break;
                }
            }
            return name;
        }

        private void UpdateNodeStates(HYC.Framework.BT.BTRootBlob* tree)
        {
            var em = EntityManager;
            var states = HYC.Framework.BT.BTManager.GetNodeStates(_entity, SampleTreeId, tree->NodeCount);
            for (var i = 0; i < _stateLabels.Count && i < states.Length; i++)
            {
                var label = _stateLabels[i];
                if (label == null) continue;
                var st = states[i].Status;
                label.text = st + (states[i].Iteration > 0 ? " ×" + states[i].Iteration : "");
                label.color = st == HYC.Framework.BT.BTNodeState.Running
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : st == HYC.Framework.BT.BTNodeState.Success
                        ? new UnityEngine.Color(0.55f, 0.72f, 0.95f)
                        : st == HYC.Framework.BT.BTNodeState.Failed
                            ? new UnityEngine.Color(0.92f, 0.60f, 0.55f)
                            : new UnityEngine.Color(0.55f, 0.60f, 0.68f);
            }
        }

        private UnityEngine.UI.Text AddRow(int index, string id, string label, string state, bool isHeader)
        {
            var y = (index + 1) * RowHeight;
            var go = new UnityEngine.GameObject(isHeader ? "Header" : "Row" + index,
                typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(Binder.Rows, false);
            rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rt.pivot = new UnityEngine.Vector2(0f, 1f);
            rt.sizeDelta = new UnityEngine.Vector2(1180f, RowHeight - 4f);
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
            var size = isHeader ? 15 : 17;

            Cell(go.transform, "Id", 10f, 60f, id, size, color);
            Cell(go.transform, "Label", 80f, 720f, label, size, color);
            var stateText = Cell(go.transform, "State", 820f, 300f, state, size,
                isHeader ? head : new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            _rowViews.Add(go);
            return stateText;
        }

        private static UnityEngine.UI.Text Cell(UnityEngine.Transform parent, string name, float x, float w,
            string value, int size, UnityEngine.Color color)
        {
            return HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 4f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
        }

        private void SetTick(float interval)
        {
            // 暂停时不覆盖 _tickInterval，这样「继续」能回到暂停前的频率
            if (interval >= TickPaused) { _paused = true; }
            else { _paused = false; _tickInterval = interval; }
            var applied = _paused ? TickPaused : _tickInterval;
            var em = EntityManager;
            if (_entity == Unity.Entities.Entity.Null || !em.Exists(_entity)) EnsureEntity();
            var rt = em.GetComponentData<HYC.Framework.BT.RunningBT>(_entity);
            rt.TickInterval = applied;
            em.SetComponentData(_entity, rt);
            if (Binder.Pause != null) HYC.Simple.Hub.HyUiKit.SetLabel(Binder.Pause, _paused ? "继续 (Space)" : "暂停 (Space)");
            Refresh();
        }

        private void Restart()
        {
            DestroyEntity();
            EnsureEntity();
            Refresh();
        }

        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) SetTick(_paused ? _tickInterval : TickPaused);
                else if (keyboard.digit1Key.wasPressedThisFrame) SetTick(TickSlow);
                else if (keyboard.digit2Key.wasPressedThisFrame) SetTick(TickFast);
                else if (keyboard.rKey.wasPressedThisFrame) Restart();
            }

            var now = UnityEngine.Time.realtimeSinceStartup;
            if (now < _nextRefresh) return;
            _nextRefresh = now + 0.1f;
            Refresh();
        }

        /// <summary>代码搭窗口（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 24f, 1400f, 44f,
                "行为树 · 敌人 AI", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 74f, 1600f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 106f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 148f, 1240f, 520f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 156f, 1220f, 500f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Reset", 80f, 690f, 170f, 48f, "重置 (R)", Restart);
            var pause = HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Pause", 260f, 690f, 170f, 48f, "暂停 (Space)",
                () => SetTick(_paused ? _tickInterval : TickPaused));
            _ = pause;
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Speed", 440f, 690f, 220f, 48f, "慢速 0.5s (1)",
                () => SetTick(TickSlow));

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 760f, 1700f, 56f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }
    }
}
