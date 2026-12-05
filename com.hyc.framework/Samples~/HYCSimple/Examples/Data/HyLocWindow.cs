// =============================================================================
//  HYCSimple · Examples · 本地化窗口
//
//  一屏看懂「key → 多语言文案」：
//    键 | 中文 | English | 当前语言
//  并在底栏现场演示两个容易忽略的 API：
//    GetText(key, args)   —— {0} 占位符走 string.Format
//    HasKey(key)          —— 查询前先判存在，避免拿回 key 本身当文案
//
//  切语言按钮只在「示例接管了全局表」时可用（见 HyLocExample 的说明）。
// =============================================================================

namespace HYC.Simple.Examples
{
    using Loc = HYC.Framework.Loc.LocalizationManager;

    /// <summary>本地化窗口的绑定。</summary>
    public sealed class HyLocBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button Chinese;
        public UnityEngine.UI.Button English;
        public UnityEngine.UI.Button Refresh;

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
            Chinese = FindButton(root, "Actions/Chinese");
            English = FindButton(root, "Actions/English");
            Refresh = FindButton(root, "Actions/Refresh");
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

    /// <summary>本地化浏览窗口：键 / 中 / 英 / 当前语言对照。</summary>
    public sealed partial class HyLocWindow : HYC.Framework.UI.BaseWindowSystem<HyLocBinder>
    {
        private const float RowHeight = 52f;
        private static readonly string[] Keys = { "ui/start", "ui/welcome", "item/name" };

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();

        private bool _owns;
        private string _languageAtOpen = "cn";

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            _owns = args != null && args.Length > 0 && args[0] is bool && (bool)args[0];
            _languageAtOpen = Loc.SelectedLanguage;
            Build();
            Refresh();
        }

        public override void OnViewClose()
        {
            // 离开时把语言还原成进来时的样子（示例不该给宿主留下切换痕迹）
            if (_owns) Loc.SelectedLanguage = _languageAtOpen;
            base.OnViewClose();
            _rowViews.Clear();
        }

        /// <summary>显示/隐藏（宿主保管窗口）。</summary>
        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private void Refresh()
        {
            if (View == null) return;
            var current = Loc.SelectedLanguage;

            if (Binder.Title != null) Binder.Title.text = "本地化 · 一份 key，多语言文案";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "运行时用 BlobBuilder 造 id/cn.lang/en.lang → LocalizationManager.Reload → GetText/GetTextByLang";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = _owns
                    ? "✅ 示例已接管全局本地化表（切换语言会即时反映到「当前语言」列）"
                    : "⚠ 检测到宿主已有自己的本地化表 → 只读演示，不会改写宿主数据";
                Binder.Status.color = _owns
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : new UnityEngine.Color(0.92f, 0.74f, 0.42f);
            }
            if (Binder.Chinese != null) Binder.Chinese.interactable = _owns;
            if (Binder.English != null) Binder.English.interactable = _owns;

            RebuildRows();

            if (Binder.Footer != null)
            {
                var welcome = Loc.HasKey("ui/welcome")
                    ? Loc.GetText("ui/welcome", "玛拉")
                    : "(缺 key)";
                var missing = Loc.GetText("not/exist");
                Binder.Footer.text = "GetText(\"ui/welcome\", \"玛拉\") = 「" + welcome + "」"
                    + "　　HasKey(\"not/exist\") = " + Loc.HasKey("not/exist")
                    + "　　GetText(\"not/exist\") = 「" + missing + "」";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "点 中文 / English 切语言　·　A / D 切例子　·　Esc 回总览　·　当前语言码：" + current;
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

            // 表头
            CreateRow(-1, "KEY（key 是唯一标识，文案可随便改）", "中文 cn", "English en", "当前语言 " + Loc.SelectedLanguage, true);

            for (var i = 0; i < Keys.Length; i++)
            {
                var key = Keys[i];
                var cn = Loc.GetTextByLang(key, "cn");
                var en = Loc.GetTextByLang(key, "en");
                var cur = Loc.HasKey(key) ? Loc.GetText(key) : "(未找到)";
                CreateRow(i, key, cn, en, cur, false);
            }
        }

        private void CreateRow(int index, string key, string cn, string en, string current, bool isHeader)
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

            Cell(go.transform, "Key", 10f, 320f, key, size, color);
            Cell(go.transform, "Cn", 340f, 300f, cn, size, color);
            Cell(go.transform, "En", 650f, 300f, en, size, color);
            Cell(go.transform, "Current", 960f, 210f, current, size,
                isHeader ? head : new UnityEngine.Color(0.95f, 0.87f, 0.60f));

            _rowViews.Add(go);
        }

        private static void Cell(UnityEngine.Transform parent, string name, float x, float w, string value,
            int size, UnityEngine.Color color)
        {
            var t = HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
            _ = t;
        }

        /// <summary>代码搭窗口（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "本地化 · 一份 key，多语言文案", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1500f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));

            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 118f, 1600f, 28f, "", 17,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 160f, 1240f, 280f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 168f, 1220f, 264f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Chinese", 80f, 462f, 150f, 48f, "中文 (1)",
                () => Switch("cn"));
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/English", 240f, 462f, 150f, 48f, "English (2)",
                () => Switch("en"));
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Refresh", 400f, 462f, 150f, 48f, "刷新 (R)", Refresh);

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 534f, 1650f, 28f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1600f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        private void Switch(string code)
        {
            if (!_owns) return;
            Loc.SelectedLanguage = code;
            Refresh();
        }

        /// <summary>键盘：1 中文、2 English、R 刷新。</summary>
        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) Switch("cn");
            else if (keyboard.digit2Key.wasPressedThisFrame) Switch("en");
            else if (keyboard.rKey.wasPressedThisFrame) Refresh();
        }
    }
}
