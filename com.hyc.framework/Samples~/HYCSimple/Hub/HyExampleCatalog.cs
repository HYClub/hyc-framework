// =============================================================================
//  HYCSimple · Hub · 例子目录数据
//
//  作用：把「有哪些例子、按什么顺序看、每个例子讲什么」变成**数据**（JSON），
//        而不是散落在代码里的 if/switch。新增例子 = 加一条 JSON + 生成一个场景。
//
//  数据源：Samples~/HYCSimple/Hub/Resources/hy-examples.json
//          （导入到宿主后 = Assets/HYCSimple/Hub/Resources/hy-examples.json，走 Resources.Load）
//
//  ⚠️ 为什么用 JsonUtility 而不是 Newtonsoft：
//      这是「零依赖可跑」的样例数据；JsonUtility 支持 public 字段数组，够用，
//      且不会因为宿主没装 Newtonsoft 而炸（框架虽然依赖它，但样例不额外加约束）。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>一个例子 = 一个场景 + 一段说明。字段名与 JSON 一一对应（JsonUtility 只认 public 字段）。</summary>
    [System.Serializable]
    public sealed class HyExampleEntry
    {
        /// <summary>稳定 id（用于日志/报告/未来做书签，不要拿标题当 id）。</summary>
        public string id = "";

        /// <summary>显示标题（中文，面向人）。</summary>
        public string title = "";

        /// <summary>分组：数据 / UI / 交互 / AI / 场景 / 系统。Hub 左侧按它归类显示。</summary>
        public string category = "";

        /// <summary>宿主工程内的场景路径（Assets/...unity）。生成器据此创建场景、写 BuildSettings。</summary>
        public string scene = "";

        /// <summary>
        /// 场景若需要被「生成」，这里填挂到场景根物体上的组件全名（含命名空间）。
        /// 留空 = 场景已存在（如框架自带的样例场景），生成器不碰它。
        /// </summary>
        public string builder = "";

        /// <summary>
        /// 可选：生成场景时顺带跑一次「编辑器预处理」的入口（`完整类型名.静态方法名`）。
        /// 用于需要编辑器期产物的例子（如 SceneContent 要先造 prefab 再导出 blob）。
        /// 留空 = 不需要预处理。
        /// </summary>
        public string prep = "";

        /// <summary>一句话说明（Hub 右侧详情）。</summary>
        public string summary = "";

        /// <summary>已知限制 / 踩雷提示（Hub 右侧用不同颜色显示，没有就留空）。</summary>
        public string limits = "";

        /// <summary>标签，Hub 详情里以「·」拼接显示。</summary>
        public string[] tags = new string[0];

        /// <summary>场景名（不带目录与扩展名）—— 加载只认名字（玩家端 Scene.path 为空）。</summary>
        public string SceneName
        {
            get
            {
                if (string.IsNullOrEmpty(scene)) return "";
                var slash = scene.LastIndexOf('/');
                var name = slash >= 0 ? scene.Substring(slash + 1) : scene;
                var dot = name.LastIndexOf('.');
                return dot > 0 ? name.Substring(0, dot) : name;
            }
        }
    }

    /// <summary>目录根：版本 + Hub 自身场景 + 路线说明 + 例子表（顺序即路线顺序）。</summary>
    [System.Serializable]
    public sealed class HyExampleCatalog
    {
        public string version = "1";

        /// <summary>Hub 场景路径。返回总览时加载它。</summary>
        public string hubScene = "Assets/HYCSimple/Hub/HyHub.unity";

        /// <summary>Hub 顶部的一句话（这套例子在讲什么）。</summary>
        public string intro = "";

        /// <summary>建议的阅读路线（人读的，比如「数据 → UI → 交互 → AI → 场景」）。</summary>
        public string route = "";

        /// <summary>例子表，**顺序即左右切换顺序**。</summary>
        public HyExampleEntry[] examples = new HyExampleEntry[0];

        public string HubSceneName
        {
            get
            {
                if (string.IsNullOrEmpty(hubScene)) return "";
                var slash = hubScene.LastIndexOf('/');
                var name = slash >= 0 ? hubScene.Substring(slash + 1) : hubScene;
                var dot = name.LastIndexOf('.');
                return dot > 0 ? name.Substring(0, dot) : name;
            }
        }
    }

    /// <summary>目录加载器：Resources 里取 JSON，缓存一份（场景切换不重复解析）。</summary>
    public static class HyExampleCatalogLoader
    {
        /// <summary>Resources 相对路径（不带扩展名）：Assets/HYCSimple/Hub/Resources/hy-examples.json。</summary>
        public const string ResourceName = "hy-examples";

        private static HyExampleCatalog s_cache;

        public static HyExampleCatalog Load()
        {
            if (s_cache != null) return s_cache;

            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(ResourceName);
            if (asset == null)
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 找不到例子目录 hy-examples.json（应在 Assets/HYCSimple/Hub/Resources/ 下）");
                s_cache = new HyExampleCatalog();
                return s_cache;
            }

            try
            {
                s_cache = UnityEngine.JsonUtility.FromJson<HyExampleCatalog>(asset.text);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 例子目录 JSON 解析失败：" + e.Message);
                s_cache = new HyExampleCatalog();
            }
            if (s_cache == null) s_cache = new HyExampleCatalog();
            if (s_cache.examples == null) s_cache.examples = new HyExampleEntry[0];
            return s_cache;
        }

        /// <summary>丢掉缓存（编辑器里改了 JSON 之后用；运行时不需要）。</summary>
        public static void Invalidate() => s_cache = null;

        /// <summary>按场景名找下标；找不到返回 -1。</summary>
        public static int IndexOfSceneName(HyExampleCatalog catalog, string sceneName)
        {
            if (catalog == null || catalog.examples == null || string.IsNullOrEmpty(sceneName)) return -1;
            for (var i = 0; i < catalog.examples.Length; i++)
            {
                if (catalog.examples[i] != null && catalog.examples[i].SceneName == sceneName) return i;
            }
            return -1;
        }
    }
}
