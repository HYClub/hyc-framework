// =============================================================================
//  HYCSimple · Examples · 红点树窗口
//
//  表格列：节点 | 聚合（亮/数字） | 自有值 | 子节点数
//  操作：给叶子「邮件」计数 +1、「任务」打亮、「成就」清空，观察**父节点自动聚合**。
//
//  ⚠️ 红点只有 int 键；`Clear()` 不会退订事件（源码注释明确），所以本窗口在 OnViewClose 里自己退订。
// =============================================================================

namespace HYC.Simple.Examples.RedDot
{
    /// <summary>红点窗口的绑定。</summary>
    public sealed class HyRedDotBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button Mail;
        public UnityEngine.UI.Button Quest;
        public UnityEngine.UI.Button ConsumeMail;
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
            Mail = FindButton(root, "Actions/Mail");
            Quest = FindButton(root, "Actions/Quest");
            ConsumeMail = FindButton(root, "Actions/ConsumeMail");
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

    /// <summary>红点树窗口。</summary>
    public sealed partial class HyRedDotWindow : HYC.Framework.UI.BaseWindowSystem<HyRedDotBinder>
    {
        private const float RowHeight = 56f;

        private static readonly int RootId = 1000;
        private static readonly int MailId = 1001;
        private static readonly int QuestId = 1002;
        private static readonly int AchievementId = 1003;

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();
        private readonly System.Collections.Generic.List<UnityEngine.UI.Text> _aggregateLabels =
            new System.Collections.Generic.List<UnityEngine.UI.Text>();
        private readonly System.Collections.Generic.List<UnityEngine.UI.Text> _ownLabels =
            new System.Collections.Generic.List<UnityEngine.UI.Text>();

        private int _mailCount;
        private string _lastEvent = "—";
        private bool _subscribed;

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            RegisterTree();
            Refresh();
        }

        public override void OnViewClose()
        {
            if (_subscribed)
            {
                HYC.Framework.RedDot.RedDotManager.OnChanged -= OnRedDotChanged;
                _subscribed = false;
            }
            base.OnViewClose();
            _rowViews.Clear();
            _aggregateLabels.Clear();
            _ownLabels.Clear();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private static HYC.Framework.RedDot.RedDotKey Key(int id) => new HYC.Framework.RedDot.RedDotKey(id);

        private void OnRedDotChanged(HYC.Framework.RedDot.RedDotKey key)
        {
            _lastEvent = "OnChanged: #" + key.Id + "（" + HYC.Framework.RedDot.RedDotManager.GetDisplayName(key.Id) + "）";
        }

        /// <summary>注册一棵三层小树（父先子后）。重复注册是幂等的（会更新父/名/模式）。</summary>
        private void RegisterTree()
        {
            HYC.Framework.RedDot.RedDotManager.Register(Key(RootId), default, "系统通知", HYC.Framework.RedDot.RedDotMode.Count);
            HYC.Framework.RedDot.RedDotManager.Register(Key(MailId), Key(RootId), "邮件", HYC.Framework.RedDot.RedDotMode.Count);
            HYC.Framework.RedDot.RedDotManager.Register(Key(QuestId), Key(RootId), "任务", HYC.Framework.RedDot.RedDotMode.Bool);
            HYC.Framework.RedDot.RedDotManager.Register(Key(AchievementId), Key(RootId), "成就", HYC.Framework.RedDot.RedDotMode.Bool);

            if (!_subscribed)
            {
                HYC.Framework.RedDot.RedDotManager.OnChanged += OnRedDotChanged;
                _subscribed = true;
            }
        }

        private void Refresh()
        {
            if (View == null) return;

            if (Binder.Title != null) Binder.Title.text = "红点树 · 叶子打标，父级自动聚合";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "RedDotManager.Register（父先子后）→ Mark / SetCount（只写自身）→ 父链自动重算 → IsActive / GetCount（聚合）→ OnChanged";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "已注册节点=" + HYC.Framework.RedDot.RedDotManager.Count
                    + "　聚合版本 Version=" + HYC.Framework.RedDot.RedDotManager.Version
                    + "　最近事件：" + _lastEvent;
            }

            RebuildRows();

            if (Binder.Footer != null)
            {
                Binder.Footer.text = "聚合语义：IsActive = 自身亮或任一子亮；GetCount = 自身计数 + 全部子树之和。"
                    + "「消耗」只清本节点自身（Consume），「清子树」用 ConsumeWithChildren——两者不同，别混用。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "1 邮件+1　·　2 任务打亮　·　3 清空邮件　·　R 清整棵子树　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void RebuildRows()
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            _aggregateLabels.Clear();
            _ownLabels.Clear();
            if (Binder.Rows == null) return;

            AddRow(-1, "#", "节点", "聚合（亮 / 数字）", "自有值", "子节点数", true);
            var ids = new[] { RootId, MailId, QuestId, AchievementId };
            for (var i = 0; i < ids.Length; i++)
            {
                var id = ids[i];
                var agg = HYC.Framework.RedDot.RedDotManager.GetCount(Key(id));
                var active = HYC.Framework.RedDot.RedDotManager.IsActive(Key(id));
                var own = HYC.Framework.RedDot.RedDotManager.GetOwnFlag(Key(id))
                    ? "亮" : HYC.Framework.RedDot.RedDotManager.GetOwnCount(Key(id)).ToString();
                var children = HYC.Framework.RedDot.RedDotManager.GetChildCount(Key(id));
                var name = HYC.Framework.RedDot.RedDotManager.GetDisplayName(id) ?? "?";
                AddRow(i, id.ToString(), name, (active ? "● " : "○ ") + agg, own, children.ToString(), false);
            }
        }

        private void AddRow(int index, string id, string name, string aggregate, string own, string children, bool isHeader)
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

            Cell(go.transform, "Id", 10f, 60f, id, size, color);
            Cell(go.transform, "Name", 80f, 220f, name, size, color);
            var agg = Cell(go.transform, "Agg", 310f, 260f, aggregate, size,
                isHeader ? head : new UnityEngine.Color(0.95f, 0.87f, 0.60f));
            var ownText = Cell(go.transform, "Own", 590f, 200f, own, size, color);
            Cell(go.transform, "Children", 810f, 180f, children, size, color);

            if (!isHeader)
            {
                _aggregateLabels.Add(agg);
                _ownLabels.Add(ownText);
            }
            _rowViews.Add(go);
        }

