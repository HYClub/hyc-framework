// =============================================================================
//  HYCSimple · Examples · 配置表（数据线第一个例子）
//
//  这是「配置 = 数据」这条线的可视化例子：CSV → Build 成 Blob 表 → 注册进 ConfigRegistry
//  → 用 HYC UI 窗口分页浏览。它和 Hub 一样零 prefab（界面代码搭 + HYC BaseWindowSystem 托管）。
//
//  为什么把它做成第一个例子：框架的几乎所有能力（属性、天赋、对话、UI）都建在配置表上，
//  先把「表怎么来、怎么查、注册表在哪」讲清楚，后面的例子才不悬空。
//
//  数据源：Assets/HYCSimple/Config/Resources/items.csv（Resources 名 "items"）
//  ⚠️ 与 HYCSimpleConfigDemoSystem 共用同一份 CSV，但两者互不依赖：
//      DemoSystem 是「纯日志演示」，本例子是「带 UI 的可交互演示」。
// =============================================================================

namespace HYC.Simple.Examples
{

    /// <summary>配置表例子：读 CSV → 建表注册 → 分页浏览。</summary>
    public sealed class HyConfigExample : UnityEngine.MonoBehaviour
    {
        private readonly System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow> _rows =
            new System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow>();

        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyConfigWindow _window;
        private bool _registered;

        private void Start()
        {
            EnsureCamera();

            LoadTable();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();

            _window = _host.OpenKept<HyConfigWindow>(_rows);
            UnityEngine.Debug.Log("[HYC-Hub][Config] 例子就绪：配置表 " + _rows.Count + " 行");
        }

        /// <summary>读 CSV → 建索引 → Build → 注册。失败时回退到内置 3 行，保证例子永远能跑。</summary>
        private void LoadTable()
        {
            var rows = ParseCsv();
            if (rows == null || rows.Count == 0)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub][Config] 没读到 Resources/items，回退内置 3 行");
                rows = FallbackRows();
            }
            _rows.Clear();
            _rows.AddRange(rows);

            var index = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<long, int>>(_rows.Count);
            for (var i = 0; i < _rows.Count; i++)
            {
                index.Add(new System.Collections.Generic.KeyValuePair<long, int>(_rows[i].Id, i));
            }

            var table = HYC.Framework.Config.ConfigBlobTable<HYC.Simple.Config.HycSimpleItemRow>.Build(_rows, index);
            HYC.Framework.Config.ConfigRegistry.Register(table);
            _registered = true;

            UnityEngine.Debug.Log("[HYC-Hub][Config] 已注册 ConfigRegistry<HycSimpleItemRow>："
                + "行数=" + HYC.Framework.Config.ConfigRegistry.GetRowCount<HYC.Simple.Config.HycSimpleItemRow>()
                + "，Contains(1002)=" + HYC.Framework.Config.ConfigRegistry.Contains<HYC.Simple.Config.HycSimpleItemRow>(1002));
        }

        /// <summary>列：Id,Name,Price,StackMax,Weight,Rarity,Category（第二列是给人读的名字，行里不存）。</summary>
        private static System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow> ParseCsv()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("items");
            if (asset == null) return null;

            var lines = asset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2) return null;

            var list = new System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow>(lines.Length - 1);
            for (var i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Split(',');
                if (cells.Length < 7) continue;

                long id;
                int price, stack, rarity, category;
                float weight;
                if (!long.TryParse(cells[0], out id)) continue;
                if (!int.TryParse(cells[2], out price)) continue;
                if (!int.TryParse(cells[3], out stack)) continue;
                if (!float.TryParse(cells[4], out weight)) continue;
                if (!int.TryParse(cells[5], out rarity)) continue;
                if (!int.TryParse(cells[6], out category)) continue;

                list.Add(new HYC.Simple.Config.HycSimpleItemRow
                {
                    Id = id,
                    Price = price,
                    StackMax = stack,
                    Weight = weight,
                    Rarity = rarity,
                    Category = category,
                });
            }
            return list;
        }

        private static System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow> FallbackRows()
        {
            return new System.Collections.Generic.List<HYC.Simple.Config.HycSimpleItemRow>
            {
                new HYC.Simple.Config.HycSimpleItemRow { Id = 1001, Price = 50, StackMax = 99, Weight = 1.2f, Rarity = 1, Category = 1 },
                new HYC.Simple.Config.HycSimpleItemRow { Id = 1002, Price = 120, StackMax = 10, Weight = 0.3f, Rarity = 2, Category = 2 },
                new HYC.Simple.Config.HycSimpleItemRow { Id = 1003, Price = 0, StackMax = 1, Weight = 0.1f, Rarity = 3, Category = 3 },
            };
        }

        private void OnDestroy()
        {
            // 窗口归宿主保管（不销毁 system，见 HyExampleNavHost 的说明）；离场只隐藏
            if (_window != null) _window.SetVisible(false);
            // 只清自己注册过的表；宿主已注册别的表时不要 Clear（那是全局回收）
            if (_registered) HYC.Framework.Config.ConfigRegistry.Clear();
        }

        private static void EnsureCamera()
        {
            if (UnityEngine.Camera.main != null) return;
            var go = new UnityEngine.GameObject("Main Camera", typeof(UnityEngine.Camera));
            go.tag = "MainCamera";
            var cam = go.GetComponent<UnityEngine.Camera>();
            cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
            cam.backgroundColor = new UnityEngine.Color(0.035f, 0.04f, 0.05f);
            cam.transform.position = new UnityEngine.Vector3(0f, 0f, -10f);
        }
    }
}
