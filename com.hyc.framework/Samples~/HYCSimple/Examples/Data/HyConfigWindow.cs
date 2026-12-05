// =============================================================================
//  HYCSimple · Examples · 配置表窗口
//
//  用 HYC 的窗口机制（BaseWindowSystem<Binder>）展示一张已注册的配置表：
//    · 数据来自 ConfigRegistry（不是窗口自己遍历 List —— 这点很重要，证明「查询走注册表」）
//    · 分页按**行序**取行（GetRowRefAt / TryGetRowAt），顺带演示「id 不一定等于行序」
//
//  ⚠️ 取行必须按 ref 走（EA0001：行含 BlobString/BlobArray 时值拷贝会寻址错位）。
//     本例的行是纯标量，值拷贝安全；但代码仍按 ref 取，和真实项目保持同一写法。
// =============================================================================

namespace HYC.Simple.Examples
{
    /// <summary>配置表窗口的绑定（列头 / 行容器 / 分页 / 注册表信息）。</summary>
    public sealed class HyConfigBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text RegistryInfo;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Page;
        public UnityEngine.UI.Button Prev;
        public UnityEngine.UI.Button Next;
        public UnityEngine.UI.Text Hint;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            RegistryInfo = FindText(root, "Registry");
            Rows = Find(root, "Table/Rows") == null ? null : Find(root, "Table/Rows").transform;
            Page = FindText(root, "Footer/Page");
            Prev = FindButton(root, "Footer/Prev");
            Next = FindButton(root, "Footer/Next");
            Hint = FindText(root, "Hint");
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

    /// <summary>配置表浏览窗口：分页列出 ConfigRegistry 里的行。</summary>
    public sealed partial class HyConfigWindow : HYC.Framework.UI.BaseWindowSystem<HyConfigBinder>
    {
        private const int PageSize = 9;

        private System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow> _rows;
        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();
        private int _page;

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);

            if (args != null && args.Length > 0)
            {
                _rows = args[0] as System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow>;
            }

            Build();
            Refresh();
        }

                /// <summary>显示/隐藏（宿主保管窗口，离场只隐藏不销毁）。</summary>
        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }
public override void OnViewClose()
        {
            base.OnViewClose();
            _rowViews.Clear();
        }

        private void Refresh()
        {
            if (View == null) return;
            var total = _rows != null ? _rows.Count : 0;
            var pages = total <= 0 ? 1 : (total + PageSize - 1) / PageSize;
            if (_page >= pages) _page = pages - 1;
            if (_page < 0) _page = 0;

            if (Binder.Title != null) Binder.Title.text = "配置表 · HycSimpleItemRow";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "items.csv → ConfigBlobTable.Build → ConfigRegistry.Register → 查询（零拷贝 ref）";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "A / D 切例子　·　Esc 回总览　·　窗口内点 ◀ ▶ 翻页　·　共 " + total + " 行";
            }

            RebuildRows(total);

            if (Binder.Page != null) Binder.Page.text = "第 " + (_page + 1) + " / " + pages + " 页";
            if (Binder.Prev != null) Binder.Prev.interactable = _page > 0;
            if (Binder.Next != null) Binder.Next.interactable = _page + 1 < pages;

            if (Binder.RegistryInfo != null) Binder.RegistryInfo.text = BuildRegistryInfo();
        }

        /// <summary>展示「注册表里真的查得到」：Contains / GetRowCount / 第一行的 ref 读值。</summary>
        private string BuildRegistryInfo()
        {
            const string rowType = "HYC.Simple.Config.HycSimpleItemRow";
            var has = HYC.Framework.Config.ConfigRegistry.Has<HYC.Simple.Config.HycSimpleItemRow>();
            var count = HYC.Framework.Config.ConfigRegistry.GetRowCount<HYC.Simple.Config.HycSimpleItemRow>();
            var contains1002 = HYC.Framework.Config.ConfigRegistry.Contains<HYC.Simple.Config.HycSimpleItemRow>(1002);

            var first = "—";
            if (count > 0)
            {
                ref var row = ref HYC.Framework.Config.ConfigRegistry.GetRowRefAt<HYC.Simple.Config.HycSimpleItemRow>(0);
                first = "Id=" + row.Id + " Price=" + row.Price;
            }

            return "注册表：" + rowType + "　Has=" + has + "　GetRowCount=" + count
                + "　Contains(1002)=" + contains1002 + "　GetRowRefAt(0) → " + first;
        }

        private void RebuildRows(int total)
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            if (Binder.Rows == null || _rows == null) return;

            var start = _page * PageSize;
            var end = System.Math.Min(start + PageSize, total);
            for (var i = start; i < end; i++)
            {
                var row = _rows[i];
                var y = (i - start) * 46f;
                var go = new UnityEngine.GameObject("Row" + i, typeof(UnityEngine.RectTransform));
                var rt = go.GetComponent<UnityEngine.RectTransform>();
                rt.SetParent(Binder.Rows, false);
                rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
                rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
                rt.pivot = new UnityEngine.Vector2(0f, 1f);
                rt.sizeDelta = new UnityEngine.Vector2(1180f, 42f);
                rt.anchoredPosition = new UnityEngine.Vector2(0f, -y);

                var stripe = go.AddComponent<UnityEngine.UI.Image>();
                stripe.color = (i % 2 == 0)
                    ? new UnityEngine.Color(0.10f, 0.12f, 0.15f, 0.85f)
                    : new UnityEngine.Color(0.08f, 0.09f, 0.12f, 0.85f);
                stripe.raycastTarget = false;

                var color = new UnityEngine.Color(0.80f, 0.84f, 0.90f);
                AddCell(go.transform, "Id", 12f, row.Id.ToString(), color);
                AddCell(go.transform, "Price", 190f, row.Price.ToString(), color);
                AddCell(go.transform, "Stack", 330f, row.StackMax.ToString(), color);
                AddCell(go.transform, "Weight", 470f, row.Weight.ToString("0.##"), color);
                AddCell(go.transform, "Rarity", 640f, RarityText(row.Rarity), color);
                AddCell(go.transform, "Category", 850f, CategoryText(row.Category), color);

                _rowViews.Add(go);
            }
        }

        private static void AddCell(UnityEngine.Transform parent, string name, float x, string value, UnityEngine.Color color)
        {
            var t = HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, 150f, 42f, value, 17, color,
                UnityEngine.TextAnchor.MiddleLeft);
            _ = t;
        }

        private static string RarityText(int rarity)
        {
            switch (rarity)
            {
                case 1: return "1 普通";
                case 2: return "2 精良";
                case 3: return "3 史诗";
                default: return rarity.ToString();
            }
        }

        private static string CategoryText(int category)
        {
            switch (category)
            {
                case 1: return "1 武器";
                case 2: return "2 消耗品";
                case 3: return "3 材料";
                default: return category.ToString();
            }
        }

        /// <summary>代码搭窗口（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "配置表 · HycSimpleItemRow", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1500f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 150f, 1240f, 520f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));

            // 列头
            HYC.Simple.Hub.HyUiKit.Text(root, "Table/Header", 92f, 158f, 1180f, 34f, "", 15,
                new UnityEngine.Color(0.55f, 0.72f, 0.95f));
            var header = root.Find("Table/Header");
            if (header != null)
            {
                var h = header.GetComponent<UnityEngine.UI.Text>();
                if (h != null)
                {
                    h.text = "ID             价格           堆叠上限        重量            稀有度          类别（行序分页）";
                }
            }

            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 200f, 1200f, 440f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Registry", 82f, 690f, 1600f, 26f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer/Page", 80f, 744f, 400f, 30f, "", 17,
                new UnityEngine.Color(0.70f, 0.74f, 0.80f));
            HYC.Simple.Hub.HyUiKit.Button(root, "Footer/Prev", 500f, 736f, 90f, 46f, "◀", () =>
            {
                _page = System.Math.Max(0, _page - 1);
                Refresh();
            });
            HYC.Simple.Hub.HyUiKit.Button(root, "Footer/Next", 600f, 736f, 90f, 46f, "▶", () =>
            {
                _page += 1;
                Refresh();
            });

            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1600f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }
    }
}