        private static UnityEngine.UI.Text Cell(UnityEngine.Transform parent, string name, float x, float w,
            string value, int size, UnityEngine.Color color)
        {
            return HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
        }

        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "红点树 · 叶子打标，父级自动聚合", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1600f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 118f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 158f, 1240f, 320f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 166f, 1220f, 300f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Mail", 80f, 500f, 180f, 48f, "邮件 +1 (1)", () =>
            {
                _mailCount += 1;
                HYC.Framework.RedDot.RedDotManager.SetCount(Key(MailId), _mailCount);
                _lastEvent = "邮件 SetCount(" + _mailCount + ")";
                Refresh();
            });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Quest", 270f, 500f, 180f, 48f, "任务打亮 (2)", () =>
            {
                HYC.Framework.RedDot.RedDotManager.Mark(Key(QuestId), true);
                _lastEvent = "任务 Mark(true)";
                Refresh();
            });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/ConsumeMail", 460f, 500f, 180f, 48f, "清空邮件 (3)", () =>
            {
                _mailCount = 0;
                HYC.Framework.RedDot.RedDotManager.Consume(Key(MailId));
                _lastEvent = "邮件 Consume（只清自身）";
                Refresh();
            });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Reset", 650f, 500f, 200f, 48f, "清整棵子树 (R)", () =>
            {
                _mailCount = 0;
                HYC.Framework.RedDot.RedDotManager.ConsumeWithChildren(Key(RootId));
                HYC.Framework.RedDot.RedDotManager.Mark(Key(QuestId), false);
                HYC.Framework.RedDot.RedDotManager.Mark(Key(AchievementId), false);
                _lastEvent = "根节点 ConsumeWithChildren";
                Refresh();
            });

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 574f, 1700f, 80f, "", 15,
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
                _mailCount += 1;
                HYC.Framework.RedDot.RedDotManager.SetCount(Key(MailId), _mailCount);
                _lastEvent = "邮件 SetCount(" + _mailCount + ")";
                Refresh();
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                HYC.Framework.RedDot.RedDotManager.Mark(Key(QuestId), true);
                _lastEvent = "任务 Mark(true)";
                Refresh();
            }
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                _mailCount = 0;
                HYC.Framework.RedDot.RedDotManager.Consume(Key(MailId));
                _lastEvent = "邮件 Consume";
                Refresh();
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                _mailCount = 0;
                HYC.Framework.RedDot.RedDotManager.ConsumeWithChildren(Key(RootId));
                _lastEvent = "根节点 ConsumeWithChildren";
                Refresh();
            }
        }
    }
}