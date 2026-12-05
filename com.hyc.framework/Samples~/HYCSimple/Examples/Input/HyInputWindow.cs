// =============================================================================
//  HYCSimple · Examples · 输入组件化窗口
//
//  实时显示「A0 写进组件」的输入快照：数值 + 边沿（justPressed / justReleased）。
//  这里在 OnViewUpdate 读，等于站在更新阶梯的最后一层（B9 之后），所以看到的是本帧最新值。
//
//  ⚠️ 若场景里没有玩家实体（正常情况由 SampleInputPlayerSpawner 在 A0 建），
//     窗口会自己补建一个并注册一份**独占的** InputActionAsset 实例 —— 共享同一实例会让
//     边沿（justPressed）跨玩家串味，这是样例 AI-NOTES 里点名的坑。
// =============================================================================

namespace HYC.Simple.Examples
{
    using UiInput = HYC.Simple.Input.UI.UIInputComponent;
    using SenseInput = HYC.Simple.Input.Sense.SenseInputComponent;

    /// <summary>输入窗口的绑定。</summary>
    public sealed class HyInputBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;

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
        }

        private static UnityEngine.GameObject Find(UnityEngine.GameObject root, string path)
        {
            var t = root.transform.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static UnityEngine.UI.Text FindText(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Text>();
    }

    /// <summary>输入快照窗口：每 100ms 刷新一次组件值。</summary>
    public sealed partial class HyInputWindow : HYC.Framework.UI.BaseWindowSystem<HyInputBinder>
    {
        private const float RowHeight = 54f;

        // 行定义：通道 · 控件 · 取值器（从组件里取一个可读字符串）· 边沿器
        private sealed class Row
        {
            public string Channel;
            public string Control;
            public System.Func<UiInput, SenseInput, string> Value;
            public System.Func<UiInput, SenseInput, string> Edge;
        }

        private static readonly Row[] Layout =
        {
            new Row
            {
                Channel = "UI", Control = "Submit（Enter / 手柄南）",
                Value = (u, s) => u.Submit.value.ToString("0.##"),
                Edge = (u, s) => EdgeOf(u.Submit.justPressed, u.Submit.justReleased),
            },
            new Row
            {
                Channel = "UI", Control = "NavMove（W / ↑ / 左摇杆）",
                Value = (u, s) => u.NavMove.value.x.ToString("0.##") + " , " + u.NavMove.value.y.ToString("0.##")
                                  + "  |m|=" + u.NavMove.magnitude.ToString("0.##"),
                Edge = (u, s) => EdgeOf(u.NavMove.justPressed, u.NavMove.justReleased),
            },
            new Row
            {
                Channel = "UI", Control = "Scroll（鼠标滚轮 y）",
                Value = (u, s) => u.Scroll.value.ToString("0.##"),
                Edge = (u, s) => EdgeOf(u.Scroll.justPressed, u.Scroll.justReleased),
            },
            new Row
            {
                Channel = "Sense", Control = "Look（鼠标 delta / 右摇杆）",
                Value = (u, s) => s.Look.value.x.ToString("0.##") + " , " + s.Look.value.y.ToString("0.##"),
                Edge = (u, s) => EdgeOf(s.Look.justPressed, s.Look.justReleased),
            },
            new Row
            {
                Channel = "Sense", Control = "Fire（Space / 手柄西）",
                Value = (u, s) => s.Fire.value.ToString("0.##"),
                Edge = (u, s) => EdgeOf(s.Fire.justPressed, s.Fire.justReleased),
            },
        };

        private readonly System.Collections.Generic.List<UnityEngine.UI.Text> _valueLabels =
            new System.Collections.Generic.List<UnityEngine.UI.Text>();
        private readonly System.Collections.Generic.List<UnityEngine.UI.Text> _edgeLabels =
            new System.Collections.Generic.List<UnityEngine.UI.Text>();

        private Unity.Entities.Entity _player = Unity.Entities.Entity.Null;
        private bool _selfSpawned;
        private float _nextRefresh;

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            EnsurePlayer();
            Refresh();
        }

        /// <summary>显示/隐藏（宿主保管窗口）。</summary>
        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private static string EdgeOf(bool justPressed, bool justReleased)
        {
            if (justPressed) return "↓ 按下";
            if (justReleased) return "↑ 抬起";
            return "—";
        }

        /// <summary>拿一个挂了 UI/Sense 组件的玩家实体；没有就补建一个并注册独占资产实例。</summary>
        private void EnsurePlayer()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                world = new Unity.Entities.World("HYCSimpleInputWorld");
                Unity.Entities.World.DefaultGameObjectInjectionWorld = world;
            }
            var em = world.EntityManager;

            if (_player != Unity.Entities.Entity.Null && em.Exists(_player)) return;

            var query = GetEntityQuery(typeof(UiInput), typeof(SenseInput));
            var found = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            try
            {
                if (found.Length > 0)
                {
                    _player = found[0];
                    _selfSpawned = false;
                    return;
                }
            }
            finally
            {
                found.Dispose();
            }

            // 兜底：样例的 A0 生成器没跑（例如换了 World）时自己补一个
            _player = em.CreateEntity();
            UiInput.AddTo(em, _player);
            SenseInput.AddTo(em, _player);
            var asset = UnityEngine.Object.Instantiate(HYC.Simple.Input.SampleInputAssetBuilder.Build());
            HYC.Framework.Input.InputPlayerRegistry.Register(_player, asset);
            _selfSpawned = true;
            UnityEngine.Debug.LogWarning("[HYC-Hub][Input] 未找到示例玩家实体，窗口已自行补建并注册独占资产实例");
        }

        private void Refresh()
        {
            if (View == null) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;

            if (_player == Unity.Entities.Entity.Null || !em.Exists(_player))
            {
                EnsurePlayer();
                return;
            }

            var ui = em.GetComponentData<UiInput>(_player);
            var sense = em.GetComponentData<SenseInput>(_player);

            for (var i = 0; i < Layout.Length && i < _valueLabels.Count; i++)
            {
                if (_valueLabels[i] != null) _valueLabels[i].text = Layout[i].Value(ui, sense);
                if (_edgeLabels[i] != null) _edgeLabels[i].text = Layout[i].Edge(ui, sense);
            }

            if (Binder.Title != null) Binder.Title.text = "输入组件化 · A0 写组件，B9 之后读";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "InputActionAsset（UI / Sense 两个 map）→ InputPlayerRegistry → InputComponentDriverSystem(A0) → IComponentData → 本窗口读取";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "玩家实体 e=" + _player.Index + (_selfSpawned ? "（窗口兜底创建）" : "（由 SampleInputPlayerSpawner 在 A0 创建）")
                    + "　世界=" + world.Name + "　组件：UIInputComponent + SenseInputComponent";
            }
            if (Binder.Footer != null)
            {
                Binder.Footer.text = "为什么不是每帧 Query 按键：输入由 A0 统一写进组件，玩法/UI 只读组件 —— "
                    + "同一份输入被多个系统消费时不会出现「谁先读谁拿到中间态」；每个玩家一份资产实例，边沿不会跨玩家串味。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "试试 Enter / WASD / 滚轮 / 移动鼠标 / Space（按钮值 + 边沿会实时变化）　·　A / D 切例子　·　Esc 回总览";
            }
        }

        /// <summary>每 100ms 刷新（60fps 下每帧刷会白烧 CPU，且人眼也看不出差别）。</summary>
        public override void OnViewUpdate()
        {
            var now = UnityEngine.Time.realtimeSinceStartup;
            if (now < _nextRefresh) return;
            _nextRefresh = now + 0.1f;
            Refresh();
        }

        /// <summary>代码搭窗口（零 prefab，行只建一次，之后只改文本）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            _valueLabels.Clear();
            _edgeLabels.Clear();

            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "输入组件化 · A0 写组件，B9 之后读", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1500f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));

            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 118f, 1650f, 28f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 160f, 1240f, 380f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 168f, 1220f, 360f);

            // 表头
            AddRow(-1, "通道", "控件（绑定）", "数值", "边沿", true);
            for (var i = 0; i < Layout.Length; i++)
            {
                AddRow(i, Layout[i].Channel, Layout[i].Control, "", "", false);
            }

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 566f, 1700f, 60f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        private void AddRow(int index, string channel, string control, string value, string edge, bool isHeader)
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

            Cell(go.transform, "Channel", 10f, 120f, channel, size, head);
            Cell(go.transform, "Control", 140f, 520f, control, size, color);
            var valueText = Cell(go.transform, "Value", 680f, 300f, value, size,
                isHeader ? head : new UnityEngine.Color(0.95f, 0.87f, 0.60f));
            var edgeText = Cell(go.transform, "Edge", 990f, 180f, edge, size,
                isHeader ? head : new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            if (!isHeader)
            {
                _valueLabels.Add(valueText);
                _edgeLabels.Add(edgeText);
            }
        }

        private static UnityEngine.UI.Text Cell(UnityEngine.Transform parent, string name, float x, float w,
            string value, int size, UnityEngine.Color color)
        {
            return HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
        }
    }
}
