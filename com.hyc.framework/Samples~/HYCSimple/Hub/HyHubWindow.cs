// =============================================================================
//  HYCSimple · Hub · 总览窗口（用 HYC 自己的 ECS UI 做）
//
//  这不是「测试工程自娱自乐的浏览器」，而是框架 UI 能力的一个正式样例：
//    · 窗口是 System（HyHubWindow : BaseWindowSystem<HyHubBinder>）
//    · 结构走 IComponentBinder（按子物体路径绑定，和生成器产物同形）
//    · 以 Embedded 方式挂在常驻宿主下（HyExampleNavHost），零 prefab / 零 Addressables
//    · 键盘导航在 OnViewUpdate 里读键，鼠标走 EventSystem（框架引导会保证模块正确）
//
//  交互：点条目=选中，双击/Enter/「打开」按钮=进入例子；A·D 直接切上一个/下一个例子。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>总览窗口的绑定（路径固定，不需要 UI Binder 生成器）。</summary>
    public sealed class HyHubBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Intro;
        public UnityEngine.UI.Text Route;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.Transform List;
        public UnityEngine.UI.Text Page;
        public UnityEngine.UI.Button PrevPage;
        public UnityEngine.UI.Button NextPage;
        public UnityEngine.UI.Text DetailTitle;
        public UnityEngine.UI.Text DetailCategory;
        public UnityEngine.UI.Text DetailTags;
        public UnityEngine.UI.Text DetailSummary;
        public UnityEngine.UI.Text DetailLimits;
        public UnityEngine.UI.Button Open;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Intro = FindText(root, "Header/Intro");
            Route = FindText(root, "Header/Route");
            Hint = FindText(root, "Hint");
            var list = Find(root, "ListPanel/List");
            List = list != null ? list.transform : null;
            Page = FindText(root, "ListPanel/Page");
            PrevPage = FindButton(root, "ListPanel/PrevPage");
            NextPage = FindButton(root, "ListPanel/NextPage");
            DetailTitle = FindText(root, "DetailPanel/DetailTitle");
            DetailCategory = FindText(root, "DetailPanel/DetailCategory");
            DetailTags = FindText(root, "DetailPanel/DetailTags");
            DetailSummary = FindText(root, "DetailPanel/DetailSummary");
            DetailLimits = FindText(root, "DetailPanel/DetailLimits");
            Open = FindButton(root, "DetailPanel/Open");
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

    /// <summary>例子总览窗口。</summary>
    public sealed partial class HyHubWindow : HYC.Framework.UI.BaseWindowSystem<HyHubBinder>
    {
        private const int PageSize = 8;

        private int _selected;

        /// <summary>当前选中下标（自检用：真实鼠标点击后应变化）。</summary>
        public int SelectedIndex => _selected;
        private int _page;
        private float _lastClickTime;
        private int _lastClickIndex = -1;
        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _items =
            new System.Collections.Generic.List<UnityEngine.GameObject>();

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            Refresh();
        }

        public override void OnViewClose()
        {
            base.OnViewClose();
            _items.Clear();
        }

        /// <summary>重建列表与详情（目录变化 / 回到 Hub / 切页时调用）。</summary>
        public void Refresh()
        {
            if (View == null) return;
            var catalog = HyExampleRouter.Catalog;
            var count = HyExampleRouter.Count;

            if (Binder.Title != null) Binder.Title.text = "HYC 框架 · 例子总览";
            if (Binder.Intro != null) Binder.Intro.text = catalog.intro;
            if (Binder.Route != null) Binder.Route.text = string.IsNullOrEmpty(catalog.route) ? "" : "建议路线：" + catalog.route;
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "↑↓ / W S 选择　·　Enter 打开　·　鼠标：点一次选中、再点一次进入　·　A D 上一个 / 下一个例子";
            }

            if (count == 0)
            {
                if (Binder.Page != null) Binder.Page.text = "目录为空";
                return;
            }

            if (_selected >= count) _selected = count - 1;
            if (_selected < 0) _selected = 0;
            _page = _selected / PageSize;

            RebuildList(catalog, count);
            UpdatePageLabel(count);
            UpdateDetail(catalog);
        }

        private void RebuildList(HyExampleCatalog catalog, int count)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null) UnityEngine.Object.Destroy(_items[i]);
            }
            _items.Clear();
            if (Binder.List == null) return;

            var first = _page * PageSize;
            var last = System.Math.Min(first + PageSize, count);
            for (var i = first; i < last; i++)
            {
                var entry = catalog.examples[i];
                if (entry == null) continue;
                var index = i;
                var row = (last - first) <= 0 ? 0 : i - first;
                var y = row * 84f;
                var button = HyUiKit.Button(Binder.List, "Item" + i, 0f, y, 720f, 76f,
                    (i + 1) + "   " + entry.title,
                    () => OnItemClicked(index),
                    i == _selected
                        ? new UnityEngine.Color(0.16f, 0.30f, 0.42f, 0.98f)
                        : new UnityEngine.Color(0.11f, 0.13f, 0.17f, 0.96f));

                var label = HyUiKit.ButtonLabel(button);
                if (label != null)
                {
                    label.alignment = UnityEngine.TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new UnityEngine.Vector2(20f, 0f);
                    label.rectTransform.offsetMax = new UnityEngine.Vector2(-12f, 0f);
                }

                HyUiKit.Text(button.transform, "Cat", 0f, 0f, 0f, 0f, entry.category, 14,
                    new UnityEngine.Color(0.55f, 0.72f, 0.95f), UnityEngine.TextAnchor.MiddleRight);
                var cat = button.transform.Find("Cat");
                if (cat != null)
                {
                    var rt = cat.GetComponent<UnityEngine.RectTransform>();
                    rt.anchorMin = new UnityEngine.Vector2(1f, 0f);
                    rt.anchorMax = new UnityEngine.Vector2(1f, 1f);
                    rt.pivot = new UnityEngine.Vector2(1f, 0.5f);
                    rt.sizeDelta = new UnityEngine.Vector2(180f, 0f);
                    rt.anchoredPosition = new UnityEngine.Vector2(-18f, 0f);
                }
                _items.Add(button.gameObject);
            }
        }

        private void UpdatePageLabel(int count)
        {
            if (Binder.Page != null)
            {
                var pages = (count + PageSize - 1) / PageSize;
                Binder.Page.text = "第 " + (_page + 1) + " / " + pages + " 页　（共 " + count + " 个例子）";
            }
            var hasPrev = _page > 0;
            var hasNext = (_page + 1) * PageSize < count;
            if (Binder.PrevPage != null) Binder.PrevPage.interactable = hasPrev;
            if (Binder.NextPage != null) Binder.NextPage.interactable = hasNext;
        }

        private void UpdateDetail(HyExampleCatalog catalog)
        {
            var entry = catalog.examples != null && _selected >= 0 && _selected < catalog.examples.Length
                ? catalog.examples[_selected]
                : null;
            if (entry == null) return;

            if (Binder.DetailTitle != null) Binder.DetailTitle.text = entry.title;
            if (Binder.DetailCategory != null) Binder.DetailCategory.text = "分类：" + entry.category;
            if (Binder.DetailTags != null)
            {
                Binder.DetailTags.text = entry.tags != null && entry.tags.Length > 0
                    ? "标签：" + string.Join(" · ", entry.tags)
                    : "";
            }
            if (Binder.DetailSummary != null) Binder.DetailSummary.text = entry.summary;
            if (Binder.DetailLimits != null)
            {
                Binder.DetailLimits.text = string.IsNullOrEmpty(entry.limits) ? "" : "⚠ " + entry.limits;
            }
            if (Binder.Open != null)
            {
                HyUiKit.SetLabel(Binder.Open, "▶ 打开这个例子（Enter）");
            }
        }

        private void OnItemClicked(int index)
        {
            var now = UnityEngine.Time.unscaledTime;

            // 交互约定（踩过的坑）：**单击已选中的条目 = 打开**。
            // 之前只做「双击打开」，窗口 0.35s，用户点两下很容易被判成两次单击 ⇒ 看起来"点了没反应"。
            // 现在：第一次点选中，再点一次（或 Enter / 打开按钮）就进；双击仍然有效。
            var alreadySelected = _selected == index;
            var isDouble = _lastClickIndex == index && now - _lastClickTime < 0.35f;

            _selected = index;
            _lastClickIndex = index;
            _lastClickTime = now;
            Refresh();

            if (alreadySelected || isDouble) HyExampleRouter.OpenIndex(index);
        }

        /// <summary>键盘：↑↓ 选择、Enter 打开、A/D 切例子、PageUp/PageDown 翻页。</summary>
        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            var count = HyExampleRouter.Count;
            if (count == 0) return;

            if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            {
                Select(_selected + 1);
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            {
                Select(_selected - 1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                HyExampleRouter.OpenIndex(_selected);
            }
            else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                HyExampleRouter.Next();
            }
            else if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                HyExampleRouter.Prev();
            }
            else if (keyboard.pageDownKey.wasPressedThisFrame)
            {
                Select(_selected + PageSize);
            }
            else if (keyboard.pageUpKey.wasPressedThisFrame)
            {
                Select(_selected - PageSize);
            }
        }

        private void Select(int index)
        {
            var count = HyExampleRouter.Count;
            if (count == 0) return;
            _selected = ((index % count) + count) % count;
            Refresh();
        }

        /// <summary>代码搭总览界面（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HyUiKit.Backdrop(root, 0.98f);

            // —— 顶部 ——
            HyUiKit.Text(root, "Header/Title", 60f, 24f, 1200f, 48f, "HYC 框架 · 例子总览", 34,
                new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HyUiKit.Text(root, "Header/Intro", 62f, 78f, 1500f, 26f, "", 17,
                new UnityEngine.Color(0.62f, 0.68f, 0.76f));
            HyUiKit.Text(root, "Header/Route", 62f, 106f, 1500f, 24f, "", 15,
                new UnityEngine.Color(0.48f, 0.62f, 0.78f));

            // —— 左：列表 ——
            HyUiKit.Panel(root, "ListPanel/Bg", 60f, 150f, 760f, 860f,
                new UnityEngine.Color(0.06f, 0.07f, 0.09f, 0.92f));
            HyUiKit.Rect(root, "ListPanel/List", 80f, 170f, 720f, 700f);
            HyUiKit.Text(root, "ListPanel/Page", 80f, 890f, 520f, 28f, "", 16,
                new UnityEngine.Color(0.55f, 0.60f, 0.68f));
            HyUiKit.Button(root, "ListPanel/PrevPage", 620f, 884f, 80f, 40f, "◀", () =>
            {
                _page = System.Math.Max(0, _page - 1);
                _selected = _page * PageSize;
                Refresh();
            });
            HyUiKit.Button(root, "ListPanel/NextPage", 710f, 884f, 80f, 40f, "▶", () =>
            {
                _page += 1;
                _selected = System.Math.Min(HyExampleRouter.Count - 1, _page * PageSize);
                Refresh();
            });

            // —— 右：详情 ——
            HyUiKit.Panel(root, "DetailPanel/Bg", 850f, 150f, 1010f, 860f,
                new UnityEngine.Color(0.06f, 0.07f, 0.09f, 0.92f));
            HyUiKit.Text(root, "DetailPanel/DetailTitle", 880f, 176f, 950f, 44f, "", 30,
                new UnityEngine.Color(0.93f, 0.95f, 0.98f));
            HyUiKit.Text(root, "DetailPanel/DetailCategory", 882f, 226f, 460f, 26f, "", 16,
                new UnityEngine.Color(0.55f, 0.72f, 0.95f));
            HyUiKit.Text(root, "DetailPanel/DetailTags", 882f, 256f, 940f, 24f, "", 15,
                new UnityEngine.Color(0.60f, 0.66f, 0.74f));
            HyUiKit.Text(root, "DetailPanel/DetailSummary", 882f, 300f, 940f, 220f, "", 19,
                new UnityEngine.Color(0.80f, 0.84f, 0.90f), UnityEngine.TextAnchor.UpperLeft);
            HyUiKit.Text(root, "DetailPanel/DetailLimits", 882f, 540f, 940f, 200f, "", 17,
                new UnityEngine.Color(0.92f, 0.74f, 0.42f), UnityEngine.TextAnchor.UpperLeft);
            var open = HyUiKit.Button(root, "DetailPanel/Open", 882f, 900f, 420f, 64f,
                "▶ 打开这个例子（Enter）", () => HyExampleRouter.OpenIndex(_selected),
                new UnityEngine.Color(0.15f, 0.34f, 0.26f, 0.98f));
            _ = open;

            // —— 底部提示 ——
            HyUiKit.Text(root, "Hint", 60f, 1030f, 1500f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }
    }
}
